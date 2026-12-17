"""Cuts plants out of National Park Service photos (public domain) for the Mojave Ghost world's plant cards.

Joshua tree (joshua_2): the sky is keyed out above the horizon, below it only the trunk is kept, and the trees
around it are masked. Creosote (creosote_1) and juniper (juniper_0): green leaves are kept, the red rock behind
is dropped. The three go on one 2048 sheet with alpha (Joshua left, creosote bottom right, juniper top right);
colour bleeds into the cut-away pixels so no sky or rock shows at the edges in the mipmaps.
Writes T_Mojave_Plants.png and plant_cards.json (each card's UV rectangle and where its foot stands).
Run: blender -b --python Tools/Blender/make_plant_cards.py -- <nps photo folder> <output folder>
"""
import bpy, numpy as np, sys, json

args = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = args[0].rstrip('/'), args[1].rstrip('/')

def load(name):
    im = bpy.data.images.load(f'{SRC}/{name}.jpg')
    w, h = im.size
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1].copy()  # row 0 = top
    bpy.data.images.remove(im)
    return a

def resize(a, w, h):
    im = bpy.data.images.new('r', a.shape[1], a.shape[0], alpha=True)
    im.pixels = a[::-1].ravel().tolist()
    im.scale(w, h)
    out = np.array(im.pixels[:], np.float32).reshape(h, w, 4)[::-1].copy()
    bpy.data.images.remove(im)
    return out

def fractions(a):
    h, w = a.shape[:2]
    return np.meshgrid(np.arange(w) / w, np.arange(h) / h)

def tidy(alpha, passes=1):
    """Drops lone specks: a pixel stays only if most of its neighbours agree."""
    for _ in range(passes):
        s = sum(np.roll(np.roll(alpha, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1)) / 9.0
        alpha = (s > 0.5).astype(np.float32)
    return alpha

def bleed(a, steps=24):
    """Fills the colour of cut-away pixels from their kept neighbours, so mipmaps carry no background."""
    kept = a[..., 3] > 0.5
    rgb = a[..., :3] * kept[..., None]
    have = kept.astype(np.float32)
    for _ in range(steps):
        s = sum(np.roll(np.roll(rgb, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        n = sum(np.roll(np.roll(have, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        fill = (have == 0) & (n > 0)
        rgb[fill] = s[fill] / n[fill][:, None]
        have[fill] = 1
    a[..., :3] = np.where(have[..., None] > 0, rgb, a[..., :3])
    return a

def grade(a, keep=0.82, bright=1.0):
    lum = a[..., :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    a[..., :3] = np.clip((lum[..., None] + (a[..., :3] - lum[..., None]) * keep) * bright, 0, 1)
    return a

# Joshua tree.
j = load('joshua_2')
x, y = fractions(j)
r, g, b = j[..., 0], j[..., 1], j[..., 2]
lum = (r + g + b) / 3
sky = ((b > r * 1.12) & (b > g * 0.98) & (r + g + b > 0.6)) | ((lum > 0.72) & (np.max(j[..., :3], -1) - np.min(j[..., :3], -1) < 0.1))
keep = ~sky
keep &= ~((x < 0.42) & (y > 0.41))  # the small tree in front on the left
keep &= ~((x > 0.72) & (y > 0.5))   # the tree behind on the right
t = np.clip((y - 0.56) / (0.845 - 0.56), 0, 1)
left, right = 0.437 + (0.388 - 0.437) * t, 0.518 + (0.49 - 0.518) * t
below = y >= 0.56
keep = np.where(below, False, keep)
# Below the horizon, in each row only the longest run of trunk-coloured pixels (grey-brown, darker than the sand).
barky = (lum < 0.52) & (b < r * 1.08)
h, w = lum.shape
rows = range(int(0.56 * h), int(0.845 * h))
runs = []
for row in rows:
    c0, c1 = int(left[row, 0] * w), int(right[row, 0] * w)
    run, best, start = 0, (0, 0), c0
    for col in range(c0, c1 + 1):
        if col <= c1 and barky[row, col]:
            if run == 0:
                start = col
            run += 1
            if run > best[1] - best[0]:
                best = (start, col + 1)
        else:
            run = 0
    runs.append(best)
# The edges of a trunk change slowly from row to row: take the median over 15 rows.
runs = np.array(runs, np.float32)
for i, row in enumerate(rows):
    near = runs[max(0, i - 7):i + 8]
    keep[row, int(np.median(near[:, 0])):int(np.median(near[:, 1]))] = True
j[..., 3] = tidy(keep.astype(np.float32))
j = grade(j)[int(0.12 * j.shape[0]):int(0.845 * j.shape[0]), int(0.29 * j.shape[1]):int(0.91 * j.shape[1])]
jw, jh = 1024, int(round(1024 * j.shape[0] / j.shape[1]))
j = resize(j, jw, jh)

def greens(name, box, bright=1.0, keep=0.85):
    a = load(name)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    a[..., 3] = tidy(((g >= r * 0.9) & (g > b * 1.15)).astype(np.float32))
    h, w = a.shape[:2]
    x0, y0, x1, y1 = box
    return grade(a[int(y0 * h):int(y1 * h), int(x0 * w):int(x1 * w)], keep, bright)

c = greens('creosote_1', (0.18, 0.12, 0.76, 0.97), 0.86, 0.68)
ch = 1024
cw = int(round(ch * c.shape[1] / c.shape[0]))
c = resize(c, cw, ch)
p = greens('juniper_0', (0.13, 0.0, 0.88, 0.62), 0.9)
pw = 1024
ph = int(round(pw * p.shape[0] / p.shape[1]))
p = resize(p, pw, ph)

# The sheet, row 0 at the top while putting it together: Joshua on the left (foot at the bottom),
# juniper top right, creosote bottom right.
sheet = np.zeros((2048, 2048, 4), np.float32)
sheet[2048 - jh:, 0:1024] = j
cx = 1024 + (1024 - cw) // 2
sheet[2048 - ch:, cx:cx + cw] = c
sheet[1024 - ph:1024, 1024:1024 + pw] = p
sheet = bleed(sheet)
cards = {
    # u0, v0, u1, v1 (v up from the bottom), and where across the card the foot stands.
    'joshua': [0.0, 0.0, 0.5, jh / 2048, (0.44 - 0.29) / 0.62],
    'creosote': [cx / 2048, 0.0, (cx + cw) / 2048, 0.5, 0.5],
    'juniper': [0.5, 0.5, 1.0, 0.5 + ph / 2048, 0.5],
}
im = bpy.data.images.new('plants', 2048, 2048, alpha=True)
im.pixels = sheet[::-1].ravel().tolist()
im.filepath_raw = f'{OUT}/T_Mojave_Plants.png'
im.file_format = 'PNG'
im.save()
json.dump({k: [round(v, 4) for v in vals] for k, vals in cards.items()}, open(f'{OUT}/plant_cards.json', 'w'), indent=1)
print('CARDS', json.dumps({k: [round(v, 4) for v in vals] for k, vals in cards.items()}), 'aspects', round(jw / jh, 3), round(cw / ch, 3), round(pw / ph, 3))
