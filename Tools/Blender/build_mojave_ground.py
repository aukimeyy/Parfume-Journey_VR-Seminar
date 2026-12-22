"""Builds the Mojave's ground textures for Perfume/Terrain from the photos of the asset kit (Phase 5.2).

  blender -b --python Tools/Blender/build_mojave_ground.py -- Art/Incoming/mojave/textures \
      Art/Work/blender-environment/downloads /Volumes/ssdmain/unity/mojave-sources/polyhaven Assets/Perfume/Textures/Mojave

- T_Mojave_GroundDetail.png, 2048 x 2048, linear, one ground photo per channel as brightness only (0.5 = its mean):
  R sandy soil with grit (gravelly_sand), G gravel (terrain_red_01, second folder), B cracked crust (mud_cracked_dry_03),
  A pale wash sand (sandy_gravel). Gravel and crust are laid
  twice as small: pebbles of about 2 cm, cells of about 15 cm. The shader gives each its colour, so one texture holds four grounds and can be read
  twice, turned and at another size, to hide the repetition.
- T_Mojave_Slab_{Diffuse,Normal}.png, 2048 x 2048: the sandstone of the slab, tan: a few cracked areas
  (rock_boulder_cracked) in plain weathered stone (tiger_rock, third folder).
- T_Mojave_GroundMacro.png, 1024 x 1024 over 256 m, linear, seamless: R brightness (0.5 = none), G warmth (0.5 = none),
  B where gravel lies, A where the crust is cracked. Sand round the standing spot, which is the middle of the texture.
All photos: Poly Haven, CC0 (Assets/Perfume/CREDITS.md).
"""
import os
import sys
import bpy
import numpy as np

SIZE, MACRO, AREA = 2048, 1024, 256.0


def load(path):
    image = bpy.data.images.load(path)
    image.colorspace_settings.name = "Non-Color"
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    bpy.data.images.remove(image)
    return a.reshape(h, w, 4)[..., :3]


def save(channels, path):
    a = np.dstack(channels).astype(np.float32)
    image = bpy.data.images.new("out", a.shape[1], a.shape[0], alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(np.clip(a, 0, 1).ravel())
    image.filepath_raw, image.file_format = path, "PNG"
    image.save()
    bpy.data.images.remove(image)


def smooth(a, sigma):
    """Gaussian blur that wraps round, so tiles stay seamless. Sigma in texels."""
    fy, fx = np.fft.fftfreq(a.shape[0])[:, None], np.fft.rfftfreq(a.shape[1])[None]
    return np.fft.irfft2(np.fft.rfft2(a) * np.exp(-2 * (np.pi * sigma) ** 2 * (fx ** 2 + fy ** 2)), a.shape)


def detail(source, name, contrast, occlusion):
    """Brightness of a ground photo without its large blotches (they would show the repetition), mean 0.5."""
    c = load(f"{source}/{name}/{name}_diff_2k.jpg")
    linear = np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
    light = linear @ np.array([.2126, .7152, .0722], np.float32)
    if os.path.exists(f"{source}/{name}/{name}_ao_2k.jpg"):
        light = light * (1 - occlusion + occlusion * load(f"{source}/{name}/{name}_ao_2k.jpg")[..., 0])
    ratio = np.log(np.maximum(light, 1e-3) / np.maximum(smooth(light, 90), 1e-3))
    ratio *= contrast / ratio.std()
    out = 0.5 * np.exp(np.clip(ratio, -1.6, 0.69))
    print("GROUND", name, "mean %.3f, spread %.3f" % (out.mean(), out.std()), flush=True)
    return out * 0.5 / out.mean()


def twice(a):
    """The same tile at half the size, two by two."""
    return np.tile((a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4, (2, 2))


def noise(rng, metres):
    """Seamless noise with features of about the given size, 0 to 1, evenly spread."""
    a = smooth(rng.standard_normal((MACRO, MACRO)), metres / AREA * MACRO * 0.35)
    rank = np.empty(a.size)
    rank[a.ravel().argsort()] = np.linspace(0, 1, a.size)
    return rank.reshape(a.shape)


def ramp(a, low, high):
    t = np.clip((a - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


source, gravels, stones, out = sys.argv[sys.argv.index("--") + 1:][:4]
save([detail(source, "gravelly_sand", 0.15, 0.6), twice(detail(gravels, "terrain_red_01", 0.27, 0)),
      twice(detail(source, "mud_cracked_dry_03", 0.2, 0.8)), detail(source, "sandy_gravel", 0.13, 0.5)], f"{out}/T_Mojave_GroundDetail.png")



def tan(path, contrast):
    stone = load(path)
    grey = stone @ np.array([.2126, .7152, .0722], np.float32)
    stone = grey[..., None] + (stone - grey[..., None]) * 0.35
    stone = 1 + (stone / stone.mean((0, 1)) - 1) * contrast
    return stone * np.array([0.615, 0.53, 0.425])


rng = np.random.default_rng(7)
cracked = ramp(0.7 * noise(rng, 55) + 0.3 * noise(rng, 14), 0.46, 0.8)
cracked = np.repeat(np.repeat(cracked, 2, 0), 2, 1)[..., None]
cracks, plain = f"{source}/rock_boulder_cracked/rock_boulder_cracked", f"{stones}/tiger_rock/tiger_rock"
stone = tan(f"{plain}_Diffuse_2k.jpg", 0.3) * (1 - cracked) + tan(f"{cracks}_diff_2k.jpg", 0.75) * cracked
bumps = load(f"{plain}_nor_gl_2k.jpg") * (1 - cracked) + load(f"{cracks}_nor_gl_2k.jpg") * cracked
opaque = np.ones((SIZE, SIZE), np.float32)
save([*np.moveaxis(stone, 2, 0), opaque], f"{out}/T_Mojave_Slab_Diffuse.png")
save([*np.moveaxis(bumps, 2, 0), opaque], f"{out}/T_Mojave_Slab_Normal.png")

rng = np.random.default_rng(52)
at = (np.arange(MACRO) + .5) / MACRO * AREA - AREA / 2
x, z = np.meshgrid(at, at)
radius = np.hypot(x, z)
brightness = 0.5 + 0.10 * (noise(rng, 38) - .5) + 0.12 * (noise(rng, 9) - .5) + 0.08 * (noise(rng, 2.5) - .5)
warmth = 0.5 + 0.30 * (noise(rng, 26) - .5) + 0.16 * (noise(rng, 5) - .5)
patches = 0.6 * noise(rng, 7) + 0.4 * noise(rng, 2.2)
gravel = ramp(patches, 0.42, 0.95) * (0.3 + 0.7 * ramp(radius, 1.0, 3.0))
flats = 0.75 * noise(rng, 11) + 0.25 * noise(rng, 2)
crust = ramp(flats, 0.8, 0.96) * ramp(radius, 2.0, 3.5)
# One crust patch the visitor sees from the standing spot: front left, between the yucca and the slab.
crust = np.maximum(crust, ramp(1.5 - np.hypot((x + 3.5) / 1.3, z - 4.1) + 2.2 * (noise(rng, 2.2) - .5) + 1.0 * (noise(rng, 0.8) - .5), 0.0, 1.4))
save([brightness, warmth, gravel * (1 - crust), crust], f"{out}/T_Mojave_GroundMacro.png")
print("GROUND macro: gravel %.0f %%, crust %.0f %%" % (100 * gravel.mean(), 100 * crust.mean()), flush=True)
