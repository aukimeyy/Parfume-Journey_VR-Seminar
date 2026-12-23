"""New crowns for the nine Joshua trees: spiky, longer than wide, along their branch, over a short skirt of dead leaves.

  blender -b --python-exit-code 1 --python build_joshua_crowns.py -- build   <folder with JoshuaTree_*.fbx> <T_Flora_Albedo.png> <out folder>
  blender -b --python-exit-code 1 --python build_joshua_crowns.py -- preview <old folder> <old T_Flora_Albedo.png> <out folder>

build: trunks and branches stay as they are; every old crown and its collar of dead leaves is taken off and rebuilt from
- two or three crossed cards with a picture of a whole rosette (sheet tile column 7, row 6: two pictures side by side),
- single triangles, each a fan of six or seven leaves, sticking out all round (four pictures in the empty sky above the far
  pictures of trees C and D). They break the outline from every side;
- dead leaves in the brown tile (2, 2), folded down round the branch.
The bark tile is painted anew: its cracks were the outlines of round spots and looked like loops drawn on the trunk.
The far pictures of all nine trees are rendered from the new models. Nothing else in the sheet changes.
preview: the nine trees old above new, and all nine at their size from 40 m away.
"""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector as V

mode, source, sheet, out = sys.argv[sys.argv.index("--") + 1:][:4]
ATLAS, UP, TREES = 2048, V((0, 0, 1)), "ABCDEFGHI"
SIDES = [(1792, 1536), (1920, 1536)]  # 128 x 256 pixels each
FANS = [(1536 + 128 * i, 344) for i in range(4)]  # 128 x 156 each
FAN_W, FAN_H, EDGE = 128, 156, 7
DEAD = (520, 520, 760, 760)
SLOTS = {"A": (1024, 0, 256, 512), "B": (1280, 0, 256, 512), "C": (1536, 0, 256, 344), "D": (1792, 0, 256, 344), "E": (1024, 512, 256, 512),
         "F": (0, 512, 128, 256), "G": (128, 512, 128, 256), "H": (0, 1024, 128, 256), "I": (128, 1024, 128, 256)}
GROWTH = 1.085  # triangles against today's


# ---------------------------------------------------------------- pictures

def pixels(path):
    image = bpy.data.images.load(path)
    image.colorspace_settings.name = "Non-Color"
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    bpy.data.images.remove(image)
    return a.reshape(h, w, 4)


def write(a, path, kind="PNG"):
    image = bpy.data.images.new("out", a.shape[1], a.shape[0], alpha=kind == "PNG")
    image.colorspace_settings.name = "Non-Color"
    if kind == "PNG":
        image.alpha_mode = "CHANNEL_PACKED"
    image.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel())
    image.filepath_raw, image.file_format = path, kind
    image.save(quality=90) if kind == "JPEG" else image.save()
    bpy.data.images.remove(image)


def bleed(a, steps=40):
    """Carries the plant's own colours into the cut-away pixels, so its edges have no halo in the mipmaps."""
    have = (a[..., 3] > 0.3).astype(np.float32)
    rgb = a[..., :3] * have[..., None]
    mean = rgb.sum((0, 1)) / max(have.sum(), 1)
    for _ in range(steps):
        big, some = np.pad(rgb, ((1, 1), (1, 1), (0, 0))), np.pad(have, 1)
        h, w = have.shape
        total = sum(big[y:y + h, x:x + w] for y in range(3) for x in range(3))
        n = sum(some[y:y + h, x:x + w] for y in range(3) for x in range(3))
        fill = (have == 0) & (n > 0)
        rgb[fill], have[fill] = total[fill] / n[fill][:, None], 1
    rgb[have == 0] = mean
    return np.dstack([rgb, a[..., 3]])


GREENS = np.array([(134, 143, 98), (123, 133, 90), (142, 148, 106), (115, 127, 90)], np.float32) / 255
STRAW = np.array((178, 160, 112), np.float32) / 255
SS = 4


