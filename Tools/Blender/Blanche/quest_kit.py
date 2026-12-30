"""Quest 3 version of the Blanche world: light meshes, one plant atlas, baked light. Three stages, each its own run:

  blender -b -P Tools/Blender/Blanche/quest_kit.py -- build  <work folder>          low meshes + textures
  blender -b <work>/quest_built.blend -P quest_kit.py -- map    <work> sun|sky      light of the linen (texture)
  blender -b <work>/quest_built.blend -P quest_kit.py -- ground <work> sun|sky      light of deck and meadow (from above)
  blender -b <work>/quest_built.blend -P quest_kit.py -- verts  <work> sun|sky      light of everything else (per vertex)
  blender -b <work>/quest_built.blend -P quest_kit.py -- items  <work>              light of the ingredients to pick up
  blender -b <work>/quest_built.blend -P quest_kit.py -- export <work> <out folder>  FBX files, textures, preview

Data for the shader (Perfume/Blanche):
  UV0 = photo; UV1 = place in the light atlas (linen) or (sun, sky) light itself (plants, wood, basket);
  vertex colour R = how much it moves in the wind. Sun light 1 = fully lit surface facing the sun; sky light 1 = open sky.
"""
import json
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index("--") + 1:]
stage, work = args[0], args[1]
ATLAS, LIGHT, AREA = 2048, 1024, 24.0  # plant atlas (px), linen light atlas (px), baked ground area (m, centred)
# Cells of the plant atlas: x, y, width, height in 1/8 of its size (y from the bottom).
CELL = {"rose": (0, 0, 1, 1), "peony": (1, 0, 1, 1), "violet": (2, 0, 1, 1), "stem": (3, 0, 1, 1), "daisy": (4, 0, 1, 1), "yellow": (5, 0, 1, 1),
        "rose_leaf": (0, 1, 2, 2), "peony_leaf": (2, 1, 2, 2), "violet_leaf": (4, 1, 2, 2), "grass0": (0, 4, 4, 2), "grass1": (4, 4, 4, 2), "grass2": (0, 6, 4, 2), "grass3": (4, 6, 4, 2)}


def cell_uv(name, u, v, m=0.03):
    x, y, w, h = CELL[name]
    return ((x + w * (m + (1 - 2 * m) * u)) / 8, (y + h * (m + (1 - 2 * m) * v)) / 8)


