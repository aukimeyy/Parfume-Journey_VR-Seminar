"""Turns Poly Haven HDR skies into sky strips for Perfume/Sky Photo: 360 degrees wide, from 8 degrees below the horizon
to straight up, 4096 x 1024 (an approved exception to the 2K rule: 2048 looks blurry on a Quest 3).

  blender -b --python Tools/Blender/build_mojave_sky.py -- <folder with *_4k.hdr> <output folder> [name ...]
  ... -- Art/Incoming/mojave/skies Assets/Perfume/Textures/Sky --world     only the three chosen skies, as the world's textures

Per sky it
- turns the photo so its sun stands at the world's sun for that tone (yaw), and raises the lower sky by a few degrees so
  the sun and the coloured band at the horizon clear our own mountains (they reach 5-7 degrees), fading out higher up;
- replaces land only where a photo has land, column by column, with the sky just above it. The "puresky" photos have
  none: they are only cut at 0 degrees, below which they show a mirror image;
- compresses the brightness around the sun while keeping its colour, and lays a soft coloured band over the horizon;
- evens out the star a camera lens draws round the sun, which would look wrong in a headset;
- draws a soft sun where the photo shows only a glow, so the visible sun is where the light comes from.
Writes <tone 1-3>_<name>.png and sky_<name>.json (sun height, how far the sky was raised, land height).
"""
import json
import sys
import bpy
import numpy as np

W, H, LO = 4096, 1024, -8.0
LUMA = np.array([.2126, .7152, .0722], np.float32)
# Yaw as in MojaveTones (PerfumeSetup.Profiles.cs). Band: colour (sRGB), share at the horizon towards and away from the
# sun, height in degrees; away: its colour opposite the sun, from 75 degrees beside it on. Upper: colour multiplier for the sky above.
TONES = {
    1: dict(yaw=122, median=0.32, band=(1.0, 0.81, 0.65), share=(0.75, 0.85), height=12.0, flat=0.16, upper=(0.62, 0.8, 1.1), white=99.9),
    2: dict(yaw=242, median=0.38, band=(0.79, 0.87, 0.93), share=(0.35, 0.7), height=11.0, flat=0.12, upper=(0.62, 0.9, 1.16), white=99.9, upper_from=3),
    3: dict(yaw=290, median=0.20, band=(0.95, 0.55, 0.25), share=(0.75, 0.6), height=9.0, upper=(1.0, 0.86, 1.02)),
}
# Chosen on 22 Dec 2026, one per tone; Kloppenheim for its clouds, graded to amber.
CHOSEN = {"klippad_sunrise_2": "Dawn", "kloofendal_43d_clear_puresky": "Midday", "kloppenheim_06_puresky": "Sunset"}
# Changes to a tone's look for one sky. Clouds: their colour (sRGB) and its share low and high up; blue: multiplier for the clear sky.
OWN_LOOK = {
    # 23 Dec 2026: a pale horizon, cream near the sun and lilac opposite it, so that dawn is not taken for dusk.
    "klippad_sunrise_2": dict(band=(0.96, 0.87, 0.78), away=(0.80, 0.79, 0.87)),
    "kloppenheim_06_puresky": dict(median=0.19, band=(0.97, 0.56, 0.22), away=(0.6, 0.36, 0.38), share=(0.8, 0.74), height=10.0, upper=(1.0, 1.0, 1.0),
                                   clouds=(1.0, 0.64, 0.33), cloud_share=(0.85, 0.45), blue=(0.98, 0.66, 1.0)),
}
# The chosen midday photo has no clouds ahead of the visitor: the thin ones of another sky are laid in there. Window: their
# place in that photo (share of the turn); ahead: the share that comes to stand straight ahead; raise: degrees, over our mountains.
CLOUDS_FROM = {"kloofendal_43d_clear_puresky": dict(sky="rustig_koppie_puresky", window=(0.12, 0.49), ahead=0.36, raise_by=8.0)}
# tone, sun height in the photo (None: measured), sun height in the world, land in the photo, sun to be drawn.
SKIES = {
    "klippad_sunrise_2": (1, None, 10.0, True, True),
    "kiara_1_dawn": (1, None, 7.0, True, True),
    "rustig_koppie_puresky": (2, None, None, False, False),
    "kloofendal_43d_clear_puresky": (2, None, None, False, True),
    "syferfontein_0d_clear_puresky": (3, None, 8.5, False, True),
    "belfast_sunset_puresky": (3, None, 8.5, False, True),
    "kloppenheim_06_puresky": (3, None, 8.5, False, True),
}
LENS_STARS = {"kloofendal_43d_clear_puresky"}