class Picture:
    def __init__(self, w, h, across, up):
        """w x h pixels showing ``across`` x ``up`` units, the origin at the bottom's middle, inside a clear edge."""
        self.w, self.h = w, h
        self.kx, self.ky = (w - 2 * EDGE) / across * SS, (h - 2 * EDGE) / up * SS
        self.a = np.zeros((h * SS, w * SS, 4), np.float32)

    def leaf(self, foot, tip, width, colour, low, high, side):
        """One stiff blade: even width, then a long point; ``low``..``high`` light from foot to tip, one half of it darker."""
        x0, y0, x1, y1 = foot[0], foot[1], tip[0], tip[1]
        ox, oy = self.w * SS / 2, EDGE * SS
        xs, ys = sorted((ox + x0 * self.kx, ox + x1 * self.kx)), sorted((oy + y0 * self.ky, oy + y1 * self.ky))
        r = width * max(self.kx, self.ky)
        lx, hx = int(max(EDGE * SS, xs[0] - r)), int(min((self.w - EDGE) * SS, xs[1] + r + 1))
        ly, hy = int(max(EDGE * SS, ys[0] - r)), int(min((self.h - EDGE) * SS, ys[1] + r + 1))
        if lx >= hx or ly >= hy:
            return
        gx, gy = np.meshgrid((np.arange(lx, hx) + 0.5 - ox) / self.kx, (np.arange(ly, hy) + 0.5 - oy) / self.ky)
        dx, dy = x1 - x0, y1 - y0
        length = max(math.hypot(dx, dy), 1e-4)
        t = ((gx - x0) * dx + (gy - y0) * dy) / length ** 2
        off = ((gy - y0) * dx - (gx - x0) * dy) / length
        half = width / 2 * np.clip((1 - t) / 0.55, 0, 1) ** 0.85
        cover = np.clip((half - np.abs(off)) * self.kx + 0.5, 0, 1) * (t >= 0) * (t <= 1)
        light = (low + (high - low) * np.clip(t * 1.25, 0, 1) ** 0.8) * np.where(off * side > 0, 1.07, 0.84)
        part, cover = self.a[ly:hy, lx:hx], cover[..., None]
        part[..., :3] = part[..., :3] * (1 - cover) + np.clip(colour * light[..., None], 0, 1) * cover
        part[..., 3:] = np.maximum(part[..., 3:], cover)

    def done(self):
        a = self.a.reshape(self.h, SS, self.w, SS, 4)
        alpha = a[..., 3].mean((1, 3))
        rgb = (a[..., :3] * a[..., 3:]).sum((1, 3)) / np.maximum(a[..., 3:].sum((1, 3)), 1e-4)
        # Points thinner than a pixel stay visible.
        return bleed(np.dstack([rgb, np.clip((alpha - 0.5) * 1.5 + 0.62, 0, 1) * (alpha > 0.03)]))


def rosette(seed, leaves=125, across=1.0, up=1.5):
    """A whole crown from the side, its branch coming in at the bottom's middle. Lower leaves fold back, upper ones stand up."""
    rng, picture, strokes = np.random.default_rng(seed), Picture(128, 256, across, up), []
    lobes = rng.uniform(0, 2 * math.pi, 3)
    for i in range(leaves):
        t = (i + 0.5) / leaves
        turn = i * 2.39996 + rng.normal(0, 0.25)
        lean = math.radians(np.interp(t, (0, 0.25, 0.6, 1), (122, 92, 58, 4)) + rng.normal(0, 9))
        way = np.array([math.cos(turn) * math.sin(lean), math.sin(turn) * math.sin(lean), math.cos(lean)])
        # Bunches of longer and shorter leaves: an uneven outline with gaps.
        long = 0.46 * (1 + 0.13 * math.sin(2 * turn + lobes[0] + 5 * t) + 0.12 * math.sin(3 * turn + lobes[1] - 9 * t)) * rng.uniform(0.74, 1.08)
        foot = np.array([0, 0, 0.27 + 0.74 * t]) + way * 0.03
        tip = foot + way * long
        straw = rng.random() < (0.14 if t < 0.3 else 0.04)
        near = 0.5 - 0.5 * way[1]  # 1 towards the viewer
        high = (0.68 + 0.4 * near) * (0.74 + 0.3 * min(1, t * 1.9)) * (1 + rng.normal(0, 0.09))
        strokes.append((way[1], foot[[0, 2]], tip[[0, 2]], STRAW if straw else GREENS[rng.integers(4)], 0.42 + 0.1 * near, high))
    # The dark heart, so no sky shows between the leaves' feet.
    picture.leaf((0, 0.16), (0, 1.32), 0.11, GREENS[3], 0.4, 0.5, 1)
    for _, foot, tip, colour, low, high in sorted(strokes, key=lambda s: -s[0]):
        picture.leaf(foot, tip, 0.044, colour, low, high, 1 if tip[0] < foot[0] else -1)
    return picture.done()


def fan(seed, count, straw):
    """A bunch of leaves for one triangle: its corner at the bottom's middle, its far side along the top."""
    rng, picture = np.random.default_rng(seed), Picture(FAN_W, FAN_H, 0.8, 1.0)
    order = rng.permutation(count)
    for i in order:
        a = (2 * (i + 0.5) / count - 1) * 0.335 + rng.normal(0, 0.025)
        long = rng.uniform(0.68, 0.98) / math.cos(a) * (1 - 0.1 * abs(a) / 0.335)
        colour = STRAW if i in straw else GREENS[rng.integers(4)]
        picture.leaf((0, 0), (math.sin(a) * long, math.cos(a) * long), 0.078, colour, 0.46, 1.04 * (1 + rng.normal(0, 0.09)), 1 if a < 0 else -1)
    return picture.done()