def save_png(px, path, color="sRGB"):
    h, w = px.shape[:2]
    if px.shape[2] == 3:
        px = np.dstack([px, np.ones((h, w))])
    im = bpy.data.images.new(os.path.basename(path), w, h, alpha=True)
    im.colorspace_settings.name = color
    im.pixels.foreach_set(px.astype(np.float32).ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    bpy.data.images.remove(im)


def load(path, size=None, color=None):
    im = bpy.data.images.load(path)
    if color:
        im.colorspace_settings.name = color
    if size:
        im.scale(*size)
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
    im.pixels.foreach_get(a)
    a = a.reshape(im.size[1], im.size[0], 4)
    bpy.data.images.remove(im)
    return a


def white(name, trans):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    d, tr, mix, o = (t.nodes.new(k) for k in ("ShaderNodeBsdfDiffuse", "ShaderNodeBsdfTranslucent", "ShaderNodeMixShader", "ShaderNodeOutputMaterial"))
    d.inputs[0].default_value = tr.inputs[0].default_value = (0.8, 0.8, 0.8, 1)
    mix.inputs[0].default_value = trans
    for a, b in ((d.outputs[0], mix.inputs[1]), (tr.outputs[0], mix.inputs[2]), (mix.outputs[0], o.inputs[0])):
        t.links.new(a, b)
    return m


# ================================================================ build


def build():
    sys.argv = ["x", "--", os.path.join(HERE, "linen"), os.path.join(work, "look.blend"), work]
    g = {"__file__": os.path.join(HERE, "build_blanche_world.py"), "__name__": "look"}
    exec(compile(open(g["__file__"], encoding="utf8").read(), g["__file__"], "exec"), g)
    sc = bpy.context.scene
    Builder, petal_grid, leaf_matrix, ground_z, GOLDEN = (g[k] for k in ("Builder", "petal_grid", "leaf_matrix", "ground_z", "GOLDEN"))
    rng = random.Random(77)
    q = bpy.data.collections.new("QUEST")
    sc.collection.children.link(q)

    # ---- plant atlas: leaf sprays and grass photographed from the detailed models, petals painted
    atlas = np.zeros((ATLAS, ATLAS, 4), np.float32)
    for c in list(sc.collection.children):
        if c.name != "QUEST":
            c.hide_render = True
    shoot = bpy.data.collections.new("Shoot")
    sc.collection.children.link(shoot)
    bg = sc.world.node_tree.nodes["Background"]
    link = bg.inputs[0].links[0]
    sky_socket = link.from_socket
    sc.world.node_tree.links.remove(link)
    bg.inputs[0].default_value = (1, 1, 1, 1)
    cam = bpy.data.objects.new("Shoot", bpy.data.cameras.new("Shoot"))
    shoot.objects.link(cam)
    cam.data.type = "ORTHO"
    sc.camera, sc.render.film_transparent, sc.use_nodes = cam, True, False
    sc.view_settings.view_transform, sc.view_settings.look, sc.view_settings.exposure = "Standard", "None", 0
    sc.render.image_settings.color_mode = "RGBA"
    sc.cycles.samples = 24

    def photograph(name, objects, width, height, look, up_z):
        x, y, w, h = (v * ATLAS // 8 for v in CELL[name])
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
        cam.data.ortho_scale = max(width, height * w / h) if w >= h else height
        cam.location = Vector(look) + (Vector((0, -3, 0)) if up_z else Vector((0, 0, 3)))
        cam.rotation_euler = (math.pi / 2, 0, 0) if up_z else (0, 0, 0)
        path = os.path.join(work, f"cell_{name}.png")
        sc.render.filepath = path
        if not os.path.exists(path):  # delete the file to photograph it again
            bpy.ops.render.render(write_still=True)
        a = load(path)
        # Colour runs on under the cut-out edge, so no dark fringe shows in the distance.
        solid = a[..., 3] > 0.5
        mean = a[solid][:, :3].mean(0)
        a[..., :3] = np.where(a[..., 3:] > 0.02, a[..., :3] / np.maximum(1, 1), mean)
        for _ in range(6):
            blur = sum(np.roll(a, s, ax) for s in (1, -1) for ax in (0, 1)) / 4
            a[..., :3] = np.where(solid[..., None], a[..., :3], blur[..., :3])
        atlas[y:y + h, x:x + w] = a
        for o in objects:
            bpy.data.objects.remove(o)

    M_LEAF, M_GRASS, M_STEM = g["M_LEAF"], g["M_GRASS"], g["M_STEM"]
    for name, n, ln, wd in (("rose_leaf", 5, 0.40, 0.135), ("peony_leaf", 3, 0.62, 0.105), ("violet_leaf", 1, 0.86, 0.40)):
        b = Builder()
        b.tube([(0, 0, 0), (0, 0.55 if n > 1 else 0.2, 0)], [0.012, 0.008], 1, 5)
        for k in range(n):
            if n == 5:
                at, turn = ((0, 0.52), (0, 0.42), (0, 0.42), (0, 0.16), (0, 0.16))[k], (0, -0.95, 0.95, -1.15, 1.15)[k]
            else:
                at, turn = (0, 0.33 if n == 3 else 0.08), (0, -0.62, 0.62)[k]
            g["leaf_grid"](b, 0, Matrix.Translation((*at, 0.01 * k)) @ Matrix.Rotation(turn, 4, "Z"), ln, wd, 0.15, 0.05, 10)
        photograph(name, [b.build(name, [M_LEAF, M_STEM], shoot)], 1, 1, (0, 0.5, 0), False)
    scans = g["scans"]
    for k in range(4):
        obs = []
        for j in range(15):
            key = ("mid_a", "mid_b", "large_b", "large_a", "mid_c")[(j + k) % 5]
            src = scans["grass_medium_01_" + key] if j % 3 else g["grass_a"]
            o = bpy.data.objects.new("s", src.data)
            shoot.objects.link(o)
            o.location = (rng.uniform(-0.24, 0.24), rng.uniform(-0.1, 0.1), -0.005)
            o.rotation_euler = (0, 0, rng.uniform(0, 6.28))
            o.scale = (rng.uniform(0.8, 1.25),) * 3
            obs.append(o)
        photograph(f"grass{k}", obs, 0.68, 0.34, (0, 0, 0.165), True)

    # The meadow from above, 2 m wide, repeating: every tuft near an edge also stands beyond the other one.
    obs = []
    from_above = os.path.join(work, "T_Blanche_Meadow.png")
    for j in range(0 if os.path.exists(from_above) else 620):
        px, py, a, s = rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(0, 6.28), rng.uniform(0.9, 1.5)
        for ox in (-2, 0, 2):
            for oy in (-2, 0, 2):
                if abs(px + ox) < 1.25 and abs(py + oy) < 1.25:
                    o = bpy.data.objects.new("m", scans["grass_medium_01_" + ("large_a", "large_b", "large_c", "mid_b", "mid_c")[j % 5]].data)
                    shoot.objects.link(o)
                    o.location, o.rotation_euler, o.scale = (px + ox, py + oy, rng.uniform(-0.03, 0)), (0, 0, a), (s, s, s)
                    obs.append(o)
    me = bpy.data.meshes.new("soil")
    me.from_pydata([(-2, -2, -0.02), (2, -2, -0.02), (2, 2, -0.02), (-2, 2, -0.02)], [], [(0, 1, 2, 3)])
    me.materials.append(g["plain"]("Soil", (0.09, 0.10, 0.04), 1.0))
    soil = bpy.data.objects.new("soil", me)
    shoot.objects.link(soil)
    sc.render.resolution_x = sc.render.resolution_y = 1024
    cam.data.ortho_scale, cam.location, cam.rotation_euler = 2.0, (0, 0, 3), (0, 0, 0)
    sc.render.filepath = from_above
    sc.cycles.samples, sc.cycles.transparent_max_bounces, sc.cycles.max_bounces = 5, 6, 2
    if obs:
        bpy.ops.render.render(write_still=True)
    for o in obs + [soil]:
        bpy.data.objects.remove(o)

    yy, xx = np.mgrid[0:256, 0:256] / 255.0
    noise_ = np.random.default_rng(3).random((256, 64))
    streak = np.repeat(noise_, 4, 1)
    for _ in range(3):
        streak = (streak + np.roll(streak, 1, 1) + np.roll(streak, -1, 1)) / 3
    streak = np.cumsum(streak - streak.mean(0), 0)
    streak = streak / np.abs(streak).max() * 0.05
    lin = lambda c: np.asarray(c, np.float32)
    for name, a, c in (("rose", (0.74, 0.22, 0.30), (0.92, 0.62, 0.64)), ("peony", (0.90, 0.72, 0.70), (0.94, 0.92, 0.90)), ("violet", (0.75, 0.65, 0.85), (0.22, 0.10, 0.50)),
                       ("daisy", (0.85, 0.85, 0.70), (0.93, 0.93, 0.92)), ("stem", (0.10, 0.17, 0.05), (0.14, 0.22, 0.07)), ("yellow", (0.70, 0.45, 0.10), (0.88, 0.66, 0.18))):
        t = np.clip(yy / 0.85, 0, 1)[..., None]
        px = (lin(a) * (1 - t) + lin(c) * t) * (1 + streak[..., None])
        px = np.where(px < .0031308, 12.92 * px, 1.055 * np.maximum(px, 1e-6) ** (1 / 2.4) - .055)
        x, y, w, h = (v * ATLAS // 8 for v in CELL[name])
        atlas[y:y + h, x:x + w] = np.dstack([np.clip(px, 0, 1), np.ones((256, 256))])
    save_png(atlas, os.path.join(work, "T_Blanche_Plants.png"))

    # ---- low meshes
    def finish(b, name, sway, cells=None):
        """Builds a mesh from a Builder whose slots are atlas cells; sway = function of the vertex."""
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(v) for v in b.v], [], b.f)
        uv = me.uv_layers.new(name="UVMap")
        me.uv_layers.new(name="Light")
        for p, slot in zip(me.polygons, b.i):
            p.use_smooth = True
            for li in p.loop_indices:
                u = b.uv[me.loops[li].vertex_index]
                uv.data[li].uv = cell_uv(cells[slot], *u) if cells else u
        col = me.color_attributes.new("Sway", "FLOAT_COLOR", "POINT")
        for v, c in zip(me.vertices, col.data):
            c.color = (sway(v.co), 0, 0, 1)
        o = bpy.data.objects.new(name, me)
        q.objects.link(o)
        return o

    def card(b, slot, m, w, h, bend=0.0):
        """A spray of leaves on a quad bent once across its middle."""
        b.grid([[m @ Vector((s * w / 2, h * t, -bend * h * t * t)) for s in (-1, 1)] for t in (0, 0.55, 1)], slot)

    def low_rose(size=0.040, n=30):
        b = Builder()
        for k in range(n):
            t = k / (n - 1)
            petal_grid(b, 0, k * GOLDEN, 0.001 + 0.011 * t, 0.010 - 0.009 * t, math.radians(80 - 52 * t), math.radians(112 - 82 * t - rng.uniform(0, 26) * t), size * (0.62 + 0.30 * t), size * (0.24 + 0.24 * t), 1.0 + 0.45 * t, 0.006, k + rng.random(), 4, 4 if t > 0.35 else 3)
        return b

    def low_peony():
        b = Builder()
        for k in range(10):
            petal_grid(b, 0, k * GOLDEN * 1.02, 0.008, 0.0, math.radians(8 + (k % 3) * 8), math.radians(38 + (k % 3) * 14), 0.074, 0.044, 1.5, 0.012, k, 4, 4)
        for k in range(34):
            t = k / 33
            petal_grid(b, 0, k * GOLDEN, 0.002 + 0.016 * t, 0.012 - 0.006 * t, math.radians(75 - 38 * t), math.radians(100 - 45 * t + rng.uniform(-12, 12)), rng.uniform(0.036, 0.052), rng.uniform(0.014, 0.024), 1.2, 0.015, 50 + k, 3, 3)
        return b

    def bush(heads, stems, height, spread, spray_w, spray_h, sprays):
        b = Builder()
        for s in range(stems):
            az, out = s * GOLDEN + rng.uniform(-0.3, 0.3), spread * math.sqrt((s + 0.4) / stems)
            h = height * rng.uniform(0.72, 1.05) * (1 - 0.25 * (out / spread) ** 2)
            d = Vector((math.cos(az), math.sin(az), 0))
            pts = [d * out * (0.12 + 0.88 * (t / 4) ** 1.5) + Vector((0, 0, h * math.sin(t / 4 * math.pi / 2) ** 0.9)) for t in range(5)]
            b.tube(pts, [0.0045 - 0.0005 * t for t in range(5)], 1, 3)
            for t in range(sprays):
                k = 0.7 + 3.1 * t / max(1, sprays - 1)
                p = pts[int(k)].lerp(pts[int(k) + 1], k % 1)
                card(b, 2, leaf_matrix(p, az + t * 2.4 + rng.uniform(-0.5, 0.5), rng.uniform(0.0, 0.6)), spray_w, spray_h, 0.35)
            axis = (pts[-1] - pts[-2]).normalized().lerp(Vector((0, -0.45, 0.75)), 0.45).normalized()
            b.merge(heads[s % len(heads)], Matrix.Translation(pts[-1]) @ axis.to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Rotation(rng.uniform(0, 6), 4, "Z") @ Matrix.Scale(rng.uniform(0.78, 1.1), 4))
        return b

    def placed(parts, name, cells):
        b = Builder()
        for part, (px, py, s), rz in parts:
            b.merge(part, Matrix.Translation((px, py, ground_z(px, py))) @ Matrix.Rotation(rz, 4, "Z") @ Matrix.Scale(s, 4))
        return finish(b, name, lambda c: min(1, max(0, (c.z + 0.05) / 0.9)) ** 1.5, cells)

    roses = [bush([low_rose(), low_rose(0.036, 26)], 10, 0.95, 0.42, 0.13, 0.14, 13) for _ in range(2)]
    peonies = [bush([low_peony(), low_peony()], 8, 0.72, 0.40, 0.19, 0.24, 12) for _ in range(2)]
    placed([(roses[k % 2], p, k * 1.9) for k, p in enumerate(((-3.0, 1.35, 1.0), (-2.95, 0.45, 0.9), (-3.15, 2.15, 0.85), (-1.9, 3.1, 0.8)))], "Rose Centifolia", ["rose", "stem", "rose_leaf"])
    placed([(peonies[k % 2], p, k * 2.3) for k, p in enumerate(((2.95, 1.2, 1.05), (3.05, 0.3, 0.95), (2.75, 2.35, 1.0), (1.15, 3.15, 0.9), (0.45, 3.25, 0.75)))], "Peony", ["peony", "stem", "peony_leaf"])
    v = Builder()
    for s in range(14):
        az, rad = s * GOLDEN, 0.10 * math.sqrt(s / 14)
        p = Vector((math.cos(az) * rad, math.sin(az) * rad, 0))
        if s % 2:
            top = p * 1.5 + Vector((0, 0, rng.uniform(0.07, 0.11)))
            v.tube([p, top], [0.0014, 0.0010], 1, 3)
            face = leaf_matrix(top, az - math.pi / 2, math.radians(20))
            for ang in (-2.2, -0.75, 0.0, 0.75, 2.2):
                g["leaf_grid"](v, 0, face @ Matrix.Rotation(math.radians(80), 4, "X") @ Matrix.Rotation(ang, 4, "Z"), 0.014, 0.0066, 0.15, -0.15, 2) if False else \
                    v.grid([[face @ Matrix.Rotation(math.radians(80), 4, "X") @ Matrix.Rotation(ang, 4, "Z") @ Vector((sx * w_, y_, 0)) for sx in (-1, 1)] for y_, w_ in ((0, 0.0012), (0.009, 0.0062), (0.014, 0.0034))], 0)
        else:
            card(v, 2, leaf_matrix(p + Vector((0, 0, 0.02)), az, 0.45), 0.062, 0.066, 0.5)
    placed([(v, (rng.uniform(-1.6, 1.0), rng.uniform(2.85, 3.3), rng.uniform(1.0, 1.5)), rng.uniform(0, 6)) for _ in range(15)], "Violet", ["violet", "stem", "violet_leaf"])

    # Linen: the simulated sheets at half their grid. The light atlas has 3 x 3 cells.
    linen = []

    def half(grid):
        n = len(grid)
        idx = sorted(set(list(range(0, n, 2)) + [n - 1]))
        return grid[idx]

    look_sheets = [o for o in bpy.data.objects if o.name.startswith("Linen Sheet")]
    special = [("Linen in Basket", bpy.data.objects["Washed Linen in Basket"])]
    for name, src in [(f"Linen Sheet {k}", o) for k, o in enumerate(look_sheets)] + special:
        me = src.data
        cols = me.polygons[0].vertices
        nx = max(abs(cols[3] - cols[0]), abs(cols[1] - cols[0]))
        co = np.array([src.matrix_world @ w.co for w in me.vertices]).reshape(-1, nx, 3)
        uv0 = np.zeros((len(me.vertices), 2))
        for lp, d in zip(me.loops, me.uv_layers[0].data):
            uv0[lp.vertex_index] = d.uv
        uv0 = uv0.reshape(-1, nx, 2)
        co, uv0 = (np.stack([row[sorted(set(list(range(0, nx, 2)) + [nx - 1]))] for row in half(a)]) for a in (co, uv0))
        rows, c = co.shape[:2]
        cell = len(linen)
        verts = co.reshape(-1, 3)
        faces = [(j * c + i, j * c + i + 1, (j + 1) * c + i + 1, (j + 1) * c + i) for j in range(rows - 1) for i in range(c - 1)]
        centre = verts.mean(0)
        a, b_, d_ = verts[faces[len(faces) // 2][0]], verts[faces[len(faces) // 2][1]], verts[faces[len(faces) // 2][3]]
        towards = np.array([0, 0, 1.0]) if name in dict(special) else np.array([0, 0, 1.4]) - centre
        if np.dot(np.cross(b_ - a, d_ - a), towards) < 0:
            faces = [f[::-1] for f in faces]
        me2 = bpy.data.meshes.new(name)
        me2.from_pydata(verts.tolist(), [], faces)
        me2.polygons.foreach_set("use_smooth", [True] * len(faces))
        l0, l1 = me2.uv_layers.new(name="UVMap"), me2.uv_layers.new(name="Light")
        flat = uv0.reshape(-1, 2)
        for li, lp in enumerate(me2.loops):
            j, i = divmod(lp.vertex_index, c)
            l0.data[li].uv = flat[lp.vertex_index] * 2.2
            l1.data[li].uv = ((cell % 3 + 0.015 + 0.97 * i / (c - 1)) / 3, (cell // 3 + 0.015 + 0.97 * (1 - j / (rows - 1))) / 3)
        col = me2.color_attributes.new("Sway", "FLOAT_COLOR", "POINT")
        top, low = verts[:, 2].max(), verts[:, 2].min()
        for w, cd in zip(verts, col.data):
            cd.color = (((top - w[2]) / (top - low)) ** 1.4 if name.startswith("Linen Sheet") else 0, 0, 0, 1)
        o = bpy.data.objects.new(name, me2)
        q.objects.link(o)
        linen.append(o.name)

    # Wood, pegs, basket, folded linen: joined and slimmed copies, lit per vertex.
    def joined(name, sources, ratio=1.0, scale_uv=None, bevel_free=False):
        dg = bpy.context.evaluated_depsgraph_get()
        import bmesh
        bm = bmesh.new()
        for src in sources:
            me = src.data.copy()
            me.transform(src.matrix_world)
            if not me.uv_layers:
                uvl = me.uv_layers.new(name="UVMap")
                for p in me.polygons:  # box mapping, grain along the longest side
                    ax = max(range(3), key=lambda k: abs(p.normal[k]))
                    other = [k for k in range(3) if k != ax]
                    if src.dimensions[other[0]] < src.dimensions[other[1]]:
                        other.reverse()
                    for li in p.loop_indices:
                        co = me.vertices[me.loops[li].vertex_index].co
                        uvl.data[li].uv = (co[other[0]] / 1.8, 0.03 + (co[other[1]] % 0.1) / 1.8)
            me.uv_layers[0].name = "UVMap"
            bm.from_mesh(me)
            bpy.data.meshes.remove(me)
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new(name, me)
        q.objects.link(o)
        if ratio < 1:
            mod = o.modifiers.new("d", "DECIMATE")
            mod.ratio = ratio
            bpy.context.view_layer.update()
            new = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
            o.modifiers.clear()
            o.data = new
        if "Light" not in o.data.uv_layers:
            o.data.uv_layers.new(name="Light")
        col = o.data.color_attributes.new("Sway", "FLOAT_COLOR", "POINT")
        col.data.foreach_set("color", [0, 0, 0, 1] * len(o.data.vertices))
        return o

    by = lambda *n: [o for o in bpy.data.objects if o.name.split(".")[0] in n and o.users_collection and o.users_collection[0].name not in ("QUEST", "Kit (templates)")]
    # The ingredients' table, where the Mojave has its tray: top at 0.953 m, middle at (0.445, 0.945).
    g["box"]("Tray Table", (0.36, 0.27, 0.022), (0.445, 0.945, 0.942), g["M_POST"], g["ENV"], 0.004)
    for sx in (-1, 1):
        g["box"]("Tray Table", (0.022, 0.21, 0.03), (0.445 + sx * 0.145, 0.945, 0.915), g["M_POST"], g["ENV"], 0.003)
        for sy in (-1, 1):
            g["box"]("Tray Table", (0.026, 0.026, 0.90), (0.445 + sx * 0.145, 0.945 + sy * 0.10, 0.45), g["M_POST"], g["ENV"], 0.003)
    joined("Wood", by("Tray Table", "Line Post", "Line Arm", "Bench", "Bench Leg", "Deck Edge"), 0.35)
    joined("Stand Caster", by("Bottle Stand (Return Rock)"))  # only casts the shadow of the shared return rock
    joined("Pegs", by("Peg"), 0.18)
    joined("Lines", by("Line"), 0.35)
    joined("Sandalwood", by("Sandalwood"), 0.4)
    joined("Folded Linen", by("Folded Linen"), 0.45)
    joined("Basket", by("Wicker Basket"), 0.28)

    # Deck: one box per board without its underside; meadow: a coarse disc.
    b = Builder()
    deck_uv = []
    for o in by("Deck Board"):
        w, l = o.dimensions.x / 2 - 0.0005, o.dimensions.y / 2
        x, y = o.location.x, o.location.y
        row, start = rng.randrange(13), rng.random()
        n = max(2, int(l * 2 / 0.6))
        prof = ((-w, -0.02), (-w + 0.003, 0.0), (w - 0.003, 0.0), (w, -0.02))
        base = len(b.v)
        b.grid([[Vector((x + px, y - l + 2 * l * j / n, pz)) for px, pz in prof] for j in range(n + 1)], 0)
        for i in range(base, len(b.v)):
            p = b.v[i]
            b.uv[i] = (start + p.y / 1.8, (row + 0.5 + 0.88 * (p.x - x) / 0.138) / 13)
    finish(b, "Deck", lambda c: 0)
    b = Builder()
    radii = [0, 1.8, 2.6, 3.5, 5, 7, 9.5, 13, 18, 26, 40, 65, 110, 170]
    b.grid([[Vector((math.sin(2 * math.pi * j / 48) * r, math.cos(2 * math.pi * j / 48) * r, ground_z(math.sin(2 * math.pi * j / 48) * r, math.cos(2 * math.pi * j / 48) * r))) for j in range(49)] for r in radii[1:]], 0)
    b.uv = [(p.x / 2.0, p.y / 2.0) for p in b.v]
    b.f = [f[::-1] for f in b.f]
    finish(b, "Meadow", lambda c: 0)

    # Grass: bent cards that lean with their neighbours; near ones small and dense, far ones wide.
    b = Builder()
    pts, tries = [], 0
    for n, r0, r1, power, w, h in ((1500, 2.3, 7.5, 0.8, 0.50, 0.24), (900, 7, 13, 0.7, 0.85, 0.36), (520, 12, 24, 0.6, 1.6, 0.52)):
        for px, py, pz in g["field_points"](n, r0, r1, power):
            s, a = rng.uniform(0.8, 1.25), rng.uniform(0, math.pi)
            for k in range(2 if r0 < 12 else 1):
                m = Matrix.Translation((px, py, pz)) @ Matrix.Rotation(a + k * (math.pi / 2 + rng.uniform(-0.3, 0.3)) if r0 < 12 else -math.atan2(px, py), 4, "Z") @ Matrix.Rotation(rng.uniform(-0.2, 0.2), 4, "X")
                cell = rng.randrange(4)
                b.grid([[m @ Vector((sx * w * s / 2, 0, h * s * t)) for sx in (-1, 1)] for t in (0, 1)], cell)
    grass = finish(b, "Grass", lambda c: 0, ["grass0", "grass1", "grass2", "grass3"])
    # Tips move, feet do not: every card stores four corners, the upper two last.
    col = grass.data.color_attributes["Sway"].data
    for i in range(len(col)):
        col[i].color = (0.35 if i % 4 >= 2 else 0, 0, 0, 1)
    d = Builder()
    for px, py, pz in g["pts"][:520]:
        h, a = rng.uniform(0.24, 0.42), rng.uniform(0, 6.28)
        p = Vector((px, py, pz))
        d.tube([p, p + Vector((0.01, 0, h))], [0.0014, 0.0011], 1, 3)
        m = Matrix.Translation(p + Vector((0.01, 0, h))) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Rotation(0.35, 4, "X")
        for k in range(3):
            t = m @ Matrix.Rotation(k * math.pi / 3, 4, "Z")
            d.grid([[t @ Vector((sx * 0.006, y_, 0.001 * k)) for sx in (-1, 1)] for y_ in (-0.021, 0.021)], 0)
        d.grid([[m @ Vector((sx * 0.005, y_, 0.006)) for sx in (-1, 1)] for y_ in (-0.005, 0.005)], 2)
    finish(d, "Meadow Daisies", lambda c: 0.25, ["daisy", "stem", "yellow"])

    # ---- ingredients to pick up: finer than the garden's flowers, each standing on 0 around its own middle
    its = bpy.data.collections.new("ITEMS")
    sc.collection.children.link(its)

    def item(b, name, cells):
        lo = [min(v[i] for v in b.v) for i in range(3)]
        hi = [max(v[i] for v in b.v) for i in range(3)]
        b.v = [Vector((v[0] - (lo[0] + hi[0]) / 2, v[1] - (lo[1] + hi[1]) / 2, v[2] - lo[2])) for v in b.v]
        o = finish(b, name, lambda c: 0, cells)
        q.objects.unlink(o)
        its.objects.link(o)

    def cut_flower(head, name, cells, stem, w, h, tilt):
        b = Builder()
        b.tube([(0, 0, -stem), (0.004, 0, -stem * 0.5), (0, 0, 0)], [0.0028, 0.0026, 0.0032], 1, 6)
        b.merge(head, Matrix.Identity(4))
        for az in (0.5, -0.6):
            card(b, 2, leaf_matrix(Vector((0, 0, -stem * 0.55)), az - 1.57, 0.5), w, h, 0.3)
        lying = Builder()
        lying.merge(b, Matrix.Rotation(math.radians(tilt), 4, "X"))
        item(lying, name, cells)

    big = Builder()
    for k in range(46):
        t = (k / 45) ** 0.8
        petal_grid(big, 0, k * GOLDEN, 0.001 + 0.011 * t, 0.010 - 0.009 * t, math.radians(80 - 52 * t), math.radians(112 - 82 * t - rng.uniform(0, 26) * t), 0.040 * (0.62 + 0.30 * t), 0.040 * (0.20 + 0.27 * t), 1.0 + 0.45 * t, 0.007, k + rng.random(), 6, 6 if t > 0.4 else 5)
    cut_flower(big, "Item Rose Centifolia", ["rose", "stem", "rose_leaf"], 0.085, 0.062, 0.068, 62)
    full = Builder()
    for k in range(12):
        petal_grid(full, 0, k * GOLDEN * 1.02, 0.008, 0.0, math.radians(8 + (k % 3) * 8), math.radians(38 + (k % 3) * 14), 0.058, 0.034, 1.5, 0.012, k, 6, 6)
    for k in range(46):
        t = k / 45
        petal_grid(full, 0, k * GOLDEN, 0.002 + 0.014 * t, 0.010 - 0.005 * t, math.radians(75 - 38 * t), math.radians(100 - 45 * t + rng.uniform(-12, 12)), rng.uniform(0.028, 0.041), rng.uniform(0.011, 0.018), 1.2, 0.014, 50 + k, 5, 5)
    cut_flower(full, "Item Peony", ["peony", "stem", "peony_leaf"], 0.075, 0.07, 0.085, 58)
    posy = Builder()
    for s in range(11):
        az, rad = s * GOLDEN, 0.030 * math.sqrt(s / 11)
        top = Vector((math.cos(az) * rad, math.sin(az) * rad, 0.075 - rad * 0.35 + rng.uniform(-0.004, 0.004)))
        posy.tube([Vector((math.cos(az) * rad * 0.15, math.sin(az) * rad * 0.15, 0)), top * 0.6, top], [0.0011, 0.001, 0.0009], 1, 4)
        face = Matrix.Translation(top) @ (Vector((math.cos(az) * 0.5, math.sin(az) * 0.5 - 0.5, 0.8)).to_track_quat("Z", "Y").to_matrix().to_4x4())
        for ang in (-2.2, -0.75, 0.0, 0.75, 2.2):
            m = face @ Matrix.Rotation(ang, 4, "Z")
            posy.grid([[m @ Vector((sx * w_, y_, z_ - 0.0012 * abs(sx))) for sx in (-1, -0.5, 0, 0.5, 1)] for y_, w_, z_ in ((0, 0.0010, 0), (0.004, 0.0044, 0.0010), (0.009, 0.0062, 0.0012), (0.013, 0.0048, 0), (0.0145, 0.002, -0.001))], 0)
    for s in range(15):  # a full, uneven collar: no two leaves at the same height or angle
        turn = leaf_matrix(Vector((0, 0, 0.034 + 0.0011 * s)), s * GOLDEN + rng.uniform(-0.2, 0.2), rng.uniform(0.25, 0.75))
        size = rng.uniform(0.84, 1.08)
        card(posy, 2, turn, 0.044 * size, 0.043 * size, rng.uniform(0.3, 0.8))
    lying = Builder()
    lying.merge(posy, Matrix.Rotation(math.radians(70), 4, "X"))
    item(lying, "Item Violet", ["violet", "stem", "violet_leaf"])

    def slab(b, size, at, rz, k, soft=0.0, power=0.22, n=28, rows=22):
        """A soft-edged block: soap, or a folded cloth when it is soft."""
        turn = Matrix.Translation(at) @ Matrix.Rotation(rz, 4, "Z")
        grid = []
        for j in range(rows + 1):
            t = j / rows * 2 - 1
            end = max(0.0, 1 - abs(t) ** 9) ** 0.45
            row = []
            for i in range(n + 1):
                a = 2 * math.pi * i / n
                c, s_ = math.cos(a), math.sin(a)
                y, z = math.copysign(abs(c) ** power, c) * size[1] / 2, math.copysign(abs(s_) ** (0.75 if soft else 0.4), s_) * size[2] / 2
                w = g["noise"].noise(Vector((t * 2.2, y * 30, k * 5.1))) * soft
                row.append(turn @ Vector((t * size[0] / 2 * (1 if soft else 0.75 + 0.25 * abs(end)), y * ((0.97 + 0.4 * w) if soft else 0.55 + 0.45 * end), z * (0.25 + 0.75 * end) + 0.004 * w)))
            grid.append(row)
        b.grid(grid, 0)

    soap = Builder()
    slab(soap, (0.084, 0.054, 0.027), Vector((0, 0, 0)), 0, 1)
    item(soap, "Item Aldehyde", ["yellow"])
    cloth, z = Builder(), 0
    for k, th in enumerate((0.012, 0.010, 0.012, 0.009)):
        slab(cloth, (0.105, 0.078, th), Vector((0.001 * k, -0.001 * k, z + th / 2)), 0.02 * (k % 3 - 1), k, 1.0)
        z += th * 0.92
    item(cloth, "Item Musk", None)
    me = its.objects["Item Musk"].data
    for lp, d in zip(me.loops, me.uv_layers[0].data):
        c = me.vertices[lp.vertex_index].co
        d.uv = (c.x * 2.2 + 0.3, (c.y + c.z) * 2.2 + 0.1)
    for k, (dx, dy, dz, rz, ln) in enumerate(((-0.016, 0, 0.011, 0.25, 0.105), (0.018, 0.004, 0.011, -0.12, 0.095), (0.0, 0.0, 0.032, 0.95, 0.088))):
        g["box"]("Sandal Stick", (0.026, ln, 0.021), (dx, dy, dz), g["M_POST"], g["ENV"], 0.0018, (0, 0, rz))
    bpy.context.view_layer.update()
    joined("Item Sandalwood", by("Sandal Stick"))
    o = bpy.data.objects["Item Sandalwood"]
    q.objects.unlink(o)
    its.objects.link(o)

    # ---- the scene for baking: detailed grass and look objects off, low meshes on
    bpy.data.collections.remove(shoot)
    sc.world.node_tree.links.new(sky_socket, bg.inputs[0])
    tri = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in q.objects}
    print("TRIS", json.dumps(tri), "TOTAL", sum(tri.values()), flush=True)
    keep = set(q.objects) | set(its.objects)
    sun = bpy.data.objects["Sun"]
    for o in list(bpy.data.objects):
        if o not in keep and o != sun:
            bpy.data.objects.remove(o)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for x in list(block):
            if x.users == 0:
                block.remove(x)
    print("ITEMS", {o.name: (sum(len(p.vertices) - 2 for p in o.data.polygons), [round(x, 3) for x in o.dimensions]) for o in its.objects}, flush=True)
    for o in list(q.objects) + list(its.objects):  # drop the .001 endings, now that the look objects are gone
        o.name = o.name.split(".")[0]
    json.dump({"linen": [n.split(".")[0] for n in linen], "tris": {n.split(".")[0]: t for n, t in tri.items()}}, open(os.path.join(work, "quest.json"), "w"), indent=1)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(work, "quest_built.blend"), compress=True)


# ================================================================ bake


def prepare_bake(light):
    """Only the sun (energy pi: a surface facing it gets 1) or only an even white sky."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    for c in bpy.data.collections:
        c.hide_render = False
    sun = bpy.data.objects["Sun"].data
    sun.color = (1, 1, 1)
    sun.energy = math.pi if light == "sun" else 0
    nt = sc.world.node_tree
    bg = nt.nodes["Background"]
    for l in list(bg.inputs[0].links):
        nt.links.remove(l)
    bg.inputs[0].default_value = (1, 1, 1, 1)
    bg.inputs[1].default_value = 0 if light == "sun" else 1
    sc.cycles.max_bounces = sc.cycles.diffuse_bounces = 2
    bpy.data.collections["ITEMS"].hide_render = True
    for o in bpy.data.collections["QUEST"].objects:
        soft = o.name in ("Rose Centifolia", "Peony", "Violet", "Meadow Daisies", "Grass")
        o.data.materials.clear()
        m = white("bake " + o.name, 0.46 if "Linen" in o.name or "Cloth" in o.name else (0.35 if soft else 0.0))
        if o.name in ("Meadow", "Grass", "Wood", "Deck"):  # darker surfaces give less light back
            for n in m.node_tree.nodes:
                if n.type.startswith("BSDF"):
                    n.inputs[0].default_value = (0.25, 0.25, 0.25, 1) if o.name in ("Meadow", "Grass") else (0.55, 0.55, 0.55, 1)
        o.data.materials.append(m)
        if soft:  # cut-out cards cast cut-out shadows
            t = m.node_tree
            tex, clear, mix = t.nodes.new("ShaderNodeTexImage"), t.nodes.new("ShaderNodeBsdfTransparent"), t.nodes.new("ShaderNodeMixShader")
            tex.image = bpy.data.images.load(os.path.join(work, "T_Blanche_Plants.png"), check_existing=True)
            uv = t.nodes.new("ShaderNodeUVMap")
            uv.uv_map = "UVMap"
            out = next(n for n in t.nodes if n.type == "OUTPUT_MATERIAL")
            body = out.inputs[0].links[0].from_socket
            t.links.new(uv.outputs[0], tex.inputs[0])
            # Clear only for light that passes by: a card's corners lie in its cut-out part and still have to be lit themselves.
            path, passing, solid = t.nodes.new("ShaderNodeLightPath"), t.nodes.new("ShaderNodeMath"), t.nodes.new("ShaderNodeMath")
            passing.operation, solid.operation = "MAXIMUM", "SUBTRACT"
            t.links.new(path.outputs["Is Shadow Ray"], passing.inputs[0])
            t.links.new(path.outputs["Is Diffuse Ray"], passing.inputs[1])
            solid.inputs[0].default_value = 1
            t.links.new(passing.outputs[0], solid.inputs[1])
            either = t.nodes.new("ShaderNodeMath")
            either.operation = "MAXIMUM"
            t.links.new(tex.outputs[1], either.inputs[0])
            t.links.new(solid.outputs[0], either.inputs[1])
            t.links.new(either.outputs[0], mix.inputs[0])
            t.links.new(clear.outputs[0], mix.inputs[1])
            t.links.new(body, mix.inputs[2])
            t.links.new(mix.outputs[0], out.inputs[0])
    return sc


def select(names):
    for o in bpy.context.scene.objects:
        o.select_set(o.name in names)
    bpy.context.view_layer.objects.active = bpy.data.objects[names[0]]


def bake_texture(sc, names, size, samples, layer, path):
    im = bpy.data.images.new("bake", size, size, float_buffer=True)
    im.colorspace_settings.name = "Non-Color"
    for n in names:
        o = bpy.data.objects[n]
        o.data.uv_layers.active = o.data.uv_layers[layer]
        t = o.data.materials[0].node_tree
        node = t.nodes.new("ShaderNodeTexImage")
        node.image = im
        t.nodes.active = node
    select(names)
    sc.cycles.samples = samples
    sc.render.bake.margin = 6
    bpy.ops.object.bake(type="COMBINED")
    a = np.empty(size * size * 4, np.float32)
    im.pixels.foreach_get(a)
    np.save(path, a.reshape(size, size, 4)[..., :3].mean(-1) / 0.8)


def stage_map(light):
    sc = prepare_bake(light)
    bpy.data.objects["Grass"].hide_render = True  # it hardly reaches the linen and costs most of the time
    names = json.load(open(os.path.join(work, "quest.json")))["linen"]
    bake_texture(sc, names, LIGHT, 6 if light == "sun" else 12, "Light", os.path.join(work, f"linen_{light}.npy"))


def stage_ground(light):
    sc = prepare_bake(light)
    for n in ("Grass", "Deck", "Meadow", "Meadow Daisies"):
        bpy.data.objects[n].hide_render = True
    n, s = 97, AREA / 2  # follows the deck (0) and the meadow beside it (-0.05)
    v = [(-s + AREA * i / (n - 1), -s + AREA * j / (n - 1)) for j in range(n) for i in range(n)]
    v = [(x, y, 0.0 if abs(x) < 2.7 and -2.3 < y < 2.8 else -0.045) for x, y in v]
    me = bpy.data.meshes.new("Receiver")
    me.from_pydata(v, [], [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(n - 1) for i in range(n - 1)])
    uv = me.uv_layers.new(name="Light")
    for li, lp in enumerate(me.loops):
        uv.data[li].uv = (v[lp.vertex_index][0] / AREA + 0.5, v[lp.vertex_index][1] / AREA + 0.5)
    me.materials.append(white("bake receiver", 0))
    bpy.data.collections["QUEST"].objects.link(bpy.data.objects.new("Receiver", me))
    bake_texture(sc, ["Receiver"], 2048 if light == "sun" else 1024, 6 if light == "sun" else 16, "Light", os.path.join(work, f"ground_{light}.npy"))


def stage_verts(light):
    sc = prepare_bake(light)
    done = set(json.load(open(os.path.join(work, "quest.json")))["linen"]) | {"Deck", "Meadow", "Grass"}
    names = [o.name for o in bpy.data.collections["QUEST"].objects if o.name not in done]
    bpy.data.objects["Grass"].hide_render = True
    for n in names:
        me = bpy.data.objects[n].data
        a = me.color_attributes.new("Bake", "FLOAT_COLOR", "POINT")
        me.color_attributes.active_color = a
        me.color_attributes.render_color_index = list(me.color_attributes).index(a)
    select(names)
    sc.cycles.samples = 48
    sc.render.bake.target = "VERTEX_COLORS"
    bpy.ops.object.bake(type="COMBINED")
    out = {}
    for n in names:
        d = bpy.data.objects[n].data.color_attributes["Bake"].data
        c = np.empty(len(d) * 4, np.float32)
        d.foreach_get("color", c)
        base = 0.55 if n == "Wood" else 0.8
        out[n] = c.reshape(-1, 4)[:, :3].mean(-1) / base
        print("LIGHT", light, n, "mean", out[n].mean().round(3), "max", out[n].max().round(2), flush=True)
    np.savez(os.path.join(work, f"verts_{light}.npz"), **out)


def stage_items():
    """How open each vertex of an ingredient is to the light around it, on its own, lying on a table."""
    sc = prepare_bake("sky")
    bpy.data.collections["QUEST"].hide_render, bpy.data.collections["ITEMS"].hide_render = True, False
    me = bpy.data.meshes.new("Table")
    me.from_pydata([(-1, -1, 0), (1, -1, 0), (1, 1, 0), (-1, 1, 0)], [], [(0, 1, 2, 3)])
    me.materials.append(white("table", 0))
    table = bpy.data.objects.new("Table", me)
    bpy.data.collections["ITEMS"].objects.link(table)
    sc.cycles.samples = 64
    sc.render.bake.target = "VERTEX_COLORS"
    out = {}
    items = [o for o in bpy.data.collections["ITEMS"].objects if o != table]
    for o in items:
        for x in items:
            x.hide_render = x != o
        o.data.materials.clear()
        o.data.materials.append(white("bake " + o.name, 0.2))
        a = o.data.color_attributes.new("Bake", "FLOAT_COLOR", "POINT")
        o.data.color_attributes.active_color = a
        select([o.name])
        bpy.ops.object.bake(type="COMBINED")
        c = np.empty(len(a.data) * 4, np.float32)
        o.data.color_attributes["Bake"].data.foreach_get("color", c)
        out[o.name] = c.reshape(-1, 4)[:, :3].mean(-1) / 0.8
        print("LIGHT", o.name, out[o.name].mean().round(3), out[o.name].max().round(2), flush=True)
    np.savez(os.path.join(work, "items.npz"), **out)


if stage == "build":
    build()
elif stage == "map":
    stage_map(args[2])
elif stage == "ground":
    stage_ground(args[2])
elif stage == "verts":
    stage_verts(args[2])
elif stage == "items":
    stage_items()
elif stage == "export":
    exec(compile(open(os.path.join(HERE, "quest_export.py"), encoding="utf8").read(), "quest_export.py", "exec"))
