"""Builds the Mojave Ghost ingredients and world plants as real-size low-poly FBX files.

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/build_mojave_assets.py
Writes FBX files and generated textures to Assets/Perfume/Models/Ingredients and Assets/Perfume/Models/World,
plus Docs/validation/asset_triangles.json. Metres, Z up in Blender (Y up in Unity), origin on the ground.
Materials are named slots; the Unity builder assigns URP materials by these names.
"""
import json
import math
import os
import random

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ING = os.path.join(ROOT, "Assets", "Perfume", "Models", "Ingredients")
WORLD = os.path.join(ROOT, "Assets", "Perfume", "Models", "World")
VAL = os.path.join(ROOT, "Docs", "validation")
for d in (ING, WORLD, VAL):
    os.makedirs(d, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
rng = random.Random(42)
REPORT = {}

# ---------------------------------------------------------------- helpers


def mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m


def to_object(bm, name, material_name, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    ob.data.materials.append(mat(material_name))
    return ob


def ellipsoid(name, r, loc=(0, 0, 0), material="Default", seg=16, rings=10, bumps=0.0, bump_scale=8.0, cut=None):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=rings, radius=1.0, calc_uvs=True)
    for v in bm.verts:
        n = noise.noise(v.co * bump_scale) * bumps if bumps else 0.0
        v.co = Vector((v.co.x * r[0], v.co.y * r[1], v.co.z * r[2])) * (1 + n)
    if cut is not None:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, 0, 0), plane_no=cut, clear_outer=True)
        edges = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
        bmesh.ops.holes_fill(bm, edges=edges, sides=0)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(loc))
    return to_object(bm, name, material)


def tube(name, points, radii, material, sides=6, cap=True):
    """A tapered tube along a polyline."""
    bm = bmesh.new()
    rings = []
    pts = [Vector(p) for p in points]
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        a = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
        u = t.cross(a).normalized()
        v = t.cross(u).normalized()
        ring = [bm.verts.new(p + (u * math.cos(2 * math.pi * k / sides) + v * math.sin(2 * math.pi * k / sides)) * radii[i]) for k in range(sides)]
        rings.append(ring)
    for i in range(len(rings) - 1):
        for k in range(sides):
            bm.faces.new((rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]))
    if cap:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return to_object(bm, name, material)