def bark(old):
    """Upright broken plates, tiling both ways (120 x 504 pixels), in the old bark's colours."""
    rng, w, h = np.random.default_rng(7), 120, 504
    gx, gy = np.meshgrid(np.arange(w) + 0.5, np.arange(h) + 0.5)

    def noise(nx, ny):
        grid = rng.random((ny, nx))
        fx, fy = gx / w * nx, gy / h * ny
        x, y = fx.astype(int), fy.astype(int)
        sx, sy = (3 - 2 * (fx - x)) * (fx - x) ** 2, (3 - 2 * (fy - y)) * (fy - y) ** 2
        g = lambda i, j: grid[(y + j) % ny, (x + i) % nx]
        return (g(0, 0) * (1 - sx) + g(1, 0) * sx) * (1 - sy) + (g(0, 1) * (1 - sx) + g(1, 1) * sx) * sy
    columns, rows = 9, 10
    first = np.full((h, w), 9e9)
    second, tone = first.copy(), np.zeros((h, w))
    wx, wy = gx + 9 * (noise(12, 40) - 0.5) + 5 * (noise(30, 90) - 0.5), gy + 40 * (noise(20, 24) - 0.5)
    for j in range(rows):
        for i in range(columns):
            cx = (i + 0.5 * (j % 2) + rng.uniform(0.2, 0.8)) * w / columns
            cy = (j + rng.uniform(0.1, 0.9)) * h / rows
            dx, dy = np.abs(wx - cx) % w, np.abs(wy - cy) % h
            d = np.hypot(np.minimum(dx, w - dx), np.minimum(dy, h - dy) / 5)
            closer = d < first
            second = np.where(closer, first, np.minimum(second, d))
            tone = np.where(closer, rng.uniform(-0.1, 0.1), tone)
            first = np.where(closer, d, first)
    # Cracks of changing width that break off: whole outlines would read as scales.
    gap = np.clip(1 - (second - first) / (0.8 + 3.4 * noise(6, 9)), 0, 1) * np.clip(2.6 * noise(14, 26) - 0.7, 0, 1)
    light = 1.06 + 0.7 * tone + 0.38 * (noise(60, 22) - 0.5) + 0.24 * (noise(30, 60) - 0.5) + 0.16 * (noise(4, 7) - 0.5) - 0.4 * gap
    base = np.median(old.reshape(-1, 4)[:, :3], 0) * [1.02, 1.0, 0.98]
    tile = np.dstack([np.clip(base * light[..., None], 0, 1), np.ones((h, w))])
    rows_, columns_ = (np.arange(512) - 4) % h, (np.arange(128) - 4) % w
    return tile[rows_][:, columns_]


# ---------------------------------------------------------------- models

class Shape:
    """Faces of (place, uv, normal, colour) corners; equal corners are shared."""

    def __init__(self):
        self.lookup, self.faces = {}, []

    def face(self, corners):
        ids = []
        for place, uv, normal, colour in corners:
            key = tuple(round(float(k), 5) for k in (*place, *uv, *normal, *colour))
            ids.append(self.lookup.setdefault(key, len(self.lookup)))
        if len(set(ids)) == len(ids):
            self.faces.append(ids)

    def triangles(self):
        return sum(len(f) - 2 for f in self.faces)

    def build(self, name):
        points = list(self.lookup)
        made = bpy.data.meshes.new(name)
        made.from_pydata([p[:3] for p in points], [], self.faces)
        layer, tint = made.uv_layers.new(name="UVMap"), made.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for loop in made.loops:
            layer.data[loop.index].uv = points[loop.vertex_index][3:5]
        for i, p in enumerate(points):
            tint.data[i].color = p[8:12]
        made.normals_split_custom_set_from_vertices([p[5:8] for p in points])
        o = bpy.data.objects.new(name, made)
        bpy.context.scene.collection.objects.link(o)
        return o