def to_linear(c):
    c = np.asarray(c, np.float32)
    return np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def to_srgb(c):
    return np.where(c < .0031308, 12.92 * c, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)


def blur_around(a, width):
    """Box blur along the azimuth, twice, wrapping around."""
    for _ in range(2):
        padded = np.concatenate([a[-width:], a, a[:width]])
        total = np.cumsum(np.concatenate([np.zeros_like(padded[:1]), padded]), axis=0)
        a = ((total[2 * width + 1:] - total[:-2 * width - 1]) / (2 * width + 1))[:len(a)]
    return a


def land_top(light, el):
    """Per column: height of the land's edge. Land is much darker than the sky at 13-18 degrees, both above it and all
    round (haze under the sun is only darker than the glare), and reaches up from the horizon without a gap."""
    sky = np.median(light[(el > 13) & (el < 18)], axis=0)
    sky = np.minimum(sky, np.median(sky))
    rows = np.where((el < 13) & (el > -2))[0][::-1]
    dark = light[rows] < 0.6 * sky
    solid = np.cumsum(dark, axis=0) >= 0.9 * np.arange(1, len(rows) + 1)[:, None]
    top = np.where(solid.any(0), el[rows][len(rows) - 1 - solid[::-1].argmax(0)], 0.0)
    padded = np.concatenate([top[-90:], top, top[:90]])
    return blur_around(np.lib.stride_tricks.sliding_window_view(padded, 181).max(1), 40)


