"""Corrections to finished Mojave plants and pictures (Phase 5.4, after the review of 23 Dec).

  blender -b --python-exit-code 1 --python retouch_mojave_flora.py -- <folder with the current files> <out folder>

- Joshua trees: the bark runs up a trunk there and back. Where it turned round in the middle of a step, that step showed a
  smeared strip; now it turns only at a step's edge. Only stems with such a strip change.
- T_Flora_Albedo: the low shrubs' cards get an uneven, narrower foot instead of a straight edge, the grass tufts lose their
  fresh green, and the near creosote's leaves are lighter and more olive.
- T_Mojave_Granite_Diffuse: less yellow, with the dark and pale grain of granite and a few dark stains.
Run it once on each set of files: the pictures' corrections add up.
"""
import json
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector as V

source, out = sys.argv[sys.argv.index("--") + 1:][:2]
report = {}


def pixels(path):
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


def noise(h, w, cells, seed):
    """Smooth noise from 0 to 1 that tiles, ``cells`` lumps across."""
    rng = np.random.default_rng(seed)
    grid = rng.random((cells, cells))
    y, x = np.arange(h) / h * cells, np.arange(w) / w * cells
    y0, x0 = y.astype(int), x.astype(int)
    fy, fx = (y - y0)[:, None], (x - x0)[None]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    g = lambda a, b: grid[(y0 + a) % cells][:, (x0 + b) % cells]
    return (g(0, 0) * (1 - fx) + g(0, 1) * fx) * (1 - fy) + (g(1, 0) * (1 - fx) + g(1, 1) * fx) * fy


# ---------------------------------------------------------------- bark

def rings_of(mesh):
    """Stems as chains of rings: vertices joined by an edge along which the picture's height does not change."""
    # The file keeps every face apart: corners at the same place with the same picture belong together.
    uv, same, of, height = mesh.uv_layers[0].data, {}, {}, {}
    for loop in mesh.loops:
        place, corner = mesh.vertices[loop.vertex_index].co, uv[loop.index].uv
        k = same.setdefault((*(round(x, 4) for x in place), round(corner[0], 4), round(corner[1], 4)), len(same))
        of[loop.vertex_index] = k
        height[k] = corner[1]
    parent = list(range(len(same)))

    def root(k):
        while parent[k] != k:
            parent[k] = parent[parent[k]]
            k = parent[k]
        return k
    for e in mesh.edges:
        a, b = (of[v] for v in e.vertices)
        if abs(height[a] - height[b]) < 2e-6:
            parent[root(a)] = root(b)
    rings, near = {}, {}
    for v, k in of.items():
        rings.setdefault(root(k), []).append(v)
    for e in mesh.edges:
        a, b = (root(of[v]) for v in e.vertices)
        if a != b:
            near.setdefault(a, set()).add(b)
            near.setdefault(b, set()).add(a)
    return rings, near, {v: height[k] for v, k in of.items()}


def turn_at_rings(mesh, world):
    rings, near, height = rings_of(mesh)
    # A stem's closing cap is one point, not a ring.
    rings = {k: r for k, r in rings.items() if len({tuple(round(x, 3) for x in mesh.vertices[v].co) for v in r}) >= 3}
    middle = {k: sum((world @ mesh.vertices[v].co for v in r), V()) / len(r) for k, r in rings.items()}
    links = {k: [n for n in near.get(k, ()) if n in rings] for k in rings}
    seen, mended = set(), 0
    for start in rings:
        if start in seen or len(links[start]) != 1:
            continue
        chain = [start]
        seen.add(start)
        while True:
            step = [n for n in links[chain[-1]] if n not in seen]
            if len(step) != 1:
                break
            chain.append(step[0])
            seen.add(step[0])
        if len(chain) < 3:
            continue
        tall = [(middle[b] - middle[a]).length for a, b in zip(chain, chain[1:])]
        run = [abs(height[rings[b][0]] - height[rings[a][0]]) for a, b in zip(chain, chain[1:])]
        rate = 0.2461 / 1.6  # build_joshua2.py lays the bark tile, 0.2461 of the sheet high, over 1.6 m of stem
        if max(height[rings[k][0]] for k in chain) > 0.25 or min(r / t for r, t in zip(run, tall)) > 0.45 * rate:
            continue
        low, size = 0.002, 0.246
        at, way, new = height[rings[chain[0]][0]], 1, {chain[0]: height[rings[chain[0]][0]]}
        for k, t in zip(chain[1:], tall):
            if not low - 1e-6 <= at + way * t * rate <= low + size + 1e-6:
                way = -way
            at = min(max(at + way * t * rate, low), low + size)
            new[k] = at
        change = {v: new[k] for k in chain for v in rings[k]}
        layer = mesh.uv_layers[0].data
        for loop in mesh.loops:
            if loop.vertex_index in change:
                layer[loop.index].uv[1] = change[loop.vertex_index]
        mended += 1
    return mended