def load(path):
    """The meshes of one tree by detail level, as lists of (tile, corners) in upright metres."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, colors_type="LINEAR")
    new, levels = set(bpy.data.objects) - before, {}
    for o in new:
        if o.type != "MESH":
            continue
        mesh, world = o.data, o.matrix_world.copy()
        turn, uv, tint, corner = world.to_3x3().normalized(), mesh.uv_layers[0].data, mesh.color_attributes[0], mesh.corner_normals
        faces = []
        for p in mesh.polygons:
            corners = []
            for l in p.loop_indices:
                v = mesh.loops[l].vertex_index
                corners.append((world @ mesh.vertices[v].co, tuple(uv[l].uv), turn @ corner[l].vector, tuple(tint.data[v if tint.domain == "POINT" else l].color)))
            middle = np.mean([c[1] for c in corners], 0) * 8
            faces.append(((int(middle[0]), int(middle[1])), corners))
        levels[int(o.name[-1])] = faces
    for o in new:
        bpy.data.objects.remove(o)
    return levels


def centre(corners):
    return sum((c[0] for c in corners), V()) / len(corners)


def islands(faces):
    """Tubes that hang together: lists of places."""
    parent = {}

    def root(k):
        while parent[k] != k:
            parent[k] = parent[parent[k]]
            k = parent[k]
        return k
    for corners in faces:
        keys = [tuple(round(x, 3) for x in c[0]) for c in corners]
        for k in keys:
            parent.setdefault(k, k)
            parent[root(k)] = root(keys[0])
    groups = {}
    for k in parent:
        groups.setdefault(root(k), []).append(k)
    return [np.array(g) for g in groups.values()]


def find_crowns(faces):
    """Per old crown: (branch end, direction, width, height, top) from its cards and the tube under it."""
    cards = []
    for tile, corners in faces:
        if tile == (7, 6):
            c = centre(corners)
            group = next((g for g in cards if (g[0][0] - c).length < 0.02), None)
            item = (c, (corners[1][0] - corners[0][0]).length, corners[2][0] - corners[1][0])
            group.append(item) if group else cards.append([item])
    tubes = islands([corners for tile, corners in faces if tile in ((2, 0), (3, 0), (2, 1), (3, 1))])
    tubes = [t for t in tubes if len(t) >= 10]
    # Every crown gets a branch of its own, the closest pairs first.
    pairs = sorted((np.linalg.norm(t - g[0][0], axis=1).min(), i, j) for i, g in enumerate(cards) for j, t in enumerate(tubes))
    mine = {}
    for _, i, j in pairs:
        if i not in mine and j not in mine.values():
            mine[i] = j
    found = []
    for i, g in enumerate(cards):
        middle, wide, tall = g[0][0], np.mean([x[1] for x in g]), np.mean([x[2].length for x in g])
        tube = tubes[mine[i]]
        far = np.linalg.norm(tube - middle, axis=1)
        local = tube[far < far.min() + 0.62]
        c = local.mean(0)
        way = np.linalg.eigh((local - c).T @ (local - c))[1][:, 2]
        way = way * (1 if way @ (np.array(middle) - c) > 0 else -1)
        along = (local - c) @ way
        ring = local[along > along.max() - 0.1]
        found.append({"tip": V(ring.mean(0)), "way": V(way).normalized(), "wide": wide, "tall": tall, "middle": middle.copy()})
    return found


def soft(way):
    """A normal that leans outwards by at most 38 degrees: above that the game's shader turns it over on back faces."""
    flat = V((way.x, way.y, 0)) * 0.6
    return V((flat.x, flat.y, math.sqrt(1 - flat.length_squared)))


def around(axis, turn):
    side = axis.orthogonal().normalized()
    return (side * math.cos(turn) + axis.cross(side) * math.sin(turn)).normalized()


