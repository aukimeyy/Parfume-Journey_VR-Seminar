"""The ghost flower (Mohavea confertiflora), the hero plant of the Mojave Ghost world (Phase 5.5).

  blender -b --python-exit-code 1 --python build_ghost_flower.py -- <out folder> <folder with ghost-flower_*.jp(e)g> [ground picture for the previews]

Writes T_GhostFlower_Albedo.png (1024, cut-out), GhostFlower_{A..D}_{Open,Half}.fbx at real size (pivot at the foot, LOD0-2),
stats.json (triangles, sizes, read back from the FBX files) and the previews.
- A flower is five loose lobes (two upper, three lower) that overlap into a cup, the palate with its dark red blotch and
  yellow tip, and five sepals. A lobe is a flat petal bent along a curve: _Half only bends it differently, so the petal keeps
  its length and its picture. Stems, leaves, buds and flower places are the same in both states (same random seed).
- The petals are painted (spot rows along the veins, ragged edges), so they carry no light or shadow; the long leaves are cut from the CC0 photos,
  straightened along their midrib and evened out.
The fullest side of a plant looks along -Y here, which is +Z in Unity.
Vertex colours: R = sway in the wind, G = 1 on petals and palate, B = 0, A = 1. Lengths in the flower code are centimetres.
"""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector as V

args = sys.argv[sys.argv.index("--") + 1:]
out, photos, ground_picture = args[0], args[1], args[2] if len(args) > 2 else None
SIZE, SS = 1024, 2
UP = V((0, 0, 1))

# Tiles in the texture: left, bottom, width, height in pixels.
TILES = {"upper1": (0, 624, 352, 400), "upper2": (352, 624, 352, 400), "side": (704, 624, 320, 400), "lower": (704, 0, 320, 368),
         "whole": (0, 368, 256, 256), "palate": (256, 368, 224, 256), "bud": (480, 368, 128, 256), "sepal": (608, 368, 64, 256),
         "broad": (672, 368, 144, 256), "small": (816, 368, 64, 256),
         "leaf1": (0, 0, 120, 368), "leaf2": (120, 0, 140, 368), "leaf3": (260, 0, 104, 368), "leaf4": (364, 0, 104, 368), "stem": (576, 0, 128, 368)}


def srgb(*c):
    return np.array(c, np.float32) / 255


CREAM, THROAT, MAROON, YELLOW = srgb(228, 228, 205), srgb(212, 218, 166), srgb(116, 18, 42), srgb(232, 172, 34)
GREEN, PALE, YOUNG = srgb(126, 140, 98), srgb(178, 186, 142), srgb(150, 162, 108)


# ---------------------------------------------------------------- pictures

def pixels(path):
    """A picture as rows from the bottom up, 0 to 1 as stored in the file."""
    image = bpy.data.images.load(path)
    image.colorspace_settings.name = "Non-Color"
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    bpy.data.images.remove(image)
    return a.reshape(h, w, 4)


def write(a, path):
    image = bpy.data.images.new("out", a.shape[1], a.shape[0], alpha=True)
    image.colorspace_settings.name = "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    image.filepath_raw, image.file_format = path, "PNG"
    image.save()
    bpy.data.images.remove(image)


def smooth(rng, shape, cells):
    """Soft noise, about -1 to 1, with ``cells`` = (down, across) bumps."""
    g = rng.normal(0, 0.6, (cells[0] + 2, cells[1] + 2))
    y, x = np.linspace(0, cells[0], shape[0]), np.linspace(0, cells[1], shape[1])
    iy, ix = np.minimum(y.astype(int), cells[0]), np.minimum(x.astype(int), cells[1])
    fy, fx = y - iy, x - ix
    fy, fx = (fy * fy * (3 - 2 * fy))[:, None], (fx * fx * (3 - 2 * fx))[None]
    p = g[iy][:, ix] * (1 - fx) + g[iy][:, ix + 1] * fx
    return p * (1 - fy) + (g[iy + 1][:, ix] * (1 - fx) + g[iy + 1][:, ix + 1] * fx) * fy


def ragged(rng, span, steps, depth):
    """Teeth along an edge: a jagged line through random knots, as a function."""
    knots = [-span]
    while knots[-1] < span:
        knots.append(knots[-1] + rng.uniform(*steps))
    heights = rng.uniform(0, 1, len(knots)) ** 1.3 * depth
    return lambda x: np.interp(x, knots, heights)


def blend(rgb, colour, amount):
    return rgb * (1 - amount[..., None]) + colour * amount[..., None]


def finish(rgb, alpha, name):
    """Down to the tile's size, colours averaged only where the plant is."""
    _, _, w, h = TILES[name]
    a = np.dstack([rgb, np.clip(alpha, 0, 1)]).reshape(h, SS, w, SS, 4)
    cover = a[..., 3:]
    small = (a[..., :3] * cover).sum((1, 3)) / np.maximum(cover.sum((1, 3)), 1e-4)
    return np.dstack([small, cover.mean((1, 3))[..., 0]])