for letter in "ABCDEFGHI":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    name = f"JoshuaTree_{letter}"
    bpy.ops.import_scene.fbx(filepath=f"{source}/{name}.fbx", colors_type="LINEAR")
    mended = {o.name: turn_at_rings(o.data, o.matrix_world) for o in bpy.data.objects if o.type == "MESH" and not o.name.endswith("LOD2")}
    report[name] = mended
    if any(mended.values()):
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.export_scene.fbx(filepath=f"{out}/{name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                                 add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")

# ---------------------------------------------------------------- plants' pictures

atlas = pixels(f"{source}/T_Flora_Albedo.png")
for n, x in enumerate((0, 512, 1024, 1536)):
    tile = atlas[1792:2048, x:x + 512]
    side = np.abs((np.arange(512) + 0.5) / 256 - 1)
    rough = noise(8, 512, 23, 40 + n)[0] * 0.7 + noise(8, 512, 61, 50 + n)[0] * 0.3
    foot = 256 * (0.03 + 0.17 * np.clip(side - 0.12, 0, 1) ** 1.3 + 0.13 * (rough - 0.35))
    tile[..., 3] *= np.clip((np.arange(256)[:, None] - foot[None]) / 3 + 0.5, 0, 1)
for x, y, tint in ((256, 1024, (1.0, 0.97, 0.9)), (384, 1024, (1.0, 0.95, 0.86)), (256, 1152, None), (384, 1152, (1.0, 0.97, 0.92))):
    tile = atlas[y:y + 128, x:x + 128]
    grey = tile[..., :3] @ np.array([0.3, 0.59, 0.11], np.float32)
    tile[..., :3] = grey[..., None] * np.array([1.12, 1.0, 0.72], np.float32) if tint is None else tile[..., :3] * tint

atlas[0:512, 0:512, :3] *= np.array([1.2, 1.24, 1.12], np.float32)  # the near creosote's twigs with leaves
write(atlas, f"{out}/T_Flora_Albedo.png")

# ---------------------------------------------------------------- granite

stone = pixels(f"{source}/T_Mojave_Granite_Diffuse.png")
h, w = stone.shape[:2]
grey = stone[..., :3] @ np.array([0.3, 0.59, 0.11], np.float32)
colour = grey[..., None] * 0.55 + stone[..., :3] * 0.45
rng = np.random.default_rng(5)
grain = np.zeros((h, w), np.float32)
for size, count, strength in ((3, 9000, -0.34), (5, 2600, -0.28), (4, 8000, 0.22), (7, 1500, 0.16)):
    ys, xs = rng.integers(0, h, count), rng.integers(0, w, count)
    turn, long = rng.uniform(0, math.pi, count), rng.uniform(1, 1.9, count)
    for y, x, a, l in zip(ys, xs, turn, long):
        r = int(size * l) + 1
        yy, xx = np.mgrid[-r:r + 1, -r:r + 1]
        u, v = (xx * math.cos(a) + yy * math.sin(a)) / l, -xx * math.sin(a) + yy * math.cos(a)
        spot = np.clip(1.3 - np.hypot(u, v) / size * 1.3, 0, 1) * strength
        grain[np.ix_((y + yy[:, 0]) % h, (x + xx[0]) % w)] += spot
stain = np.clip((noise(h, w, 5, 9) * 0.6 + noise(h, w, 13, 10) * 0.4 - 0.52) * 3.2, 0, 1)
colour *= (1 + np.clip(grain, -0.45, 0.3))[..., None] * (1 - 0.3 * stain[..., None] * np.array([0.85, 0.95, 1.0], np.float32))
report["granite mean before, after"] = [[round(float(c), 3) for c in a.reshape(-1, 3).mean(0)] for a in (stone[..., :3], colour)]
stone[..., :3] = colour
write(stone, f"{out}/T_Mojave_Granite_Diffuse.png")
json.dump(report, open(f"{out}/report.json", "w"), indent=1)