def crown(shape, c, cards, fans, dead, rng):
    axis, wide, long, tip = c["axis"], c["w"], c["l"], c["tip"]
    foot = tip - axis * 0.12
    first = rng.uniform(0, math.pi)
    for k in range(cards):
        half = around(axis, first + math.pi * k / cards)
        lean = (axis + half * rng.uniform(-0.09, 0.09)).normalized()
        w, h = wide * rng.uniform(0.98, 1.14), long * rng.uniform(0.94, 1.0)
        x, y = SIDES[(c["n"] + k) % 2]
        flip = 1 if rng.random() < 0.5 else -1
        corners = []
        for s, t in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
            uv = (x + 64 + (64 - EDGE) * s * flip) / ATLAS, (y + EDGE + (256 - 2 * EDGE) * t) / ATLAS
            corners.append((foot + half * s * w / 2 + lean * h * t, uv, soft(half * s), (0, 0, 1, 1)))
        shape.face(corners)
    leaf = wide * 0.5
    stem = max(long - 0.12 - leaf * 0.9, 0.1)
    for i in range(fans):
        t = (i + 0.5) / fans
        turn = i * 2.39996 + c["n"] * 1.7 + rng.uniform(-0.3, 0.3)
        lean = math.radians(np.interp(t, (0, 0.3, 0.7, 1), (118, 88, 55, 14)) + rng.uniform(-9, 9))
        n = around(axis, turn)
        way = (axis * math.cos(lean) + n * math.sin(lean)).normalized()
        start = foot + axis * (0.14 + stem * 0.92 * t)
        reach = leaf * rng.uniform(0.92, 1.3) * (1.1 if i % 5 == 0 else 1)
        if (start + way * reach).z > c["top"]:
            reach = max(0.5 * leaf, (c["top"] - start.z) / max(way.z, 0.2))
        across = way.cross(n if abs(way.dot(n)) < 0.95 else axis).normalized()
        across = (across * math.cos(b := rng.uniform(-1.0, 1.0)) + way.cross(across) * math.sin(b)).normalized() * reach * rng.uniform(0.36, 0.46)
        x, y = FANS[(i + c["n"]) % 4]
        normal = soft(way)
        u, low, high = x + FAN_W / 2, (y + EDGE) / ATLAS, (y + FAN_H - EDGE) / ATLAS
        spread = FAN_W / 2 - EDGE
        shape.face([(start, (u / ATLAS, low), normal, (0, 0, 0, 1)),
                    (start + way * reach - across, ((u - spread) / ATLAS, high), normal, (0, 0, 0, 1)),
                    (start + way * reach + across, ((u + spread) / ATLAS, high), normal, (0, 0, 0, 1))])
    for i in range(dead):
        n = around(axis, i * 2.39996 + rng.uniform(-0.3, 0.3))
        way = (n * rng.uniform(0.3, 0.75) - axis * 0.75 - UP * 0.4).normalized()
        base = foot + axis * rng.uniform(-0.05, 0.16) + n * 0.05
        length = min(wide * rng.uniform(0.36, 0.62), base.z / 0.9)
        across = way.cross(n).normalized() * rng.uniform(0.028, 0.04) * (1.25 if dead < 5 else 1)
        u, normal = rng.uniform(0.05, 0.8), soft(n)
        uv = [((DEAD[0] + (DEAD[2] - DEAD[0]) * a) / ATLAS, (DEAD[1] + (DEAD[3] - DEAD[1]) * b) / ATLAS) for a, b in ((u, 0.8), (u + 0.15, 0.8), (u + 0.07, 0.05))]
        shape.face([(p, q, normal, (0, 0, 0, 1)) for p, q in zip((base - across, base + across, base + way * length), uv)])


def model(letter, levels):
    old = {lod: sum(len(c) - 2 for _, c in faces) for lod, faces in levels.items()}
    top = max(c[0].z for _, corners in levels[0] for c in corners)
    crowns, rng = find_crowns(levels[0]), np.random.default_rng(ord(letter))
    for n, c in enumerate(crowns):
        c["n"], c["top"] = n, top
        c["axis"] = (c["way"] + UP * 0.18).normalized()
        c["w"] = c["wide"] * rng.uniform(0.82, 1.08)
        c["l"] = max(c["w"] * rng.uniform(1.12, 1.6), 0.8 * c["tall"] + 0.1)
        rise = c["tip"].z + c["axis"].z * (c["l"] - 0.12)
        if rise > top:
            c["l"] = max(0.6 * c["w"], (top - c["tip"].z) / c["axis"].z + 0.12)
        c["rise"] = c["tip"].z + c["axis"].z * (c["l"] - 0.12)
    # The highest crown still ends where it did.
    high = max(crowns, key=lambda c: c["rise"])
    high["l"] += (top - high["rise"]) / high["axis"].z
    built = []
    for lod in (0, 1):
        shape = Shape()
        for tile, corners in levels[lod]:
            if tile == (7, 6):
                continue
            if tile == (2, 2) and letter != "H":
                c = centre(corners)
                if any((c - k["tip"]).length < 1.1 for k in crowns):  # all but the stump of the snapped arm
                    continue
            shape.face(corners)
        spare = int(old[lod] * GROWTH) - shape.triangles()
        weight = np.array([c["w"] * c["l"] for c in crowns]) ** 0.6
        share = spare * weight / weight.sum()
        for c, s in zip(crowns, share):
            cards = 3 if lod == 0 and s > 26 else 2
            rest = int(s) - 2 * cards
            dead = max(2, round(rest * (0.38 if lod == 0 else 0.3)))
            if letter == "H":  # its long skirt is still there
                dead = min(dead, 3)
            crown(shape, c, cards, max(1, rest - dead), dead, np.random.default_rng(ord(letter) * 100 + c["n"]))
        built.append(shape)
        print("CROWN", letter, lod, "old", old[lod], "new", shape.triangles(), flush=True)
    return built, old, crowns


def far_card(letter, faces, reach):
    """Today's two crossed cards, wide enough for the new tree. Returns the shape and what its picture has to show."""
    shape, low = Shape(), min(c[0].z for _, f in faces for c in f)
    half, high = max(c[0].x for _, f in faces for c in f), max(c[0].z for _, f in faces for c in f)
    grow = max(1, reach / half) if letter < "F" else reach / half
    for _, corners in faces:
        shape.face([(V((p.x * grow, p.y * grow, p.z)), uv, n, colour) for p, uv, n, colour in corners])
    uv = np.array([c[1] for _, f in faces for c in f]) * ATLAS
    return shape, {"x": half * grow, "low": low, "high": high, "uv": (*uv.min(0), *uv.max(0))}