def bleed(a, name, steps=110):
    """Carries a tile's own colours into its cut-away pixels, so the edges have no rim in the mipmaps."""
    x, y, w, h = TILES[name]
    tile = a[y:y + h, x:x + w]
    solid = tile[..., 3] > 0.6
    have = solid & (tile[..., 0] - tile[..., 1] < 0.03) if solid.any() and name in ("whole", *PETALS) else solid
    rgb = tile[..., :3] * have[..., None]
    mean = rgb.sum((0, 1)) / max(have.sum(), 1)
    have = have.astype(np.float32)
    for _ in range(steps):
        p, q = np.pad(rgb, ((1, 1), (1, 1), (0, 0))), np.pad(have, 1)
        total = sum(p[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        n = sum(q[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] for dy in (-1, 0, 1) for dx in (-1, 0, 1))
        fill = (have == 0) & (n > 0)
        rgb[fill], have[fill] = total[fill] / n[fill][:, None], 1
    rgb[have == 0] = mean
    tile[~solid, :3] = rgb[~solid]


# ---------------------------------------------------------------- petals: one shape for the picture and the mesh

class Petal:
    """A flat lobe: x across, s from the tube to the edge (cm). ``spots`` = (vein step in degrees, from, to, density)."""

    def __init__(self, tile, seed, length, half, spots, skew):
        self.tile, self.seed, self.length, self.half, self.spots, self.skew = tile, seed, length, half, spots, skew
        x, y, w, h = TILES[tile]
        self.scale = min((w / 2 - 6) / half, (h - 12) / length)
        self.middle, self.foot = x + w / 2, y + 5

    def width(self, s):
        t = np.clip(s / self.length, 0, 1.1)
        return 0.22 + (self.half - 0.22) * np.clip(1.2 * t, 0, 1) ** 1.25

    def top(self, x):
        u = np.clip(x / self.half, -1, 1)
        return self.length * (1 - 0.13 * u * u - 0.1 * np.abs(u) ** 5 + self.skew * u - abs(self.skew))

    def uv(self, x, s):
        return (self.middle + x * self.scale) / SIZE, (self.foot + s * self.scale) / SIZE

    def paint(self):
        _, _, w, h = TILES[self.tile]
        rng = np.random.default_rng(self.seed)
        px = self.scale * SS
        gx, gy = np.meshgrid((np.arange(w * SS) + 0.5) / px - w / 2 / self.scale, (np.arange(h * SS) + 0.5) / px - 5 / self.scale)
        shape, L = gx.shape, self.length
        r, a = np.hypot(gx, gy + 0.55), np.arctan2(gx, gy + 0.55)
        t = np.clip(gy / L, 0, 1)

        # Outline: big notches, teeth and a fine fringe at the top; the sides fray towards the corners.
        big, teeth, fine = ragged(rng, 2, (0.3, 0.6), 0.36), ragged(rng, 2, (0.09, 0.24), 0.2), ragged(rng, 2, (0.03, 0.07), 0.06)
        edge = self.top(gx) - 0.02 - big(gx) - teeth(gx) - fine(gx)
        fray = [ragged(rng, 4, (0.1, 0.3), 0.18) for _ in range(2)]
        side = self.width(gy) * 0.985 - np.where(gx < 0, fray[0](gy), fray[1](gy)) * np.clip((t - 0.5) / 0.25, 0, 1)
        inside = np.minimum(edge - gy, side - np.abs(gx))
        alpha = np.clip(inside * px + 0.5, 0, 1) * (gy > -0.06)

        # Skin: cream, greener towards the tube, thin towards the edge, with fine forking veins.
        rgb = np.broadcast_to(CREAM, (*shape, 3)).copy()
        rgb = blend(rgb, THROAT, np.clip(1 - t / 0.5, 0, 1) ** 1.2 * 0.9)
        rgb = rgb * (1 + 0.018 * smooth(rng, shape, (9, 9)) + 0.012 * smooth(rng, shape, (90, 70)))[..., None]
        for step, start, strong in ((0.085, 0.0, 0.05), (0.0425, 0.45, 0.045)):
            wave = a / step + 0.5 * (step < 0.1) + 0.45 * smooth(rng, shape, (9, 6))
            away = np.abs(wave - np.round(wave)) * step * r
            rgb = blend(rgb, srgb(204, 202, 150), np.exp(-(away / 0.009) ** 2) * strong * 4 * np.clip((t - start) * 5, 0, 1))
        rgb = blend(rgb, srgb(236, 236, 218), np.clip(1 - inside / 0.14, 0, 1) * 0.45)

        # Spots: rows along the veins, dense small dots in the throat, long drops further out.
        step, first, last, density = self.spots
        reach = 0.94 * math.atan2(self.half, L * 0.8 + 0.55)
        for k in range(-60, 61):
            angle = math.radians(step) * (k + 0.5)
            if abs(angle) > reach:
                continue
            stop = last * (1 - 0.3 * (angle / reach) ** 2) * rng.uniform(0.72, 1.12)
            s = first + rng.uniform(0, 0.16)
            while s < stop:
                far = (s - first) / (last - first)
                if rng.random() < density * (1 - 0.35 * far):
                    turn = angle + rng.normal(0, math.radians(step) * 0.16)
                    q = s + 0.55
                    cx, cy = q * math.sin(turn), q * math.cos(turn) - 0.55
                    long = (0.021 + 0.021 * min(1, far * 1.5)) * rng.uniform(0.7, 1.2)
                    wide = max(long * rng.uniform(0.42, 0.72), 0.013)
                    n = int(3 * long * px) + 3
                    ix, iy = int((cx + w / 2 / self.scale) * px), int((cy + 5 / self.scale) * px)
                    part = np.s_[max(iy - n, 0):iy + n, max(ix - n, 0):ix + n]
                    dx, dy = gx[part] - cx, gy[part] - cy
                    along, across = dx * math.sin(turn) + dy * math.cos(turn), dx * math.cos(turn) - dy * math.sin(turn)
                    d = np.sqrt((along / long) ** 2 + (across / wide) ** 2)
                    tint = MAROON * rng.uniform(0.85, 1.2)
                    rgb[part] = blend(rgb[part], srgb(206, 140, 132), np.clip(1.9 - d, 0, 1) * 0.22)
                    rgb[part] = blend(rgb[part], tint, np.clip((1.05 - d) * wide * px * 0.8, 0, 1) * rng.uniform(0.82, 1))
                s += (0.075 + 0.075 * far) * rng.uniform(0.75, 1.3)
        return finish(rgb, alpha, self.tile)


PETALS = {"upper1": Petal("upper1", 3, 3.15, 1.52, (3.1, 0.55, 2.4, 0.86), 0.03), "upper2": Petal("upper2", 8, 3.1, 1.5, (3.0, 0.55, 2.3, 0.86), -0.04),
          "side": Petal("side", 21, 2.8, 1.25, (3.7, 0.8, 2.15, 0.72), 0.05), "lower": Petal("lower", 34, 2.75, 1.25, (3.9, 1.1, 2.2, 0.66), -0.02)}


def grid(name, seed):
    _, _, w, h = TILES[name]
    u, v = np.meshgrid((np.arange(w * SS) + 0.5) / (w * SS) * 2 - 1, (np.arange(h * SS) + 0.5) / (h * SS))
    return np.random.default_rng(seed), u, v, u.shape


def paint_palate():
    """v = 0 where it leaves the lower lip, 1 inside the throat."""
    rng, u, v, shape = grid("palate", 5)
    rgb = np.broadcast_to(srgb(241, 237, 204), (*shape, 3)).copy()
    rgb = blend(rgb, srgb(236, 224, 150), np.clip((v - 0.4) * 1.6, 0, 1) * 0.7)
    rgb = blend(rgb, srgb(206, 200, 140), np.exp(-(u / 0.05) ** 2) * np.clip(0.55 - v, 0, 1) * 0.9)
    noise = 0.05 * smooth(rng, shape, (12, 12)) + 0.05 * smooth(rng, shape, (34, 34))
    gold = 1 - np.hypot(u / 0.42, (v - 0.82) / 0.13)
    rgb = blend(rgb, YELLOW, np.clip((gold + noise) * 6, 0, 1))
    rgb = blend(rgb, srgb(196, 112, 22), np.clip((gold + noise - 0.45) * 3, 0, 1) * 0.5)
    # The blotch: broad towards the lip, with ragged runs, split a little in the middle.
    blot = 1 - np.sqrt((u / (0.3 + 0.3 * v)) ** 2 + ((v - 0.57) / np.where(v < 0.57, 0.24, 0.13)) ** 2) - 0.25 * np.exp(-(u / 0.07) ** 2) * (v < 0.45)
    rgb = blend(rgb, srgb(104, 12, 34) * 1.0, np.clip((blot + noise * 3.2) * 14, 0, 1))
    rgb = blend(rgb, srgb(60, 6, 20), np.clip((blot + noise - 0.4) * 3, 0, 1) * 0.6)
    for _ in range(16):
        cx, cy = rng.uniform(-0.85, 0.85), rng.uniform(0.04, 0.3)
        rgb = blend(rgb, MAROON, np.clip((1 - np.hypot((u - cx) / 0.03, (v - cy) / 0.02)) * 4, 0, 1))
    outline = 0.94 * np.sqrt(np.clip(1 - np.abs((v - 0.45) / 0.56) ** 2.6, 0, 1)) - np.abs(u)
    return finish(rgb, np.clip(outline * shape[1] / 2 + 0.5, 0, 1), "palate")


def paint_bud():
    """Wraps once round the bud: furled cream petals, green at the foot."""
    rng, u, v, shape = grid("bud", 6)
    rgb = np.broadcast_to(srgb(226, 220, 172), (*shape, 3)).copy()
    twist = u * 2.5 + v * 0.7
    fold = twist - np.floor(twist)
    rgb = rgb * (0.86 + 0.18 * np.clip(fold * 3, 0, 1))[..., None]
    fine = (u * 17 + v * 2 + 0.3 * smooth(rng, shape, (6, 6)))
    rgb = blend(rgb, srgb(184, 160, 110), np.exp(-((fine - np.round(fine)) / 0.13) ** 2) * 0.4 * (v > 0.2))
    rgb = blend(rgb, GREEN, np.clip(1 - v / 0.32, 0, 1) * 0.85)
    for _ in range(46):
        cx, cy = rng.uniform(-1, 1), rng.uniform(0.3, 0.8)
        rgb = blend(rgb, srgb(150, 70, 66), np.clip((1 - np.hypot((u - cx) / 0.035, (v - cy) / 0.018)) * 3, 0, 1) * 0.7)
    return finish(rgb, np.ones(shape), "bud")


def hairs(rgb, alpha, rng, count, length, colour, where, fringe=False):
    """Short pale strokes; as a fringe they also stand out past the edge (``where`` gives pixel x, y and a direction)."""
    h, w = alpha.shape
    for _ in range(count):
        x, y, d = where(rng)
        n = length * rng.uniform(0.6, 1.3)
        steps = int(n) + 1
        for i in range(steps):
            px, py = int(x + math.sin(d) * i), int(y + math.cos(d) * i)
            if 0 <= px < w - 1 and 0 <= py < h - 1:
                part = np.s_[py:py + 2, px:px + 2]
                fade = 1 - 0.5 * i / steps
                rgb[part] = rgb[part] * (1 - 0.5 * fade) + colour * 0.5 * fade if not fringe or alpha[py, px] > 0.5 else colour
                if fringe:
                    alpha[part] = 1


# Each leaf's outline: half width (share of its tile) from foot to tip.
LEAF_V = [0, 0.05, 0.15, 0.3, 0.5, 0.7, 0.85, 0.95, 1]
LEAF_W = {"long": [0.34, 0.42, 0.62, 0.84, 0.88, 0.66, 0.4, 0.17, 0.02], "broad": [0.16, 0.24, 0.6, 0.88, 0.8, 0.52, 0.28, 0.12, 0.02],
          "sepal": [0.6, 0.7, 0.86, 0.88, 0.7, 0.48, 0.27, 0.12, 0.02]}


def leaf_kind(tile):
    return tile if tile in LEAF_W else "long"


def leaf_width(tile, v):
    return np.interp(v, LEAF_V, LEAF_W[leaf_kind(tile)])


def paint_leaf(name, seed, photo=None, line=None):
    """A leaf standing on its foot. ``line`` = (x, y, half width) down the midrib in the photo, foot first, y from the top."""
    rng, u, v, shape = grid(name, seed)
    wide = leaf_width(name, v)
    across = np.clip(u / wide, -1, 1)
    base = GREEN if name.startswith("leaf") or name == "broad" else YOUNG
    if photo:
        a = pixels(f"{photos}/{photo}")
        points = np.array(line, float)
        at = np.r_[0, np.cumsum(np.hypot(*np.diff(points[:, :2], axis=0).T))]
        at /= at[-1]
        cx, cy, half = (np.interp(v, at, points[:, i]) for i in range(3))
        # The midrib's direction, taken over a stretch, so the straightened leaf has no kinks.
        ends = [[np.interp(np.clip(v[:, 0] + k, 0, 1), at, points[:, i]) for k in (-0.12, 0.12)] for i in (0, 1)]
        tx, ty = ends[0][1] - ends[0][0], ends[1][1] - ends[1][0]
        n = np.hypot(tx, ty)
        nx, ny = (-ty / n)[:, None], (tx / n)[:, None]
        h, w = a.shape[:2]
        sx, sy = cx + nx * across * half * 0.8, cy + ny * across * half * 0.8
        fx, fy = np.clip(sx, 0, w - 2), np.clip(h - 1 - sy, 0, h - 2)
        ix, iy = fx.astype(int), fy.astype(int)
        fx, fy = (fx - ix)[..., None], (fy - iy)[..., None]
        cut = ((a[iy, ix] * (1 - fx) + a[iy, ix + 1] * fx) * (1 - fy) + (a[iy + 1, ix] * (1 - fx) + a[iy + 1, ix + 1] * fx) * fy)[..., :3]
        # Even light: divide by the light along the leaf, keep the pattern across it.
        rows = np.median(cut, axis=1)
        kernel = np.hanning(121)
        rows = np.stack([np.convolve(np.pad(rows[:, i], 60, "edge"), kernel / kernel.sum(), "valid") for i in range(3)], 1)
        ratio = cut / rows[:, None]
        rgb = np.clip(0.4 * ratio + 0.6 * ratio.mean(2, keepdims=True), 0.72, 1.4) * base
    else:
        rgb = np.broadcast_to(base, (*shape, 3)).copy()
        rgb = rgb * (1 + 0.05 * smooth(rng, shape, (12, 6)) + 0.05 * smooth(rng, shape, (110, 40)))[..., None]
        side = v * 9 - np.abs(across) * 1.6
        rgb = blend(rgb, PALE, np.exp(-((side - np.round(side)) / 0.09) ** 2) * 0.16)
        rgb = blend(rgb, PALE, np.exp(-(across / 0.09) ** 2) * 0.55 * (1 - 0.6 * v))
    rgb = blend(rgb, PALE, np.clip((np.abs(across) - 0.82) / 0.18, 0, 1) * 0.45)
    rgb = blend(rgb, srgb(170, 172, 112), np.clip(v - 0.8, 0, 1) * 1.6)
    alpha = (np.abs(u) < wide).astype(np.float32)
    h, w = shape

    def over(rng):
        y = rng.uniform(0.02, 0.95)
        x = rng.uniform(-0.9, 0.9) * float(leaf_width(name, y))
        return (x + 1) / 2 * w, y * h, rng.normal(0, 0.5) + 0.7 * np.sign(x)

    def edge(rng):
        y, s = rng.uniform(0.02, 0.97), rng.choice((-1, 1))
        return (s * float(leaf_width(name, y)) * 0.96 + 1) / 2 * w, y * h, s * rng.uniform(0.7, 1.3)
    hairs(rgb, alpha, rng, 260, 9, srgb(206, 210, 176), over)
    if w > 200:
        hairs(rgb, alpha, rng, 20, 9, srgb(190, 196, 156), edge, True)
    return finish(rgb, alpha, name)


def paint_stem():
    """v = 0 at the ground (red-brown), 1 at the top (green)."""
    rng, u, v, shape = grid("stem", 9)
    rgb = blend(np.broadcast_to(srgb(150, 112, 86), (*shape, 3)).copy(), srgb(142, 148, 102), np.clip((v - 0.15) * 1.5, 0, 1))
    rgb = rgb * (1 + 0.05 * smooth(rng, shape, (8, 26)) + 0.04 * smooth(rng, shape, (90, 60)))[..., None]
    alpha = np.ones(shape)
    h, w = shape
    hairs(rgb, alpha, rng, 900, 9, srgb(212, 206, 180), lambda r: (r.uniform(0, w), r.uniform(0, h), r.normal(0, 1.0)))
    return finish(rgb, alpha, "stem")


atlas = np.zeros((SIZE, SIZE, 4), np.float32)
atlas[..., :3] = GREEN


def place(name, picture):
    x, y, w, h = TILES[name]
    atlas[y:y + h, x:x + w] = picture
    bleed(atlas, name)


for name, petal in PETALS.items():
    place(name, petal.paint())
place("palate", paint_palate())
place("bud", paint_bud())
place("stem", paint_stem())
place("leaf1", paint_leaf("leaf1", 11, "ghost-flower_612975213.jpg", [(647, 950, 32), (610, 920, 37), (510, 840, 42), (395, 715, 32), (297, 590, 21), (253, 519, 13), (222, 484, 3)]))
place("leaf2", paint_leaf("leaf2", 12, "ghost-flower_30173489.jpg", [(1003, 839, 10), (1060, 810, 26), (1127, 783, 39), (1200, 753, 49), (1260, 719, 44), (1350, 648, 24), (1443, 581, 12), (1501, 537, 3)]))
place("leaf3", paint_leaf("leaf3", 13, "ghost-flower_254745566.jpg", [(1041, 692, 10), (1110, 668, 19), (1167, 636, 21), (1231, 599, 17), (1330, 547, 13), (1410, 506, 7), (1460, 482, 2)]))
place("leaf4", paint_leaf("leaf4", 14))
for i, name in enumerate(("broad", "small", "sepal")):
    place(name, paint_leaf(name, 15 + i))


# ---------------------------------------------------------------- shapes

class Mesh:
    """Collects parts; every part gets smooth normals of its own."""

    def __init__(self):
        self.points, self.normals, self.uvs, self.petal, self.faces = [], [], [], [], []

    def part(self, points, uvs, faces, front, petal=0):
        """``front`` = the direction the part's upper side looks in."""
        p, normals = np.array([q[:] for q in points], float), np.zeros((len(points), 3))
        for turned in (False, True):
            for f in faces:
                for k in range(1, len(f) - 1):
                    normals[[f[0], f[k], f[k + 1]]] += np.cross(p[f[k]] - p[f[0]], p[f[k + 1]] - p[f[0]])
            if turned or (normals.sum(0) * np.array(front[:])).sum() >= 0:
                break
            faces, normals = [f[::-1] for f in faces], normals * 0
        self.add(p, normals, uvs, faces, petal)

    def add(self, points, normals, uvs, faces, petal):
        start = len(self.points)
        n = np.array(normals, float)
        self.points += list(points)
        self.normals += list(n / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None])
        self.uvs += uvs
        self.petal += [petal] * len(points)
        self.faces += [[start + i for i in f] for f in faces]


def sheet(rows, columns):
    """Two triangles per cell, cut along the diagonal that leans to the middle."""
    faces = []
    for r in range(rows):
        for c in range(columns):
            a, b = r * (columns + 1) + c, (r + 1) * (columns + 1) + c
            faces += [[a, a + 1, b + 1], [a, b + 1, b]] if c >= columns / 2 else [[a, a + 1, b], [a + 1, b + 1, b]]
    return faces


# Lobe: petal, direction round the flower (degrees), mirrored, bend from the flower's axis (degrees) at 0, .3, .5, .8 and 1 of its length, layer.
BEND = {"Open": {"upper": (10, 22, 50, 56, 64), "side": (12, 32, 60, 66, 76), "lower": (12, 34, 62, 74, 92)},
        "Half": {"upper": (9, 18, 16, 3, -14), "side": (9, 20, 17, 0, -22), "lower": (9, 22, 20, 1, -18)}}
LOBES = [("upper1", "upper", 48, False, 0.03), ("upper2", "upper", 132, False, 0.06), ("side", "side", 206, False, 0.0), ("side", "side", 334, True, 0.01), ("lower", "lower", 270, False, -0.03)]


def dome(state, kind, length, change):
    """Distance from the axis and height along the lobe."""
    t = np.linspace(0, 1, 61)
    bend = np.radians(np.interp(t, (0, 0.3, 0.5, 0.8, 1), BEND[state][kind]) + change * t)
    step = length / 60
    return t * length, 0.24 + np.r_[0, np.cumsum(np.sin((bend[1:] + bend[:-1]) / 2) * step)], np.r_[0, np.cumsum(np.cos((bend[1:] + bend[:-1]) / 2) * step)]


def flower(mesh, frame, size, state, seed, lod):
    """``frame`` = foot (m), right, towards the upper lip, axis."""
    rng = np.random.default_rng(seed)
    foot, right, lip, axis = frame

    def world(x, y, z):
        return foot + (right * float(x) + lip * float(y) + axis * float(z)) * size / 100

    if lod == 2:
        far = {"Open": (2.5, 2.05, 1.0), "Half": (0.95, 2.85, 1.0)}[state]
        x, y, w, h = TILES["whole"]
        ring = [(math.cos(math.radians(60 * k + 30)), math.sin(math.radians(60 * k + 30))) for k in range(6)]
        points = [world(0, 0, far[2])] + [world(c * far[0], s * far[0], far[1]) for c, s in ring]
        uvs = [((x + w / 2) / SIZE, (y + h / 2) / SIZE)] + [((x + w / 2 + c * w / 2 * 0.99) / SIZE, (y + h / 2 + s * h / 2 * 0.99) / SIZE) for c, s in ring]
        mesh.part(points, uvs, [[0, k + 1, (k + 1) % 6 + 1] for k in range(6)], axis, 1)
        return

    for name, kind, turn, mirrored, layer in LOBES:
        petal = PETALS[name]
        s_, rho_, z_ = dome(state, kind, petal.length, rng.uniform(-7, 9))
        columns, levels = ((5 if kind == "upper" else 4), (0, 0.3, 0.52, 0.74, 0.89, 1)) if lod == 0 else (2, (0, 0.42, 0.75, 1))
        phase, curl, swing = rng.uniform(0, 6.28), rng.uniform(0.8, 1.25), rng.uniform(-3, 3)
        points, uvs, cup = [], [], []
        for level in levels:
            for c in range(columns + 1):
                u = 2 * c / columns - 1
                x = u * petal.width(level * petal.length)
                s = level * petal.top(x)
                rho, z = np.interp(s, s_, rho_), np.interp(s, s_, z_)
                angle = math.radians(turn + swing * level) + (-1 if not mirrored else 1) * x / max(rho * (0.97 if state == "Open" else 1.35), 0.34)
                # The frill: waves that grow towards the edge; the corners bend back when open and in when half closed.
                wave = level ** 2.5 * curl * (0.15 * math.sin(3.1 * x + phase) + (0.07 if state == "Open" else -0.03) * math.cos(6.1 * x + phase))
                rho += layer * (0.15 + level ** 2) + wave * 0.6
                z += wave - (0.16 * u * u * level ** 3 if state == "Open" else 0.05 * u * u * level)
                points.append(world(rho * math.cos(angle), rho * math.sin(angle), z))
                uvs.append(petal.uv(x, s))
                lean = math.atan2(np.interp(s + 0.1, s_, rho_) - np.interp(s - 0.1, s_, rho_), np.interp(s + 0.1, s_, z_) - np.interp(s - 0.1, s_, z_))
                cup.append((axis * math.sin(lean) - (right * math.cos(angle) + lip * math.sin(angle)) * math.cos(lean))[:])
        outward = right * math.cos(math.radians(turn)) + lip * math.sin(math.radians(turn))
        mesh.part(points, uvs, sheet(len(levels) - 1, columns), axis * 0.8 - outward, 1)
        # Lit mostly as one cup, so the lobes do not show as separate slabs where they meet.
        for i, n in enumerate(cup):
            n = 0.8 * np.array(n) + 0.2 * mesh.normals[i - len(cup)]
            mesh.normals[i - len(cup)] = n / np.linalg.norm(n)

    # The palate: a swollen, two-humped tongue from the lower lip over to the throat.
    across = 6 if lod == 0 else 2
    path = [(0, -0.98, 0.95, 0.5), (0.25, -0.78, 1.4, 0.54), (0.52, -0.42, 1.62, 0.54), (0.78, -0.08, 1.54, 0.48), (1, 0.12, 1.2, 0.4)]
    path = path if lod == 0 else [path[0], (0.45, -0.5, 1.62, 0.54), path[4]]
    narrow = 1 if state == "Open" else 0.34
    x0, y0, w, h = TILES["palate"]
    points, uvs = [], []
    for v, y, z, half in path:
        for c in range(across + 1):
            u = 2 * c / across - 1
            drop = 0.62 * half * u * u + (0.09 if u == 0 and v < 0.6 and lod == 0 else 0)
            points.append(world(u * half * narrow, (y + 0.12 * u * u) * narrow, (z - drop) * (1 if state == "Open" else 0.8)))
            uvs.append(((x0 + w / 2 + u * (w / 2 - 3)) / SIZE, (y0 + 3 + v * (h - 6)) / SIZE))
    mesh.part(points, uvs, sheet(len(path) - 1, across), axis, 1)

    for k in range(5 if lod == 0 else 3):
        a = math.radians((72 if lod == 0 else 120) * k + 36 + rng.uniform(-12, 12))
        d = right * math.cos(a) + lip * math.sin(a)
        blade(mesh, foot + d * 0.0012, (axis * 1.0 + d * rng.uniform(0.55, 0.95)).normalized(), d, 0.0165 * size * rng.uniform(0.85, 1.15), 0.0027, 0.25, "sepal", 2 if lod == 0 else 1, 1)


def blade(mesh, foot, direction, out_, length, half, droop, tile, rows, columns, twist=0.0):
    """A leaf from ``foot``; ``out_`` = away from the stem, ``droop`` = how far it bends down (rad), ``half`` = half its greatest width."""
    x0, y0, w, h = TILES[tile]
    side = direction.cross(out_ if abs(direction.dot(out_)) < 0.98 else UP).normalized()
    if rows == 0:
        # Two triangles: foot, both sides at the widest place, tip.
        bend = direction - UP * droop * 0.3
        middle, tip = foot + direction * length * 0.4, foot + bend * length
        upper = side.cross(direction)
        uvs = [((x0 + w * (0.5 + 0.5 * u)) / SIZE, (y0 + h * v) / SIZE) for u, v in ((0, 0.01), (-0.97, 0.4), (0.97, 0.4), (0, 0.99))]
        mesh.part([foot, middle - side * half * 1.2, middle + side * half * 1.2, tip], uvs, [[0, 2, 3], [0, 3, 1]], upper if upper.z > 0 else -upper)
        return
    levels = {1: (0, 1), 2: (0, 0.42, 1), 3: (0, 0.35, 0.72, 1), 4: (0, 0.2, 0.46, 0.75, 1)}[rows]
    points, uvs, p, d, last = [], [], foot.copy(), direction.copy(), 0
    up = side.cross(d).normalized()
    up = up if up.dot(UP) >= 0 or abs(up.z) < 0.05 else -up
    for v in levels:
        d = (direction - UP * droop * (last + v) / 2 * 1.2 + out_ * 0.12 * v).normalized()
        p, last = p + d * length * (v - last), v
        turn = side * math.cos(twist * v) + up * math.sin(twist * v)
        if v == 1:
            points.append(p)
            uvs.append(((x0 + w / 2) / SIZE, (y0 + h * 0.995) / SIZE))
            break
        # A little wider than the picture's outline, so the cut-out makes the edge, not the mesh.
        share = min(1, float(leaf_width(tile, v)) * (1.12 if v == 0 else 1.1) + 0.03)
        for c in range(columns + 1):
            u = 2 * c / columns - 1
            points.append(p + turn * u * share * half + up * abs(u) * share * half * 0.42)
            uvs.append(((x0 + w * (0.5 + 0.5 * u * share)) / SIZE, (y0 + h * max(v, 0.005)) / SIZE))
    n = columns + 1
    faces = sheet(len(levels) - 2, columns) if len(levels) > 2 else []
    end = (len(levels) - 2) * n
    faces += [[end + c, end + c + 1, end + n] for c in range(columns)]
    mesh.part(points, uvs, faces, up)


def tube(mesh, points, radii, sides, low=0.0, high=1.0, tile="stem", cap=False):
    """A round stem; its picture runs from ``low`` to ``high`` along it."""
    x0, y0, w, h = TILES[tile]
    p, n, uvs, rings = [], [], [], len(points)
    for i, (at, r) in enumerate(zip(points, radii)):
        d = (points[min(i + 1, rings - 1)] - points[max(i - 1, 0)]).normalized()
        a = d.cross(V((1, 0, 0)) if abs(d.x) < 0.8 else V((0, 1, 0))).normalized()
        b = d.cross(a)
        for k in range(sides + 1):
            t = 2 * math.pi * k / sides
            out_ = a * math.cos(t) + b * math.sin(t)
            p.append((at + out_ * r)[:])
            n.append(out_[:])
            uvs.append(((x0 + 2 + (w - 4) * k / sides) / SIZE, (y0 + 2 + (h - 4) * (low + (high - low) * i / (rings - 1))) / SIZE))
    faces = []
    for i in range(rings - 1):
        for k in range(sides):
            a, b = i * (sides + 1) + k, (i + 1) * (sides + 1) + k
            faces += [[a, a + 1, b + 1]] + ([] if cap and i == rings - 2 else [[a, b + 1, b]])
    mesh.add(p, n, uvs, faces, 0)


def bud(mesh, foot, direction, length, lod):
    if lod == 2:
        return
    path = ((0, 0.3), (0.28, 1), (0.66, 0.82), (1, 0.02)) if lod == 0 else ((0, 0.4), (0.4, 1), (1, 0.02))
    tube(mesh, [foot + direction * length * t for t, _ in path], [r * length * 0.21 for _, r in path], 6 if lod == 0 else 3, tile="bud", cap=True)
    for k in range(3 if lod == 0 else 0):
        side = direction.cross(UP if abs(direction.z) < 0.9 else V((1, 0, 0))).normalized()
        a = 2 * math.pi * k / 3
        d = side * math.cos(a) + direction.cross(side) * math.sin(a)
        blade(mesh, foot + d * length * 0.05, (direction + d * 0.42).normalized(), d, length * 0.72, 0.0027, 0, "sepal", 2, 1)


# ---------------------------------------------------------------- plants

def heading(azimuth, elevation):
    a, e = math.radians(azimuth), math.radians(elevation)
    return V((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))


def curve(foot, azimuth, start, end, length, steps):
    """A stem's middle line that rises from ``start`` to ``end`` degrees."""
    points = [foot.copy()]
    for i in range(steps):
        points.append(points[-1] + heading(azimuth, start + (end - start) * ((i + 0.5) / steps) ** 0.7) * length / steps)
    return points


def along(points, t):
    f = min(max(t, 0), 0.9999) * (len(points) - 1)
    return points[int(f)].lerp(points[int(f) + 1], f - int(f))


# height, main stem (length, radius, flowers, buds, leaf length, first direction), side stems (height on the stem, direction, length, flowers, buds), seed
PLANTS = {
    "A": dict(height=0.40, stem=0.29, radius=0.0042, top=(4, 1, 0.105, 250), sides=[(0.16, 205, 0.17, 2, 1), (0.4, 15, 0.12, 1, 0)], pairs=4, seed=41),
    "B": dict(height=0.30, stem=0.2, radius=0.0038, top=(4, 1, 0.095, 275), sides=[(0.2, 150, 0.115, 1, 1)], pairs=4, seed=52),
    "C": dict(height=0.20, stem=0.11, radius=0.0032, top=(3, 1, 0.082, 262), sides=[], pairs=4, seed=67),
    "D": dict(height=0.13, stem=0.07, radius=0.0026, top=(1, 3, 0.062, 270), sides=[], pairs=3, seed=73)}


def head(mesh, rng, stem, count, buds, leaf, first, state, lod, big):
    """A flower head at the end of ``stem``: flowers round it facing out and up, long leaves under and between them, young ones on top."""
    top = stem[-1]
    axis = (stem[-1] - stem[-2]).normalized()
    places = max(count + min(buds, 1), 3) if count > 1 else 3
    lengthy = count > 2
    for i in range(count):
        azimuth = first + 360 * i / places + rng.uniform(-9, 9)
        down = (0.004, 0.022, 0.012, 0.028)[i % 4] * (1 if lengthy else 0.6)
        a = heading(azimuth, rng.uniform(26, 54))
        size = rng.uniform(1.06, 1.17) * big
        foot = top - axis * down + a * 0.010
        lip = (UP - a * a.dot(UP)).normalized()
        roll = math.radians(rng.uniform(-14, 14))
        lip = lip * math.cos(roll) + a.cross(lip) * math.sin(roll)
        seed = int(rng.integers(1 << 30))
        if lod < 2:
            tube(mesh, [top - axis * (down + 0.006), foot + a * 0.002], [0.0014, 0.0022], 4 if lod == 0 else 3, 0.8, 1)
        flower(mesh, (foot, lip.cross(a), lip, a), size, state, seed, lod)
        # The leaf that carries the flower.
        blade_at(mesh, rng, top - axis * (down + 0.008), azimuth + rng.uniform(-14, 14), rng.uniform(2, 16), leaf * rng.uniform(0.85, 1.0), 0.0085, 0.3, i, lod)
    for i in range(buds):
        azimuth = first + 360 * (count + i) / places + rng.uniform(-12, 12) if count + i < places else first + 180 + 97 * i
        d = heading(azimuth, rng.uniform(42, 62))
        bud(mesh, top - axis * 0.004 + d * 0.006, d, rng.uniform(0.018, 0.026), lod)
        blade_at(mesh, rng, top - axis * 0.012, azimuth, rng.uniform(8, 20), leaf * 0.85, 0.0078, 0.27, i + 2, lod)
    # Long leaves between the flowers, reaching up past them.
    for i in range(places):
        blade_at(mesh, rng, top - axis * (0.002 + 0.01 * (i % 2)), first + 360 * (i + 0.5) / places + rng.uniform(-8, 8), rng.uniform(48, 68), leaf * rng.uniform(0.8, 1.05), 0.007, 0.2, i + 1, lod)
    young = 6
    for i in range(young):
        length = leaf * rng.uniform(0.3, 0.55)
        extra = rng.uniform(62, 84)
        if lod == 0 or (lod == 1 and i % 2 == 0):
            blade(mesh, top + UP * 0.001, heading(first + 40 + 137.5 * i, extra), heading(first + 40 + 137.5 * i, 0), length, 0.0042, -0.05, "small", 2 if lod == 0 else 1, 1)


def blade_at(mesh, rng, foot, azimuth, elevation, length, half, droop, pick, lod):
    twist = rng.uniform(-0.5, 0.5)
    tile = ("leaf1", "leaf3", "leaf2", "leaf4")[pick % 4]
    half *= {"leaf2": 1.25, "leaf3": 0.85}.get(tile, 1)
    rows, columns = ((4, 2), (3, 1), (0, 1))[lod]
    blade(mesh, foot, heading(azimuth, elevation), heading(azimuth, 0), length, half, droop, tile, rows, columns, twist)


def grow(name, state, lod, stem_length):
    plan, mesh = PLANTS[name], Mesh()
    rng = np.random.default_rng(plan["seed"])
    count, buds, leaf, first = plan["top"]
    steps, sides_ = ((6, 6), (3, 3), (1, 3))[lod]
    line = curve(V((0, 0, 0)), first + 60, 80, 87, stem_length, 6)
    line = [p + V((math.sin(i * 1.3 + plan["seed"]), math.cos(i * 1.7), 0)) * 0.0022 * min(i, 1) for i, p in enumerate(line)]

    def stalk(points, thick, thin, low):
        used = [along(points, i / steps) for i in range(steps + 1)]
        used[-1] = points[-1]
        tube(mesh, used, [thick + (thin - thick) * i / steps for i in range(steps + 1)], sides_, low, 1)

    stalk(line, plan["radius"], plan["radius"] * 0.62, 0)
    head(mesh, rng, line, count, buds, leaf, first, state, lod, 1.0)
    for k, (at, azimuth, length, flowers, more) in enumerate(plan["sides"]):
        start = along(line, at)
        twig = curve(start, azimuth, 18, 74, length, 5)
        stalk(twig, plan["radius"] * 0.62, plan["radius"] * 0.42, 0.3)
        head(mesh, rng, twig, flowers, more, leaf * 0.72, azimuth - 40, state, lod, 0.95)
        blade_at(mesh, rng, start, azimuth + 8, 4, leaf * 0.7, 0.0105, 0.3, 2, lod)
    # Broader leaves down the stem, in crossed pairs.
    for i in range(plan["pairs"]):
        t = 0.07 + 0.74 * i / plan["pairs"]
        for side in (0, 180):
            azimuth = first + 50 + 90 * i + side + rng.uniform(-15, 15)
            length, half, rise = leaf * rng.uniform(0.6, 0.85) * (1.1 - 0.3 * t), 0.0125 * (leaf / 0.08) ** 0.5, rng.uniform(12, 34)
            blade(mesh, along(line, t + (0.03 if side else 0)), heading(azimuth, rise), heading(azimuth, 0), length, half, 0.3, "broad", *((4, 2), (3, 1), (0, 1))[lod])
    return mesh


def build(name, lod_name, mesh, height):
    data = bpy.data.meshes.new(lod_name)
    p = np.array(mesh.points)
    data.from_pydata(p.tolist(), [], mesh.faces)
    layer = data.uv_layers.new(name="UVMap")
    for loop in data.loops:
        layer.data[loop.index].uv = mesh.uvs[loop.vertex_index]
    data.polygons.foreach_set("use_smooth", [True] * len(data.polygons))
    data.normals_split_custom_set_from_vertices([n.tolist() for n in mesh.normals])
    colour = data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    sway = 0.6 * np.clip(p[:, 2] / height, 0, 1) ** 1.4
    colour.data.foreach_set("color", np.stack([sway, np.array(mesh.petal, float), sway * 0, sway * 0 + 1], 1).astype(np.float32).ravel())
    made = bpy.data.objects.new(lod_name, data)
    bpy.context.scene.collection.objects.link(made)
    return made


def export(name, lods):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    bpy.ops.object.select_all(action="DESELECT")
    for o in lods:
        o.parent = root
        o.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=f"{out}/{name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             add_leaf_bones=False, path_mode="STRIP", embed_textures=False, colors_type="LINEAR")
    for o in (*lods, root):
        bpy.data.objects.remove(o)


# ---------------------------------------------------------------- rendering

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device, scene.cycles.transparent_max_bounces, scene.cycles.max_bounces = "CPU", 24, 5
    scene.cycles.diffuse_bounces = 1
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("sky")
    scene.world.use_nodes = True
    return scene


def surface(lit):
    """The shared picture as a cut-out; lit: petals (vertex colour green) let light through."""
    made = bpy.data.materials.new("ghost")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    nodes.clear()
    texture, cut = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeMath")
    texture.image = bpy.data.images.load(f"{out}/T_GhostFlower_Albedo.png", check_existing=False)
    cut.operation, cut.inputs[1].default_value = "GREATER_THAN", 0.5
    links.new(texture.outputs["Alpha"], cut.inputs[0])
    if lit:
        tint, split, share = nodes.new("ShaderNodeVertexColor"), nodes.new("ShaderNodeSeparateColor"), nodes.new("ShaderNodeMapRange")
        tint.layer_name = "Col"
        share.inputs["To Min"].default_value, share.inputs["To Max"].default_value = 0.25, 0.75
        links.new(tint.outputs[0], split.inputs[0])
        links.new(split.outputs[1], share.inputs[0])
        front, back, colour, dim = nodes.new("ShaderNodeBsdfDiffuse"), nodes.new("ShaderNodeBsdfTranslucent"), nodes.new("ShaderNodeAddShader"), nodes.new("ShaderNodeVectorMath")
        dim.operation = "SCALE"
        links.new(texture.outputs["Color"], front.inputs[0])
        links.new(texture.outputs["Color"], dim.inputs[0])
        links.new(share.outputs[0], dim.inputs["Scale"])
        links.new(dim.outputs[0], back.inputs[0])
        links.new(front.outputs[0], colour.inputs[0])
        links.new(back.outputs[0], colour.inputs[1])
    else:
        colour = nodes.new("ShaderNodeEmission")
        links.new(texture.outputs["Color"], colour.inputs[0])
    clear_, mix, end = nodes.new("ShaderNodeBsdfTransparent"), nodes.new("ShaderNodeMixShader"), nodes.new("ShaderNodeOutputMaterial")
    if lit:
        # Petals throw no shadow on each other: the plant shader in Unity has none either.
        ray, thin = nodes.new("ShaderNodeLightPath"), nodes.new("ShaderNodeMath")
        thin.operation = "MULTIPLY"
        links.new(ray.outputs["Is Shadow Ray"], thin.inputs[0])
        links.new(split.outputs[1], thin.inputs[1])
        keep = nodes.new("ShaderNodeMath")
        keep.operation, keep.use_clamp = "SUBTRACT", True
        links.new(cut.outputs[0], keep.inputs[0])
        links.new(thin.outputs[0], keep.inputs[1])
        links.new(keep.outputs[0], mix.inputs[0])
    else:
        links.new(cut.outputs[0], mix.inputs[0])
    links.new(clear_.outputs[0], mix.inputs[1])
    links.new(colour.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], end.inputs[0])
    return made