def blade(name, length, width_fn, material, segs=6, cols=2, bend=0.0, cup=0.0, twist=0.0):
    """A flat leaf or petal in the XZ plane growing along +Z, width_fn(t) gives half width, bend curls it."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new()
    grid = []
    for i in range(segs + 1):
        t = i / segs
        hw = width_fn(t)
        row = []
        for j in range(cols + 1):
            s = -1 + 2 * j / cols
            x = s * hw
            z = t * length
            y = (s * s) * cup * hw + (t * t) * bend * length
            ang = twist * t
            x, y = x * math.cos(ang) - y * math.sin(ang), x * math.sin(ang) + y * math.cos(ang)
            row.append((bm.verts.new((x, y, z)), (j / cols, t)))
        grid.append(row)
    for i in range(segs):
        for j in range(cols):
            vs = [grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]]
            try:
                f = bm.faces.new([v for v, _ in vs])
            except ValueError:
                continue
            for loop, (_, c) in zip(f.loops, vs):
                loop[uv].uv = c
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    return to_object(bm, name, material)


def place(ob, loc=(0, 0, 0), rot=(0, 0, 0), scale=1.0):
    ob.location = loc
    ob.rotation_euler = rot
    ob.scale = (scale, scale, scale) if isinstance(scale, (int, float)) else scale
    return ob


def join(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return ob


def tris(objs):
    return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)


def export(path, objs, label):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        for c in o.children_recursive:
            c.select_set(True)
    allobjs = [o for o in bpy.context.selected_objects]
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"},
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    REPORT[label] = tris([o for o in allobjs if o.type == "MESH"])
    for o in allobjs:
        bpy.data.objects.remove(o, do_unlink=True)


def texture(path, size, fn):
    """Writes an RGBA PNG from fn(u, v) arrays (numpy, values 0..1, sRGB)."""
    v, u = np.mgrid[0:size, 0:size] / (size - 1.0)
    rgba = fn(u, v)
    img = bpy.data.images.new(os.path.basename(path), size, size, alpha=True)
    img.colorspace_settings.name = "sRGB"
    img.pixels = np.clip(rgba, 0, 1).astype(np.float32).ravel()
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()


# ---------------------------------------------------------------- textures

def ghost_petal(u, v):
    # Translucent cream (#F5EFCF) with pink-purple dots towards the base (v near 0).
    r, g, b = 0xF5 / 255, 0xEF / 255, 0xCF / 255
    rgba = np.stack([np.full_like(u, r), np.full_like(u, g), np.full_like(u, b), np.full_like(u, 0.72)], axis=-1)
    rs = np.random.RandomState(3)
    for _ in range(26):
        cu, cv, rad = rs.uniform(0.25, 0.75), rs.uniform(0.04, 0.45), rs.uniform(0.012, 0.025)
        d = np.sqrt((u - cu) ** 2 + (v - cv) ** 2)
        m = np.clip(1 - d / rad, 0, 1) ** 0.6
        rgba[..., 0] = rgba[..., 0] * (1 - m) + 0.70 * m
        rgba[..., 1] = rgba[..., 1] * (1 - m) + 0.35 * m
        rgba[..., 2] = rgba[..., 2] * (1 - m) + 0.62 * m
        rgba[..., 3] = np.maximum(rgba[..., 3], m * 0.95)
    return rgba


def ghost_petal_lower(u, v):
    rgba = ghost_petal(u, v)
    d = np.sqrt(((u - 0.5) / 0.22) ** 2 + ((v - 0.32) / 0.16) ** 2)
    m = np.clip(1 - d, 0, 1) ** 0.5
    rgba[..., 0] = rgba[..., 0] * (1 - m) + 0.55 * m
    rgba[..., 1] = rgba[..., 1] * (1 - m) + 0.12 * m
    rgba[..., 2] = rgba[..., 2] * (1 - m) + 0.30 * m
    rgba[..., 3] = np.maximum(rgba[..., 3], m)
    return rgba


def cedar_end(u, v):
    # Reddish-tan heartwood (#B7774A) with growth rings around an off-centre pith.
    d = np.sqrt((u - 0.18) ** 2 + (v - 0.15) ** 2) * 34
    ring = 0.5 + 0.5 * np.sin(d + 0.4 * np.sin(u * 9 + v * 7))
    base = np.array([0xB7, 0x77, 0x4A]) / 255
    k = 0.82 + 0.18 * ring
    return np.stack([base[0] * k, base[1] * k, base[2] * k, np.ones_like(u)], axis=-1)


def bark(u, v):
    rs = np.random.RandomState(5)
    n = rs.rand(64, 64)
    big = np.kron(n, np.ones((u.shape[0] // 64, u.shape[1] // 64)))
    streak = 0.5 + 0.5 * np.sin(u * 60 + big * 3)
    k = 0.55 + 0.25 * streak + 0.2 * big
    base = np.array([0x6E, 0x63, 0x58]) / 255
    return np.stack([base[0] * k, base[1] * k, base[2] * k, np.ones_like(u)], axis=-1)


texture(os.path.join(WORLD, "T_GhostPetal.png"), 256, ghost_petal)
texture(os.path.join(WORLD, "T_GhostPetalLower.png"), 256, ghost_petal_lower)
texture(os.path.join(ING, "T_CedarEnd.png"), 256, cedar_end)
texture(os.path.join(ING, "T_Bark.png"), 256, bark)

# ---------------------------------------------------------------- 1. Jamaican nesberry (sapodilla): one whole, one half

def nesberry_whole(name, loc=(0, 0, 0), rot=0.0):
    skin = ellipsoid(name + "_Skin", (0.035, 0.03, 0.03), (0, 0, 0.03), "Nesberry_Skin", seg=18, rings=12, bumps=0.035, bump_scale=60)
    # Stem scar: a flat dark disc on the fruit's end (built in place, no object rotation).
    scar = ellipsoid(name + "_Scar", (0.0015, 0.005, 0.005), (0.0345, 0, 0.03), "Nesberry_Scar", seg=8, rings=4)
    ob = join(name, [skin, scar])
    place(ob, loc, (0, 0, rot))
    return ob


whole = nesberry_whole("Nesberry_Whole", (-0.045, 0, 0))
half_skin = ellipsoid("Half_Skin", (0.035, 0.03, 0.03), (0, 0, 0), "Nesberry_Skin", seg=18, rings=12, bumps=0.035, bump_scale=60, cut=(0, 0, 1))
# The cut face (filled by holes_fill) gets the flesh material: split it off by facing up.
half_skin.data.materials.append(mat("Nesberry_Flesh"))
for p in half_skin.data.polygons:
    if p.normal.z > 0.95 and p.center.z > -0.001:
        p.material_index = 1
centre = ellipsoid("Half_Centre", (0.006, 0.005, 0.0008), (0, 0, 0.0004), "Nesberry_Centre", seg=10, rings=4)
seeds = [ellipsoid(f"Seed{i}", (0.009, 0.0045, 0.0018), (0.013 * math.cos(a), 0.012 * math.sin(a), 0.0012), "Nesberry_Seed", seg=10, rings=6)
         for i, a in enumerate((0.3, 2.4, 4.4))]
for s, a in zip(seeds, (0.3, 2.4, 4.4)):
    s.rotation_euler = (0, 0, a)
half = join("Nesberry_Half", [half_skin, centre] + seeds)
# Lie the half cut-face-up slightly tilted towards the viewer, resting on the coaster.
half.rotation_euler = (math.radians(-18), 0, 0)
half.location = (0.04, 0.0, 0.026)
export(os.path.join(ING, "Ingredient_Nesberry.fbx"), [whole, half], "Ingredient_Nesberry")

# ---------------------------------------------------------------- 2. Violet bunch

def violet_flower(name, loc, facing, scale=1.0):
    parts = []
    for k in range(5):
        a = 2 * math.pi * k / 5
        pet = blade(f"{name}_P{k}", 0.011 * scale, lambda t: 0.0055 * scale * math.sin(math.pi * min(1, t * 1.15)) + 0.0008, "Violet_Petal", segs=4, cols=2, cup=0.15)
        pet.rotation_euler = (math.radians(70), 0, a)
        parts.append(pet)
    throat = ellipsoid(name + "_Throat", (0.0025 * scale, 0.0025 * scale, 0.0015 * scale), (0, 0, 0.001), "Violet_Throat", seg=8, rings=4)
    parts.append(throat)
    fl = join(name, parts)
    fl.rotation_euler = facing
    fl.location = loc
    return fl


def heart_leaf(name, size, material):
    return blade(name, size, lambda t: size * 0.55 * (math.sin(math.pi * t) ** 0.8) * (1.15 - t * 0.6) + (0.25 * size if t < 0.08 else 0), material, segs=6, cols=2, bend=0.12, cup=0.12)


def violet_bunch(name, flowers=6, leaves=4, tied=True, spread=1.0):
    parts = []
    base = Vector((0, 0, 0.004))
    for i in range(flowers):
        a = 2 * math.pi * i / flowers + rng.uniform(-0.2, 0.2)
        tip = Vector((0.04 * spread * math.cos(a) * 0.3 + 0.06, 0.02 * spread * math.sin(a), 0.004 + 0.012 * spread))
        mid = base.lerp(tip, 0.5) + Vector((0, 0, 0.008))
        parts.append(tube(f"{name}_S{i}", [base + Vector((0, 0.002 * math.sin(a), 0)), mid, tip], [0.0011, 0.0009, 0.0007], "Violet_Stem", sides=5, cap=False))
        parts.append(violet_flower(f"{name}_F{i}", tip + Vector((0.004, 0, 0.002)), (0, math.radians(-70 + rng.uniform(-15, 15)), a * 0.3)))
    for i in range(leaves):
        lf = heart_leaf(f"{name}_L{i}", 0.03 + 0.02 * (i % 2), "Violet_Leaf")
        lf.rotation_euler = (math.radians(80), 0, math.radians(-60 + 40 * i))
        lf.location = (0.012, 0.003 * (i - 1.5), 0.004)
        parts.append(lf)
    if tied:
        parts.append(tube(name + "_Thread", [(0.012, -0.004, 0.006), (0.012, 0.0, 0.0085), (0.012, 0.004, 0.006), (0.012, 0.0, 0.0035), (0.012, -0.004, 0.006)],
                          [0.0006] * 5, "Violet_Thread", sides=4, cap=False))
    return join(name, parts)


vb = violet_bunch("Ingredient_Violet")
vb.location = (-0.03, 0, 0)
export(os.path.join(ING, "Ingredient_Violet.fbx"), [vb], "Ingredient_Violet")

# ---------------------------------------------------------------- 3. Magnolia bloom

def magnolia_bloom(name, diameter=0.12):
    parts = []
    n = 8
    for i in range(n):
        a = 2 * math.pi * i / n
        inner = i % 2 == 0
        length = diameter * (0.42 if inner else 0.5)
        pet = blade(f"{name}_P{i}", length, lambda t, L=length: L * 0.33 * math.sin(math.pi * min(1, 0.15 + t * 0.9)) + 0.004,
                    "Magnolia_Petal", segs=6, cols=2, bend=-0.25 if inner else -0.45, cup=0.5)
        pet.rotation_euler = (math.radians(35 if inner else 62), 0, a + (0.4 if inner else 0))
        parts.append(pet)
        # A faint pink blush at the base of each petal.
        bl = blade(f"{name}_B{i}", length * 0.25, lambda t, L=length: L * 0.2 * math.sin(math.pi * min(1, 0.2 + t)) + 0.003, "Magnolia_Blush", segs=2, cols=2, cup=0.5)
        bl.rotation_euler = pet.rotation_euler
        bl.location = (0, 0, -0.0005)
        parts.append(bl)
    cone = ellipsoid(name + "_Cone", (0.008, 0.008, 0.018), (0, 0, 0.012), "Magnolia_Cone", seg=10, rings=6, bumps=0.08, bump_scale=300)
    parts.append(cone)
    for k in range(10):
        a = 2 * math.pi * k / 10
        parts.append(tube(f"{name}_St{k}", [(0.006 * math.cos(a), 0.006 * math.sin(a), 0.004), (0.011 * math.cos(a), 0.011 * math.sin(a), 0.008)],
                          [0.0009, 0.0006], "Magnolia_Stamen", sides=4))
    return join(name, parts)


bloom = magnolia_bloom("Ingredient_Magnolia_Bloom")
bloom.location = (0, 0, 0.012)
leaves = []
for i, a in enumerate((-0.6, 2.4)):
    lf = blade(f"MagLeaf{i}", 0.1, lambda t: 0.024 * math.sin(math.pi * t) ** 0.7, "Magnolia_Leaf", segs=6, cols=2, bend=0.05, cup=0.1)
    lf.rotation_euler = (math.radians(86), 0, a)
    lf.location = (0, 0, 0.004)
    leaves.append(lf)
mag = join("Ingredient_Magnolia", [bloom] + leaves)
export(os.path.join(ING, "Ingredient_Magnolia.fbx"), [mag], "Ingredient_Magnolia")

# ---------------------------------------------------------------- 4. Cedarwood block with bark strip and shavings

bm = bmesh.new()
bmesh.ops.create_cube(bm, size=1.0, calc_uvs=True)
bmesh.ops.scale(bm, vec=(0.08, 0.05, 0.04), verts=bm.verts)
bmesh.ops.translate(bm, vec=(0, 0, 0.02), verts=bm.verts)
bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.0015, segments=1, affect="EDGES")
block = to_object(bm, "CedarBlock", "Cedar_Side", smooth=False)
block.data.materials.append(mat("Cedar_End"))
block.data.materials.append(mat("Cedar_Bark"))
for p in block.data.polygons:
    if abs(p.normal.x) > 0.9:
        p.material_index = 1      # end grain with rings
    elif p.normal.y > 0.9:
        p.material_index = 2      # bark strip on one side
shavings = []
for i in range(3):
    pts, rads = [], []
    for k in range(14):
        t = k / 13
        ang = t * math.pi * 1.6
        pts.append((0.06 + 0.012 * i + 0.008 * math.cos(ang), -0.03 + 0.02 * i, 0.008 + 0.008 * math.sin(ang) + 0.002))
        rads.append(0.0006)
    sh = blade(f"Shaving{i}", 0.04, lambda t: 0.006, "Cedar_Side", segs=10, cols=1, bend=-0.6, twist=1.2)
    sh.rotation_euler = (math.radians(90), 0, math.radians(20 + 50 * i))
    sh.location = (0.065 + 0.008 * i, -0.025 + 0.022 * i, 0.003)
    shavings.append(sh)
cedar = join("Ingredient_Cedar", [block] + shavings)
cedar.location = (-0.015, 0, 0)
export(os.path.join(ING, "Ingredient_Cedar.fbx"), [cedar], "Ingredient_Cedar")

# ---------------------------------------------------------------- World: ghost flower plant (flower heads separate, for the bloom animation)

def ghost_plant(name, height):
    parts = []
    stem = tube(name + "_Stem", [(0, 0, 0), (0.004, 0, height * 0.5), (0, 0.003, height)], [0.0025, 0.002, 0.0015], "Ghost_Stem", sides=5)
    parts.append(stem)
    for i in range(6):
        z = height * (0.08 + 0.13 * i)
        lf = blade(f"{name}_L{i}", 0.045, lambda t: 0.006 * math.sin(math.pi * t) ** 0.6 + 0.0005, "Ghost_Leaf", segs=4, cols=2, bend=0.25, cup=0.2)
        lf.rotation_euler = (math.radians(55), 0, i * 2.4)
        lf.location = (0, 0, z)
        parts.append(lf)
    body = join(name, parts)
    heads = []
    for k in range(3):
        head_parts = []
        for p in range(5):
            lower = p == 0
            pet = blade(f"{name}_H{k}P{p}", 0.02, lambda t: 0.009 * math.sin(math.pi * min(1, 0.2 + t)) + 0.002,
                        "Ghost_PetalLower" if lower else "Ghost_Petal", segs=4, cols=2, cup=0.35, bend=-0.15)
            pet.rotation_euler = (math.radians(58), 0, 2 * math.pi * p / 5)
            head_parts.append(pet)
        for st in range(2):
            head_parts.append(tube(f"{name}_H{k}S{st}", [(0.002 * (st * 2 - 1), 0, 0.001), (0.003 * (st * 2 - 1), 0.002, 0.009)], [0.0006, 0.0005], "Ghost_Stamen", sides=4))
        head = join(f"Flower_{k}", head_parts)
        z = height * (0.7 + 0.13 * k)
        head.location = (0.012 * math.cos(k * 2.2), 0.012 * math.sin(k * 2.2), z)
        head.rotation_euler = (math.radians(35), 0, k * 2.2)
        head.parent = body
        heads.append(head)
    return body


gp = ghost_plant("GhostFlower", 0.28)
export(os.path.join(WORLD, "World_GhostFlower.fbx"), [gp], "World_GhostFlower")

# ---------------------------------------------------------------- World: Joshua tree with two LODs (Unity builds the LOD group from _LOD0/_LOD1)

def joshua(name, detail):
    parts = []
    sides = 8 if detail else 5
    trunk = tube(name + "_Trunk", [(0, 0, 0), (0.05, 0, 1.6), (0.1, 0.05, 2.6)], [0.22, 0.17, 0.13], "Joshua_Bark", sides=sides)
    parts.append(trunk)
    tips = []
    r = random.Random(7)
    for b in range(5):
        a = b * 1.3
        start = Vector((0.1, 0.05, 2.4 + 0.1 * b))
        mid = start + Vector((0.7 * math.cos(a), 0.7 * math.sin(a), 0.6 + 0.2 * r.random()))
        tip = mid + Vector((0.25 * math.cos(a + 0.4), 0.25 * math.sin(a + 0.4), 0.7 + 0.3 * r.random()))
        parts.append(tube(f"{name}_B{b}", [start, mid, tip], [0.11, 0.08, 0.06], "Joshua_Bark", sides=sides))
        tips.append(tip)
    for i, tip in enumerate(tips):
        # Dense spiky pom-pom of dagger leaves at each branch tip.
        spikes = 34 if detail else 12
        for s in range(spikes):
            th = 2.39996 * s
            ph = math.radians(5 + 110 * s / spikes)
            d = Vector((math.cos(th) * math.sin(ph), math.sin(th) * math.sin(ph), math.cos(ph)))
            lf = blade(f"{name}_K{i}_{s}", 0.42, lambda t: 0.028 * (1 - t), "Joshua_Leaf", segs=2 if detail else 1, cols=1)
            lf.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
            lf.location = tip
            parts.append(lf)
    return join(name, parts)


j0 = joshua("JoshuaTree_LOD0", True)
j1 = joshua("JoshuaTree_LOD1", False)
export(os.path.join(WORLD, "World_JoshuaTree.fbx"), [j0, j1], "World_JoshuaTree")

# ---------------------------------------------------------------- World: creosote bush, small cedar tree, sandalwood log, ambrette pods

parts = []
r = random.Random(11)
for i in range(9):
    a = 2 * math.pi * i / 9 + r.uniform(-0.3, 0.3)
    tip = (0.35 * math.cos(a), 0.35 * math.sin(a), 0.6 + 0.3 * r.random())
    parts.append(tube(f"Creo_S{i}", [(0, 0, 0), (tip[0] * 0.5, tip[1] * 0.5, tip[2] * 0.5), tip], [0.012, 0.009, 0.005], "Creosote_Stem", sides=4))
    for k in range(3):
        c = Vector(tip) * (0.55 + 0.2 * k)
        parts.append(ellipsoid(f"Creo_F{i}_{k}", (0.11, 0.11, 0.08), tuple(c), "Creosote_Leaf", seg=7, rings=5, bumps=0.25, bump_scale=6))
creo = join("Creosote", parts)
export(os.path.join(WORLD, "World_Creosote.fbx"), [creo], "World_Creosote")

parts = [tube("Cedar_Trunk", [(0, 0, 0), (0, 0, 2.2)], [0.09, 0.05], "Cedar_Bark", sides=6)]
for t in range(5):
    bmc = bmesh.new()
    bmesh.ops.create_cone(bmc, cap_ends=True, segments=8, radius1=0.9 - 0.15 * t, radius2=0.05, depth=0.9)
    bmesh.ops.translate(bmc, vec=(0, 0, 0.9 + 0.4 * t), verts=bmc.verts)
    for v in bmc.verts:
        v.co += Vector((noise.noise(v.co * 3) * 0.06, noise.noise(v.co * 3 + Vector((5, 5, 5))) * 0.06, 0))
    parts.append(to_object(bmc, f"Cedar_T{t}", "Cedar_Needles", smooth=False))
cedar_tree = join("CedarTree", parts)
export(os.path.join(WORLD, "World_CedarTree.fbx"), [cedar_tree], "World_CedarTree")

log_parts = [tube("Sandal_Log", [(-0.45, 0, 0.09), (0.45, 0.02, 0.085)], [0.09, 0.08], "Sandal_Wood", sides=10)]
log_parts[0].data.materials.append(mat("Sandal_End"))
for p in log_parts[0].data.polygons:
    if abs(p.normal.x) > 0.9:
        p.material_index = 1
sandal = join("SandalwoodLog", log_parts)
export(os.path.join(WORLD, "World_SandalwoodLog.fbx"), [sandal], "World_SandalwoodLog")

logs = []
for i in range(3):
    lg = tube(f"CedarLog{i}", [(-0.4, 0, 0.07), (0.4, 0, 0.07)], [0.07, 0.065], "Cedar_LogBark", sides=8)
    lg.data.materials.append(mat("Cedar_End"))
    for p in lg.data.polygons:
        if abs(p.normal.x) > 0.9:
            p.material_index = 1
    lg.location = (0, 0.15 * i - 0.15, 0.12 if i == 1 else 0)
    lg.rotation_euler = (0, 0, 0.1 * i)
    logs.append(lg)
cedar_logs = join("CedarLogs", logs)
export(os.path.join(WORLD, "World_CedarLogs.fbx"), [cedar_logs], "World_CedarLogs")

parts = []
for i in range(4):
    a = i * 1.6
    tip = (0.05 * math.cos(a), 0.05 * math.sin(a), 0.35 + 0.08 * i)
    parts.append(tube(f"Amb_S{i}", [(0, 0, 0), tip], [0.003, 0.002], "Ambrette_Stem", sides=4))
    for k in range(3):
        parts.append(ellipsoid(f"Amb_P{i}_{k}", (0.008, 0.008, 0.014), (tip[0], tip[1], tip[2] - 0.03 * k), "Ambrette_Pod", seg=8, rings=5, bumps=0.1, bump_scale=200))
amb = join("AmbrettePods", parts)
export(os.path.join(WORLD, "World_AmbrettePods.fbx"), [amb], "World_AmbrettePods")

# Magnolia branch and violet cluster reuse the ingredient builders.
branch = tube("Mag_Branch", [(0, 0, 0), (0.25, 0.05, 0.25), (0.45, 0.0, 0.42)], [0.015, 0.011, 0.007], "Magnolia_Branch", sides=6)
b1 = magnolia_bloom("Mag_B1", 0.12)
b1.location = (0.45, 0, 0.44)
b2 = magnolia_bloom("Mag_B2", 0.1)
b2.location = (0.25, 0.05, 0.27)
b2.rotation_euler = (0.5, 0, 1)
mbranch = join("MagnoliaBranch", [branch, b1, b2])
export(os.path.join(WORLD, "World_MagnoliaBranch.fbx"), [mbranch], "World_MagnoliaBranch")

vc = violet_bunch("VioletCluster", flowers=7, leaves=5, tied=False, spread=1.4)
export(os.path.join(WORLD, "World_VioletCluster.fbx"), [vc], "World_VioletCluster")

json.dump(REPORT, open(os.path.join(VAL, "asset_triangles.json"), "w"), indent=2)
print("TRIANGLES", json.dumps(REPORT))
