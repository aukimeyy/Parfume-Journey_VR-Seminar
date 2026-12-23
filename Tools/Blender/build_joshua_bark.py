"""New bark for the Joshua trees' trunks (Phase 6.5): the old one was so even that a trunk looked smooth from the standing spot.

  blender -b --python-exit-code 1 --python Tools/Blender/build_joshua_bark.py -- <T_Flora_Albedo.png> <out.png>

Draws the bark cell of the plants' sheet anew (128 x 512 pixels: once round a trunk, 1.6 m of its height): long plates of
corky bark, each with its own tone, lit at one edge, and dark cracks between them. Everything else in the sheet stays as it
is, and a second run gives the same picture.
"""
import sys

import bpy
import numpy as np

source, out = sys.argv[sys.argv.index("--") + 1:][:2]
X, WIDE, HIGH = 896, 128, 512
COLUMNS, ROWS = 16, 15
TONE = np.array([0.45, 0.385, 0.315])
rng = np.random.default_rng(65)

image = bpy.data.images.load(source)
image.colorspace_settings.name = "Non-Color"
w, h = image.size
sheet = np.empty(w * h * 4, np.float32)
image.pixels.foreach_get(sheet)
sheet = sheet.reshape(h, w, 4)


def noise(columns, rows):
    """Smooth noise from 0 to 1, the same at both sides and both ends."""
    grid = rng.random((rows, columns))
    y, x = np.arange(HIGH) / HIGH * rows, np.arange(WIDE) / WIDE * columns
    y0, x0 = y.astype(int), x.astype(int)
    fy, fx = (y - y0)[:, None], (x - x0)[None]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    at = lambda a, b: grid[(y0 + a) % rows][:, (x0 + b) % columns]
    return (at(0, 0) * (1 - fx) + at(0, 1) * fx) * (1 - fy) + (at(1, 0) * (1 - fx) + at(1, 1) * fx) * fy


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


# Plates: every pixel belongs to its nearest middle; the crack runs where two middles are equally near.
y, x = np.mgrid[0:HIGH, 0:WIDE]
u = x / WIDE * COLUMNS + 0.9 * (noise(4, 14) - 0.5) + 0.35 * (noise(16, 40) - 0.5)
v = y / HIGH * ROWS + 0.35 * (noise(8, 10) - 0.5)
first, second = np.full((HIGH, WIDE), 9.0), np.full((HIGH, WIDE), 9.0)
tone, side = np.zeros((HIGH, WIDE)), np.zeros((HIGH, WIDE))
for column in range(COLUMNS):
    for row in range(ROWS):
        middle = (column + 0.5 + rng.uniform(-0.3, 0.3), row + 0.5 * (column % 2) + 0.5 + rng.uniform(-0.3, 0.3))
        own = rng.uniform(0.86, 1.14)
        du = (u - middle[0] + COLUMNS / 2) % COLUMNS - COLUMNS / 2
        dv = (v - middle[1] + ROWS / 2) % ROWS - ROWS / 2
        far = np.hypot(du, 0.8 * dv)
        nearer = far < first
        second = np.where(nearer, first, np.minimum(second, far))
        tone, side = np.where(nearer, own, tone), np.where(nearer, du, side)
        first = np.where(nearer, far, first)

plate = smooth(0.03, 0.24, second - first)
fibre = 0.6 * noise(64, 22) + 0.4 * noise(32, 9)
light = tone * (0.55 + 0.45 * plate) * (0.62 + 0.76 * fibre) * (1 + 0.28 * np.clip(side, -0.5, 0.5))
# Grey where the sun has bleached the plates, red-brown in the cracks.
colour = TONE * (1 + (1 - plate[..., None]) * np.array([0.06, -0.03, -0.09]))
colour = colour * (1 - 0.25 * noise(6, 9)[..., None] * plate[..., None]) + 0.25 * noise(6, 9)[..., None] * plate[..., None] * colour.mean(-1, keepdims=True)
sheet[:HIGH, X:X + WIDE, :3] = np.clip(colour * light[..., None], 0, 1)

result = bpy.data.images.new("out", w, h, alpha=True)
result.colorspace_settings.name = "Non-Color"
result.alpha_mode = "CHANNEL_PACKED"
result.pixels.foreach_set(sheet.ravel())
result.filepath_raw, result.file_format = out, "PNG"
result.save()
cell = sheet[:HIGH, X:X + WIDE, :3]
print("BARK mean", cell.mean((0, 1)).round(3), "spread", cell.std((0, 1)).round(3))