def material(name, path, app):
    """Cut-out from the picture. ``app``: sun and sky roughly as the game's shader at midday; else nearly plain colour."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    nodes.clear()

    def node(kind, op=None, **values):
        n = nodes.new(kind)
        if op:
            n.operation = op
        for k, v in values.items():
            n.inputs[int(k[1:])].default_value = v
        return n

    def link(a, b):
        links.new(a, b)
    texture, space, tint, parts = node("ShaderNodeTexImage"), node("ShaderNodeNewGeometry"), node("ShaderNodeVertexColor"), node("ShaderNodeSeparateColor")
    texture.image = bpy.data.images.load(path)
    tint.layer_name = "Col"
    link(tint.outputs[0], parts.inputs[0])
    # Crossed cards vanish while seen edge-on.
    dot, size, edge = node("ShaderNodeVectorMath", "DOT_PRODUCT"), node("ShaderNodeMath", "ABSOLUTE"), node("ShaderNodeMath", "LESS_THAN", _1=0.22)
    link(space.outputs["True Normal"], dot.inputs[0])
    link(space.outputs["Incoming"], dot.inputs[1])
    link(dot.outputs["Value"], size.inputs[0])
    link(size.outputs[0], edge.inputs[0])
    hide, keep, cut, alpha = node("ShaderNodeMath", "MULTIPLY"), node("ShaderNodeMath", "SUBTRACT", _0=1.0), node("ShaderNodeMath", "GREATER_THAN", _1=0.5), node("ShaderNodeMath", "MULTIPLY")
    link(edge.outputs[0], hide.inputs[0])
    link(parts.outputs[2], hide.inputs[1])
    link(hide.outputs[0], keep.inputs[1])
    link(texture.outputs[1], cut.inputs[0])
    link(cut.outputs[0], alpha.inputs[0])
    link(keep.outputs[0], alpha.inputs[1])
    # The normal as stored; on back faces the game turns it over unless it points up.
    side, stored, axes, upright, chosen = (node("ShaderNodeMath", "MULTIPLY_ADD", _1=-2.0, _2=1.0), node("ShaderNodeVectorMath", "SCALE"), node("ShaderNodeSeparateXYZ"),
                                           node("ShaderNodeMath", "GREATER_THAN", _1=0.75), node("ShaderNodeMix"))
    link(space.outputs["Backfacing"], side.inputs[0])
    link(space.outputs["Normal"], stored.inputs[0])
    link(side.outputs[0], stored.inputs["Scale"])
    link(stored.outputs[0], axes.inputs[0])
    link(axes.outputs[2], upright.inputs[0])
    chosen.data_type = "VECTOR"
    link(upright.outputs[0], chosen.inputs[0])
    link(space.outputs["Normal"], chosen.inputs[4])
    link(stored.outputs[0], chosen.inputs[5])
    sun, lit = node("ShaderNodeVectorMath", "DOT_PRODUCT"), node("ShaderNodeMath", "MAXIMUM", _1=0.0)
    sun.inputs[1].default_value = V((-0.5, -0.47, 0.73))
    link(chosen.outputs[1], sun.inputs[0])
    link(sun.outputs["Value"], lit.inputs[0])
    low, more = (0.36, 0.95) if app else (0.7, 0.36)
    shade, colour, skin = node("ShaderNodeMath", "MULTIPLY_ADD", _1=more, _2=low), node("ShaderNodeVectorMath", "SCALE"), node("ShaderNodeEmission")
    link(lit.outputs[0], shade.inputs[0])
    link(texture.outputs[0], colour.inputs[0])
    link(shade.outputs[0], colour.inputs["Scale"])
    link(colour.outputs[0], skin.inputs[0])
    mix, clear, end = node("ShaderNodeMixShader"), node("ShaderNodeBsdfTransparent"), node("ShaderNodeOutputMaterial")
    link(alpha.outputs[0], mix.inputs[0])
    link(clear.outputs[0], mix.inputs[1])
    link(skin.outputs[0], mix.inputs[2])
    link(mix.outputs[0], end.inputs[0])
    return m


def stage():
    scene = bpy.context.scene
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    scene.camera, scene.render.engine = camera, "CYCLES"
    scene.cycles.device, scene.cycles.transparent_max_bounces, scene.cycles.max_bounces = "CPU", 48, 1
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.color_mode = "RGBA"
    return scene, camera


def far_picture(atlas, letter, near, view, scene, camera, scratch):
    """Renders the near model from the front into its place in the sheet, four samples a pixel each way."""
    u0, v0, u1, v1 = view["uv"]
    x0, y0, x1, y1 = math.floor(u0), math.floor(v0), math.ceil(u1), math.ceil(v1)
    kx, ky = 2 * view["x"] / (u1 - u0), (view["high"] - view["low"]) / (v1 - v0)  # metres per pixel
    left, right, low, high = -view["x"] - (u0 - x0) * kx, view["x"] + (x1 - u1) * kx, view["low"] - (v0 - y0) * ky, view["high"] + (y1 - v1) * ky
    # Pixels of the sheet are not square in metres: render square ones, then shrink each way by its own factor.
    nx, ny = (x1 - x0) * 4, (y1 - y0) * 4
    scene.render.resolution_x, scene.render.resolution_y = nx, ny
    scene.render.pixel_aspect_x, scene.render.pixel_aspect_y = (1, (ky / kx)) if ky > kx else (kx / ky, 1)
    camera.data.type, camera.location, camera.rotation_euler = "ORTHO", ((left + right) / 2, -30, (low + high) / 2), (math.pi / 2, 0, 0)
    camera.data.sensor_fit = "HORIZONTAL"
    camera.data.ortho_scale = right - left
    scene.render.film_transparent, scene.cycles.samples, scene.render.filepath = True, 4, f"{scratch}/far.png"
    for o in scene.objects:
        o.hide_render = o is not near
    bpy.ops.render.render(write_still=True)
    a = pixels(f"{scratch}/far.png").reshape(y1 - y0, 4, x1 - x0, 4, 4)
    alpha = a[..., 3].mean((1, 3))
    rgb = (a[..., :3] * a[..., 3:]).sum((1, 3)) / np.maximum(a[..., 3:].sum((1, 3)), 1e-4)
    alpha = np.clip((alpha - 0.36) * 1.8 + 0.5, 0, 1) * (alpha > 0.05)  # a thin arm covers less than half a pixel
    sx, sy, sw, sh = SLOTS[letter]
    slot = np.zeros((sh, sw, 4), np.float32)
    slot[y0 - sy:y1 - sy, x0 - sx:x1 - sx] = np.dstack([rgb, alpha])
    atlas[sy:sy + sh, sx:sx + sw] = bleed(slot)
    print("CROWN far", letter, "metres per pixel", round(kx, 3), round(ky, 3), "cover", round(float((alpha > 0.5).mean()), 3), flush=True)


def export(name, lods, path):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    bpy.ops.object.select_all(action="DESELECT")
    for i, o in enumerate(lods):
        o.parent, o.name, o.hide_render = root, f"{name}_LOD{i}", False
        o.select_set(True)
    root.select_set(True)
    save(path)


def save(path):
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")


def build():
    scratch = bpy.app.tempdir
    bpy.ops.wm.read_factory_settings(use_empty=True)
    atlas = pixels(sheet)
    for i, (x, y) in enumerate(SIDES):
        atlas[y:y + 256, x:x + 128] = rosette(300 + i)
    atlas[0:512, 896:1024] = bark(atlas[4:508, 900:1020].copy())
    pictures = [fan(400 + i, 6 + i % 2, straw) for i, straw in enumerate(((), (1,), (), (5,)))]

    def fans():
        for (x, y), a in zip(FANS, pictures):
            atlas[y:y + FAN_H, x:x + FAN_W] = a
        atlas[FANS[0][1] + FAN_H:512, 1536:2048] = atlas[FANS[0][1] + FAN_H - 1, 1536:2048]
    fans()
    write(atlas, f"{out}/T_Flora_Albedo.png")

    counts = {}
    for letter in TREES:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        scene, camera = stage()
        name = f"JoshuaTree_{letter}"
        levels = load(f"{source}/{name}.fbx")
        (near, middle), old, crowns = model(letter, levels)
        lods = [near.build(name + "_a"), middle.build(name + "_b")]
        reach = max(abs(v.co.x) for v in lods[0].data.vertices) + 0.02
        card, view = far_card(letter, levels[2], reach)
        lods.append(card.build(name + "_c"))
        lods[0].data.materials.append(material("plain", f"{out}/T_Flora_Albedo.png", False))
        far_picture(atlas, letter, lods[0], view, scene, camera, scratch)
        lods[0].data.materials.clear()
        path = f"{out}/{name}.fbx"
        export(name, lods, path)
        if letter >= "F":  # today's files of F to I went through Blender twice, which shows in their root's turn
            bpy.ops.wm.read_factory_settings(use_empty=True)
            bpy.ops.import_scene.fbx(filepath=path)
            bpy.ops.object.select_all(action="SELECT")
            save(path)
        counts[name] = {"triangles_old": [old[i] for i in range(3)], "triangles_new": [near.triangles(), middle.triangles(), card.triangles()], "crowns": len(crowns)}
        print("CROWN axes", letter, [tuple(round(x, 2) for x in c["axis"]) for c in crowns], flush=True)
    fans()
    write(atlas, f"{out}/T_Flora_Albedo.png")
    json.dump(counts, open(f"{out}/counts.json", "w"), indent=1)


def preview():
    scratch = bpy.app.tempdir
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene, camera = stage()
    trees = {}
    for when, folder, picture in (("old", source, sheet), ("new", out, f"{out}/T_Flora_Albedo.png")):
        look = material(when, picture, True)
        for letter in TREES:
            before = set(bpy.data.objects)
            bpy.ops.import_scene.fbx(filepath=f"{folder}/JoshuaTree_{letter}.fbx")
            new = set(bpy.data.objects) - before
            for o in new:
                if o.type == "MESH":
                    o.data.materials.clear()
                    o.data.materials.append(look)
            trees[when, letter] = next(o for o in new if o.type == "EMPTY"), {int(o.name.split("_LOD")[1][0]): o for o in new if o.type == "MESH"}

    def flat(name, colour):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        m.node_tree.nodes.clear()
        e, o = m.node_tree.nodes.new("ShaderNodeEmission"), m.node_tree.nodes.new("ShaderNodeOutputMaterial")
        e.inputs[0].default_value = (*colour, 1)
        m.node_tree.links.new(e.outputs[0], o.inputs[0])
        return m
    bpy.ops.mesh.primitive_plane_add(size=600)
    bpy.context.object.data.materials.append(flat("sand", (0.40, 0.25, 0.13)))
    signs, ink = {}, flat("ink", (0.02, 0.02, 0.02))
    for letter in TREES:
        curve = bpy.data.curves.new(letter, "FONT")
        curve.body, curve.size, curve.align_x = letter, 0.5, "CENTER"
        curve.materials.append(ink)
        signs[letter] = bpy.data.objects.new("sign" + letter, curve)
        signs[letter].rotation_euler = (math.radians(60), 0, 0)
        scene.collection.objects.link(signs[letter])
    scene.world = bpy.data.worlds.new("sky")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.21, 0.40, 0.72, 1)

    def shot(when, letters, places, lod, w, h, wide, away, samples):
        """``wide`` metres across at ``away`` metres, horizon kept level."""
        for (which, letter), (root, meshes) in trees.items():
            for i, o in meshes.items():
                o.hide_render = which != when or letter not in letters or i != lod
            if which == when and letter in letters:
                root.location = (places[letters.index(letter)], 0, 0)
        for letter, sign in signs.items():
            sign.hide_render = letter not in letters
            if letter in letters:
                sign.location = (places[letters.index(letter)], -1.6, 0.02)
        camera.data.type, camera.location, camera.rotation_euler = "PERSP", (0, -away, 1.6), (math.pi / 2, 0, 0)
        camera.data.sensor_fit, camera.data.sensor_width, camera.data.lens = "HORIZONTAL", 36, 36 * away / wide
        tall = wide * h / w
        camera.data.shift_y = (tall / 2 - 1.6 - 0.9) / wide
        scene.render.resolution_x, scene.render.resolution_y, scene.render.film_transparent = w, h, False
        scene.cycles.samples, scene.render.filepath = samples, f"{scratch}/shot.png"
        bpy.ops.render.render(write_still=True)
        return pixels(f"{scratch}/shot.png")
    W, rows = 2000, []
    for letters, places in (("ABCDE", (-8.2, -6.2, -2.6, 1.8, 6.6)), ("FGHI", (-6.6, -0.6, 3.6, 7.6))):
        for when in ("old", "new"):
            rows.append(shot(when, letters, places, 0, W, 860, 20, 20, 24))
    spots = (-17.5, -15.6, -12.6, -8.8, -4.4, 1.0, 7.0, 11.0, 15.6)
    # 25 pixels a degree, as on the headset: 57 px for a metre at 25 m, 36 at 40 m. Middle level, as the app shows at 40 m.
    wide = W / 2 / 36
    far = [shot(when, TREES, [s * 0.74 for s in spots], 1, W // 2, 330, wide, 40, 32) for when in ("old", "new")]
    rows.append(np.hstack(far))
    line = np.ones((6, W, 4), np.float32)
    write(np.vstack([x for r in rows[::-1] for x in (r, line)]), f"{out}/preview.jpg", "JPEG")
    for k, r in enumerate(rows):
        write(r, f"{os.environ.get('CROWN_WORK', scratch)}/row{k}.png")


if mode in ("build", "preview"):
    build() if mode == "build" else preview()