def borrowed_clouds(source, sky, window, ahead, raise_by):
    """How much cloud (0-1) another photo adds per texel of the strip: what is redder than the clear sky round it."""
    image = bpy.data.images.load(f"{source}/{sky}_4k.hdr")
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    bpy.data.images.remove(image)
    red = a.reshape(h, w, 4)[::-1, :, 0][:h // 2]
    red = np.roll(red, int(round((0.5 - ahead) * w)), axis=1)
    clear = blur_around(red.T, 110).T
    cloud = np.clip((red / np.maximum(clear, 1e-4) - 1.02) / 0.95, 0, 1) ** 0.8
    u = (np.arange(w) + .5) / w - (0.5 - ahead)
    cloud = cloud * np.clip(np.minimum(u - window[0], window[1] - u) / 0.02, 0, 1)
    strip = 90 - (np.arange(H) + .5) / H * (90 - LO) - raise_by
    at = np.clip((90 - strip) / 180 * h - .5, 0, len(cloud) - 1.001)
    low = at.astype(int)
    cloud = cloud[low] * (1 - (at - low))[:, None] + cloud[low + 1] * (at - low)[:, None]
    return cloud * np.clip(np.minimum(strip - 2.5, 30 - strip) / 3, 0, 1)[:, None]


def build(source, out, name, world):
    tone, photo_sun, world_sun, has_land, draw_sun = SKIES[name]
    look = {**TONES[tone], **OWN_LOOK.get(name, {})}
    image = bpy.data.images.load(f"{source}/{name}_4k.hdr")
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    bpy.data.images.remove(image)
    a = a.reshape(h, w, 4)[::-1, :, :3][:h // 2 + 180].copy()
    el = 90 - (np.arange(len(a)) + .5) / h * 180
    light = a @ LUMA

    # The sun: the middle of the brightest part.
    k = 4
    blocks = light[:len(a) // k * k].reshape(len(a) // k, k, w // k, k).mean((1, 3))
    y, x = np.unravel_index(blocks.argmax(), blocks.shape)
    rows = np.arange(max(0, y * k - 60), min(len(a), y * k + 60))
    patch = light[rows][:, np.arange(x * k - 60, x * k + 60) % w]
    sun_rows, sun_columns = np.nonzero(patch > patch.max() * 0.5)
    found = float(el[rows[sun_rows]].mean())
    column = x * k - 60 + sun_columns.mean()
    photo_sun = found if photo_sun is None else photo_sun
    world_sun = photo_sun if world_sun is None else world_sun
    turn = int(round((0.5 + look["yaw"] / 360.0) * w - column))
    a = np.roll(a, turn, axis=1)
    light = np.roll(light, turn, axis=1)

    land = 0.0
    if has_land:
        top = land_top(light, el)
        land = float(top.max())
        edge = np.clip(np.searchsorted(-el, -(top + 0.8)), 8, len(a) - 1)
        above = np.stack([a[edge - i, np.arange(w)] for i in range(8)]).mean(0)
        # Close to the edge the colour of nearby sky, lower down that of a wide stretch: no streaks under single clouds.
        near, wide = blur_around(above, 60), blur_around(above, 330)
        down = np.clip((top - el[:, None]) / 3.0, 0, 1)[..., None]
        share = np.clip((top + 2.5 - el[:, None]) / 2.0, 0, 1)
        share = (share * share * (3 - 2 * share))[..., None]
        a = a * (1 - share) + (near[None] * (1 - down) + wide[None] * down) * share
    else:
        # Below 0 degrees the photo is a mirror image: carry the colour of the horizon down instead.
        rows = np.where((el > 0.2) & (el < 1.2))[0]
        edge = a[rows].mean(0)
        down = np.clip((0.2 - el[el < 0.2]) / 2.0, 0, 1)[:, None, None]
        a[el < 0.2] = blur_around(edge, 30)[None] * (1 - down) + blur_around(edge, 330)[None] * down

    # The strip, with the lower sky raised: the full amount up to the sun, none at 70 degrees and above.
    raised = world_sun - photo_sun
    strip = 90 - (np.arange(H) + .5) / H * (90 - LO)
    t = np.clip((strip - world_sun) / (70 - world_sun), 0, 1)
    wanted = np.maximum(strip - raised * (1 - t * t * (3 - 2 * t)), el[-1])
    at = np.clip((90 - wanted) / 180 * h - .5, 0, len(a) - 1.001)
    low = at.astype(int)
    c = a[low] * (1 - (at - low))[:, None, None] + a[low + 1] * (at - low)[:, None, None]
    del a

    # Brightness: unchanged up to a knee, logarithmic above it, so the light round the sun keeps its colour.
    light = c @ LUMA
    c *= look["median"] / np.median(light[(strip > 10) & (strip < 40)])
    light = np.maximum(c @ LUMA, 1e-6)
    knee, white = 0.32, float(np.clip(np.percentile(light, look.get("white", 99.5)), 2.0, 8.0))
    span = (white - knee) / (1 - knee)
    b = 1.0
    for _ in range(60):
        b = np.log1p(span * b)
    b = max(b, 1.0)
    over = np.maximum(light - knee, 0) / (1 - knee)
    mapped = np.where(light > knee, knee + (1 - knee) * np.minimum(np.log1p(over * b) / b, 1), light)
    c *= (mapped / light)[..., None]
    # What is still too strong in one channel goes towards grey of the same brightness, never to a flat clip.
    peak = c.max(-1)
    grey = np.minimum(mapped, 0.98)
    mix = np.where(peak > 0.98, (0.98 - grey) / np.maximum(peak - grey, 1e-4), 1)[..., None]
    c = grey[..., None] * (1 - mix) + c * mix

    azimuth = np.radians((np.arange(W) + .5) / W * 360 - 180 - look["yaw"])
    towards = 0.5 + 0.5 * np.cos(azimuth)[None]
    opposite = np.clip((np.degrees(np.arccos(np.cos(azimuth))) - 75) / 65, 0, 1)
    opposite = (opposite * opposite * (3 - 2 * opposite))[None, :, None]
    up = np.clip((strip - look.get("upper_from", 12)) / 40, 0, 1)[:, None, None]
    c *= 1 - up + up * np.asarray(look["upper"], np.float32)
    if "clouds" in look:
        # Clouds are the parts without blue. They take the sun's colour, the clear sky turns purple.
        cloud = np.clip((c[..., 0] / np.maximum(c[..., 2], 1e-4) - 0.55) / 0.35, 0, 1)[..., None]
        low, high = look["cloud_share"]
        warm = (low + (high - low) * np.clip((strip - 10) / 45, 0, 1))[:, None, None] * cloud * (1 - 0.45 * opposite)
        amber = to_linear(look["clouds"])
        clear = c * (1 - cloud) * np.asarray(look["blue"], np.float32) + c * cloud
        c = clear * (1 - warm) + amber / float(amber @ LUMA) * (c @ LUMA)[..., None] * warm
        c = np.minimum(c, 1)
    share = (look["share"][1] + (look["share"][0] - look["share"][1]) * towards) * np.exp(-(np.maximum(strip - 4, 0) / look["height"]) ** 2)[:, None]
    # The band takes on the sky's own brightness in part, so clouds and the sun's glow stay visible in it.
    band = to_linear(look["band"]) * (1 - opposite) + to_linear(look.get("away", look["band"])) * opposite
    own = (c @ LUMA) / (band @ LUMA)
    c = c * (1 - share[..., None]) + band * np.clip(own, 0.05, 4.0)[..., None] ** look.get("flat", 0.25) * share[..., None]

    if name in CLOUDS_FROM:
        source_sky = CLOUDS_FROM[name]
        cloud = 0.72 * borrowed_clouds(source, source_sky["sky"], source_sky["window"], source_sky["ahead"], source_sky["raise_by"])[..., None]
        c = c * (1 - cloud) + to_linear((0.95, 0.96, 0.97)) * cloud

    e = np.radians(strip)[:, None]
    s = np.radians(world_sun)
    angle = np.degrees(np.arccos(np.clip(np.sin(e) * np.sin(s) + np.cos(e) * np.cos(s) * np.cos(azimuth)[None], -1, 1)))
    if name in LENS_STARS:
        # The average colour at each distance from the sun, in place of the star the camera's lens drew.
        ring = np.minimum((angle * 4).astype(int), 60)
        count = np.bincount(ring.ravel(), minlength=61)
        even = np.stack([np.bincount(ring.ravel(), c[..., i].ravel(), 61) / np.maximum(count, 1) for i in range(3)], -1)
        at = np.clip(angle * 4 - .5, 0, 59)
        first = at.astype(int)
        even = even[first] * (1 - (at - first))[..., None] + even[first + 1] * (at - first)[..., None]
        share = np.clip((13 - angle) / 5, 0, 1)[..., None]
        c = c * (1 - share) + even * share
    if draw_sun:
        glow = np.exp(-angle / 7.0) * 0.35 + 0.85 / (1 + (angle / 0.9) ** 2) ** 1.2
        warm = to_linear((1.0, 0.93, 0.8) if tone == 3 else (1.0, 0.94, 0.86))
        c = 1 - (1 - np.clip(c, 0, 1)) * (1 - np.clip(glow, 0, 1)[..., None] * warm)

    s = to_srgb(np.clip(c, 0, 1))
    # One step of noise before rounding to 8 bits: smooth gradients then show no steps.
    random = np.random.default_rng(7)
    noise = random.random(s.shape, np.float32) - random.random(s.shape, np.float32)
    s = np.clip(np.round(s * 255 + 0.5 * noise), 0, 255) / 255
    result = bpy.data.images.new(name, W, H)
    result.pixels.foreach_set(np.dstack([s[::-1], np.ones((H, W))]).astype(np.float32).ravel())
    file = f"T_Sky_Mojave_{CHOSEN[name]}" if world else f"{tone}_{name}"
    result.filepath_raw, result.file_format = f"{out}/{file}.png", "PNG"
    result.save()
    bpy.data.images.remove(result)
    facts = dict(tone=tone, sun_in_photo=round(photo_sun, 1), sun_in_world=round(world_sun, 1), raised=round(raised, 1),
                 land_in_photo=round(land, 1), sun_drawn=draw_sun, white=round(white, 1))
    if not world:
        with open(f"{out}/sky_{name}.json", "w") as f:
            json.dump(facts, f, indent=1)
    print("SKY", name, facts, flush=True)


arguments = sys.argv[sys.argv.index("--") + 1:]
for_world = "--world" in arguments
for sky in CHOSEN if for_world else arguments[2:] or SKIES:
    build(arguments[0].rstrip("/"), arguments[1].rstrip("/"), sky, for_world)