def shoot(scene, path, at, look, lens, size, samples=48):
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    camera.location, camera.rotation_euler = at, (V(look) - V(at)).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens, camera.data.clip_start = lens, 0.01
    scene.camera, scene.cycles.samples = camera, samples
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(camera)


def light(scene, azimuth, elevation, strength, colour, sky, sky_strength):
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy, sun.data.color, sun.data.angle = strength, colour, 0.01
    sun.rotation_euler = (-heading(azimuth, elevation)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(sun)
    background = scene.world.node_tree.nodes["Background"]
    background.inputs[0].default_value, background.inputs[1].default_value = (*sky, 1), sky_strength


# The far picture of a whole flower, seen along its axis.
clear()
write(atlas, f"{out}/T_GhostFlower_Albedo.png")
scene, one = bpy.context.scene, Mesh()
flower(one, (V((0, 0, 0)), V((1, 0, 0)), V((0, 1, 0)), UP), 1, "Open", 4, 0)
card = build("x", "one", one, 1)
card.data.materials.append(surface(False))
camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
scene.collection.objects.link(camera)
camera.location, camera.data.type, camera.data.ortho_scale, camera.data.clip_start = (0, 0, 0.2), "ORTHO", 0.05, 0.01
scene.camera, scene.cycles.samples, scene.render.film_transparent = camera, 32, True
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.image_settings.color_mode = "RGBA"
scratch = f"{out}/whole.png"
scene.render.filepath = scratch
bpy.ops.render.render(write_still=True)
picture = pixels(scratch)
os.remove(scratch)
place("whole", picture)
write(atlas, f"{out}/T_GhostFlower_Albedo.png")

# The eight models.
clear()
for name, plan in PLANTS.items():
    length = plan["stem"]
    for _ in range(3):
        length += plan["height"] - np.array(grow(name, "Open", 0, length).points)[:, 2].max()
    for state in ("Open", "Half"):
        full = f"GhostFlower_{name}_{state}"
        export(full, [build(name, f"{full}_LOD{lod}", grow(name, state, lod, length), plan["height"]) for lod in range(3)])


def load(name, lod=0, at=(0, 0, 0), turn=0.0):
    """One detail level out of a delivered FBX."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f"{out}/{name}.fbx")
    new = set(bpy.data.objects) - before
    keep = next(o for o in new if o.type == "MESH" and o.name.split(".")[0].endswith(f"_LOD{lod}"))
    world = keep.matrix_world.copy()
    keep.parent, keep.matrix_world = None, world
    for o in new - {keep}:
        bpy.data.objects.remove(o)
    keep.rotation_euler.z += turn
    keep.location = at
    return keep


scene = clear()
stats = {}
for name in PLANTS:
    for state in ("Open", "Half"):
        full, rows = f"GhostFlower_{name}_{state}", []
        for lod in range(3):
            o = load(full, lod)
            o.data.calc_loop_triangles()
            p = np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices])
            rows.append({"triangles": len(o.data.loop_triangles), "vertices": len(p), "low": p.min(0).round(4).tolist(), "high": p.max(0).round(4).tolist()})
        stats[full] = rows
        print("GHOST", full, [r["triangles"] for r in rows], rows[0]["low"], rows[0]["high"], flush=True)
json.dump(stats, open(f"{out}/stats.json", "w"), indent=1)


def ground(size, tiles):
    bpy.ops.mesh.primitive_plane_add(size=size)
    made = bpy.data.materials.new("sand")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    skin = nodes["Principled BSDF"]
    skin.inputs["Roughness"].default_value, skin.inputs["Base Color"].default_value = 1, (0.42, 0.33, 0.24, 1)
    if ground_picture:
        texture, where, scale = nodes.new("ShaderNodeTexImage"), nodes.new("ShaderNodeTexCoord"), nodes.new("ShaderNodeMapping")
        texture.image = bpy.data.images.load(ground_picture)
        scale.inputs["Scale"].default_value = (tiles, tiles, 1)
        links.new(where.outputs["UV"], scale.inputs[0])
        links.new(scale.outputs[0], texture.inputs[0])
        links.new(texture.outputs[0], skin.inputs["Base Color"])
    bpy.context.object.data.materials.append(made)


SKY, SUN = (0.55, 0.68, 0.9), (1, 0.95, 0.87)


def put(plants, material):
    for name, x, y, turn in plants:
        o = load(name, 0, (x, y, 0), math.radians(turn))
        o.data.materials.clear()
        o.data.materials.append(material)


# One flower next to a photo: open, and half closed from the side.
for state, picture_of, path, lift, camera_at, look in (
        ("Open", "ghost-flower_358447725.jpg", "preview_close", 28, (0, -0.25, 0.085), (0, -0.015, 0.0105)),
        ("Half", "ghost-flower_623109605.jpg", "preview_half", 72, (0, -0.25, 0.07), (0, -0.004, 0.015))):
    scene, one = clear(), Mesh()
    light(scene, -60, 58, 2.0, SUN, (0.5, 0.5, 0.48), 0.6)
    a = heading(-90, lift)
    flower(one, (V((0, 0, 0)), V((1, 0, 0)), (UP - a * a.dot(UP)).normalized(), a), 1, state, 4, 0)
    o = build("x", "one", one, 1)
    o.data.materials.append(surface(True))
    bpy.ops.mesh.primitive_plane_add(size=2, location=(0, 0.3, 0), rotation=(1.2, 0, 0))
    behind = bpy.data.materials.new("behind")
    behind.use_nodes = True
    behind.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.1, 0.075, 0.055, 1)
    bpy.context.object.data.materials.append(behind)
    shoot(scene, f"{out}/a.png", camera_at, look, 175, (640, 800), 64)
    left = pixels(f"{out}/a.png")
    os.remove(f"{out}/a.png")
    photo = pixels(f"{photos}/{picture_of}")
    h, w = photo.shape[:2]
    high = int(w * 1.25)
    low = int((h - high) * 0.6) if state == "Open" else h - high
    rows, columns = (low + np.arange(800) * high / 800).astype(int), (np.arange(640) * w / 640).astype(int)
    write(np.concatenate([left, photo[rows][:, columns]], 1), f"{out}/{path}.png")

# All variants, open above half closed.
halves = []
for state in ("Open", "Half"):
    scene = clear()
    light(scene, -50, 47, 2.4, SUN, SKY, 0.45)
    ground(6, 5)
    put([(f"GhostFlower_{n}_{state}", x, 0, 0) for n, x in zip("ABCD", (-0.32, -0.05, 0.17, 0.33))], surface(True))
    shoot(scene, f"{out}/a.png", (0, -1.15, 0.72), (0, 0, 0.165), 50, (1280, 720), 48)
    halves.append(pixels(f"{out}/a.png"))
    os.remove(f"{out}/a.png")
write(np.concatenate(halves[::-1], 0), f"{out}/preview_plants.png")

CLUMPS = [(-0.46, 0.05, "ACBD"), (0.04, 0.3, "BAC"), (0.42, -0.08, "CBAD")]
AROUND = [(0, 0), (0.17, 0.06), (-0.13, 0.13), (0.06, -0.15)]
for path, state, sun, camera_at in (("preview_visitor", "Open", (-65, 47, 2.4, SUN, SKY, 0.45), (0, -1.6, 1.6)),
                                    ("preview_backlit", "Open", (78, 13, 5, (1, 0.74, 0.5), (0.5, 0.52, 0.66), 0.42), (0.02, -0.72, 0.4))):
    scene = clear()
    light(scene, *sun)
    ground(8, 6)
    plants = [(f"GhostFlower_{n}_{state}", x + dx, y + dy, 83 * i + 61 * k) for i, (x, y, kinds) in enumerate(CLUMPS) for k, (n, (dx, dy)) in enumerate(zip(kinds, AROUND))]
    put(plants, surface(True))
    shoot(scene, f"{out}/{path}.png", camera_at, (0, 0.08, 0.17 if path == "preview_visitor" else 0.22), 56 if path == "preview_visitor" else 50, (1280, 860), 48)

# The detail levels: side by side up close, and below at a size as from 1.5, 3 and 6 m.
strips = []
for near in (True, False):
    for lod, away in enumerate((1.5, 3, 6)):
        scene = clear()
        light(scene, -65, 47, 2.4, SUN, SKY, 0.45)
        ground(30, 20)
        for name, x in (("A", -0.1), ("B", 0.16)):
            o = load(f"GhostFlower_{name}_Open", lod, (x, 0, 0))
            o.data.materials.clear()
            o.data.materials.append(surface(True))
        distance = 1.5 if near else away
        shoot(scene, f"{out}/a.png", (0, -distance, 0.9), (0, 0, 0.2), 70, (420, 420), 32)
        strips.append(pixels(f"{out}/a.png"))
        os.remove(f"{out}/a.png")
write(np.concatenate([np.concatenate(strips[3:], 1), np.concatenate(strips[:3], 1)], 0), f"{out}/preview_lods.png")
print("GHOST done", flush=True)
