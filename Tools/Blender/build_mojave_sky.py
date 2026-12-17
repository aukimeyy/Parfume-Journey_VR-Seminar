"""Turns three Poly Haven HDR skies into the Mojave Ghost world's sky strips (Assets/Perfume/Textures/Sky).

Each sky is turned so its sun stands where the world's sun is for that tone (see MojaveTones in
Assets/Editor/PerfumeSetup.Profiles.cs), exposed, and cut above the highest land in the photo: below that the
sky fades into a horizon haze in the tone's fog colour, so the photo's own hills never stand behind our mountains.
Run: blender -b --python Tools/Blender/build_mojave_sky.py -- <polyhaven folder> <output folder>
"""
import bpy, numpy as np, sys, json
src = sys.argv[-2].rstrip('/') + '/'
out = sys.argv[-1]
# name, sky, wanted sun azimuth (deg, 0 ahead, 90 right), median sky brightness after exposure
jobs = [('Dawn','klippad_sunrise_1',122,0.42),('Midday','goegap',200,0.62),('Sunset','rogland_sunset',290,0.5)]
W, H, LO = 2048, 512, -8.0
res = {}
HAZE = {'Dawn': (0.72, 0.62, 0.66), 'Midday': (0.74, 0.84, 0.95), 'Sunset': (0.95, 0.7, 0.5)}
GLOW = {'Dawn': (1.0, 0.62, 0.42), 'Midday': (0.0, 0.0, 0.0), 'Sunset': (1.0, 0.55, 0.25)}
for name, sky, yaw, target in jobs:
    im = bpy.data.images.load(f'{src}{sky}/{sky}_4k.hdr'); w, h = im.size
    a = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)[..., :3]; bpy.data.images.remove(im)
    a = a[::-1]  # row 0 = top (zenith)
    L = a @ np.array([.2126, .7152, .0722], np.float32)
    k = 8; B = L[:h//k*k, :w//k*k].reshape(h//k, k, w//k, k).mean((1, 3)); y, x = np.unravel_index(B.argmax(), B.shape)
    sun_u = (x + .5) / (w//k); sun_el = 90 - (y + .5) / (h//k) * 180
    want_u = (0.5 + yaw / 360.0) % 1.0
    a = np.roll(a, int(round((want_u - sun_u) * w)), axis=1); L = a @ np.array([.2126, .7152, .0722], np.float32)
    el = 90 - (np.arange(h) + .5) / h * 180
    band = (el > 10) & (el < 40)
    e = target / np.median(L[band])
    # Below 12 deg the photos show land, so there the sky is the colour at 12 deg fading into a horizon haze,
    # plus the glow of a low sun. Our own mountains stand in front of most of it.
    c = a * e
    # Colour grade: sunset towards gold and amber near the horizon, dusky violet above.
    if name == 'Sunset':
        g = np.clip(el / 55.0, 0, 1)[:, None, None]
        c = c * ((1 - g) * np.array([1.45, 0.98, 0.66]) + g * np.array([1.05, 0.88, 0.98]))
    # The highest land: browner than the sky (red at least blue), away from the sun's white glow.
    az0 = (np.arange(w) + .5) / w * 360.0; sa = want_u * 360.0
    dd = np.radians((az0[None] - sa + 180) % 360 - 180); er = np.radians(el)[:, None]
    near_sun = np.degrees(np.arccos(np.clip(np.sin(er) * np.sin(np.radians(sun_el)) + np.cos(er) * np.cos(np.radians(sun_el)) * np.cos(dd), -1, 1))) < 30
    landish = (c[..., 0] >= c[..., 2] * 0.98) & ~near_sun & (el[:, None] > 0) & (el[:, None] < 45)
    cols = landish.sum(0) > 0
    frac = landish.mean(1)
    top_land = el[np.where(frac > 0.002)[0].min()] if (frac > 0.002).any() else 0
    CUT = 15.0 if name == 'Dawn' else max(12.5, float(top_land) + 2.0)  # dawn: warm clouds read as land
    print(name, 'highest land', round(float(top_land), 1), 'cut', CUT)
    cut = np.argmin(np.abs(el - CUT)); band = c[cut-8:cut].mean(0)
    for ch in range(3): band[:, ch] = np.convolve(np.concatenate([band[-96:, ch], band[:, ch], band[:96, ch]]), np.ones(97)/97, 'same')[96:-96]
    haze = np.array(HAZE[name], np.float32)
    rows = np.arange(h)[:, None]
    f = np.clip((el[:, None] - 1.0) / (CUT - 1.5), 0, 1); f = f * f * (3 - 2 * f)
    low = band[None] * f[..., None] + haze[None, None] * (1 - f[..., None])
    az = (np.arange(w) + .5) / w * 360.0
    sun_az = want_u * 360.0
    d_az = np.radians((az[None] - sun_az + 180) % 360 - 180); elr = np.radians(el)[:, None]
    ang = np.degrees(np.arccos(np.clip(np.sin(elr) * np.sin(np.radians(sun_el)) + np.cos(elr) * np.cos(np.radians(sun_el)) * np.cos(d_az), -1, 1)))
    glow = np.array(GLOW[name], np.float32)[None, None] * (np.exp(-ang / 18.0) * 0.6 + np.exp(-ang / 2.5) * 1.5 + (ang < 0.8) * 6.0)[..., None]
    below = (el[:, None] < CUT)
    blend = np.clip((CUT - el[:, None]) / 1.5, 0, 1)[..., None]
    c = np.where(below[..., None], c * (1 - blend) + low * blend, c)
    if GLOW[name][0] > 0 and sun_el < CUT:
        c = c + glow * np.clip((CUT - el[:, None]) / 3.0, 0, 1)[..., None]
    # Tone map: keep the sky as it is, roll off the sun.
    c = c / (1 + np.maximum(c - 0.8, 0) * 0.9)
    c = np.clip(c, 0, 1.0)
    srgb = np.where(c < .0031308, 12.92 * c, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
    # Keep -8..90 deg, 2048 x 512 (the 2K texture rule).
    rows_keep = (el >= LO)
    s = srgb[rows_keep]; hh = s.shape[0]
    yi = np.clip(((np.arange(H) + .5) / H * hh).astype(int), 0, hh - 1); xi = ((np.arange(W) + .5) / W * w).astype(int)
    s = s[yi][:, xi]
    img = bpy.data.images.new(name, W, H); img.pixels = np.dstack([s[::-1], np.ones((H, W), np.float32)]).ravel().tolist()
    img.filepath_raw = f'{out}/T_Sky_Mojave_{name}.jpg'; img.file_format = 'JPEG'; bpy.context.scene.render.image_settings.quality = 90; img.save(); bpy.data.images.remove(img)
    lin = c
    hor = lin[(el > 1) & (el < 5)].reshape(-1, 3).mean(0); up = lin[el > 25].reshape(-1, 3).mean(0); zen = lin[el > 70].reshape(-1, 3).mean(0)
    res[name] = dict(sky=sky, sun_el=round(float(sun_el), 1), shift_u=round(float(want_u - sun_u), 4), exposure=float(e), horizon=hor.round(3).tolist(), upper=up.round(3).tolist(), zenith=zen.round(3).tolist())
    print(name, res[name])
json.dump(res, open(f'{out}/sky.json', 'w'), indent=1)
