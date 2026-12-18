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

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector, noise

ROOT = "/root/out"
ING = os.path.join(ROOT, "_unused_ing")
WORLD = os.path.join(ROOT, "Assets", "Perfume", "Models", "World")
VAL = os.path.join(ROOT, "_val")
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



# ---------------------------------------------------------------- Mojave world trees (rebuilt)
# Only the three world trees are generated here: Joshua tree (forked branches, dense leaf rosettes),
# creosote bush (dome of small leaflets on woody stems), and Utah juniper (replaces the cedar tree).
# Material names are unchanged for Joshua and creosote; the juniper reuses the cedar materials.

def spread(direction, az, amount):
    lateral = Vector((math.cos(az), math.sin(az), 0.0))
    return (direction.normalized() + lateral * amount).normalized()


def branch(parts, name, start, direction, length, radius, depth, r, az):
    """One woody segment, then two forked children until depth runs out. Returns the tip points."""
    end = start + direction.normalized() * length
    parts.append(tube(name, [tuple(start), tuple(end)], [radius, radius * 0.72], "Joshua_Bark", sides=7))
    if depth == 0:
        return [end]
    tips = []
    for k, sign in enumerate((1.0, -1.0)):
        child_az = az + (0.0 if k == 0 else math.pi) + r.uniform(-0.3, 0.3)
        child = spread(direction, child_az, r.uniform(0.45, 0.65))
        tips += branch(parts, f"{name}_{k}", end, child, length * 0.74, radius * 0.72, depth - 1, r, child_az)
    return tips


def rosette(name, tip, count, r):
    """Dagger leaves spreading in a shell around the branch tip, like a yucca head."""
    out = []
    for s in range(count):
        th = 2.39996 * s + r.uniform(-0.2, 0.2)
        ph = math.radians(20 + 105 * (s / count) ** 0.8 + r.uniform(-6, 6))
        d = Vector((math.cos(th) * math.sin(ph), math.sin(th) * math.sin(ph), math.cos(ph)))
        length = r.uniform(0.3, 0.44)
        lf = blade(f"{name}_K{s}", length, lambda t: 0.022 * (1 - t) ** 0.7 + 0.002, "Joshua_Leaf", segs=2, cols=1)
        lf.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
        lf.location = tip
        out.append(lf)
    return out


def joshua(name, detail):
    r = random.Random(7)
    parts = []
    trunk_top = Vector((0.1, 0.04, 2.3))
    parts.append(tube(name + "_Trunk", [(0, 0, 0), (0.02, 0.01, 0.9), (0.06, 0.03, 1.7), tuple(trunk_top)],
                      [0.23, 0.2, 0.17, 0.14], "Joshua_Bark", sides=8 if detail else 5))
    az = r.uniform(0, 6.28)
    tips = branch(parts, name + "_A", trunk_top, Vector((0, 0, 1)), 0.7, 0.12, 2, r, az)
    tips += branch(parts, name + "_S", Vector((0.05, 0.02, 1.5)), spread(Vector((0, 0, 1)), az + 2.5, 0.8), 0.85, 0.1, 1, r, az + 2.5)
    count = 46 if detail else 16
    for i, tip in enumerate(tips):
        parts += rosette(f"{name}_H{i}", tip, count, r)
    return join(name, parts)


j0 = joshua("JoshuaTree_LOD0", True)
j1 = joshua("JoshuaTree_LOD1", False)
export(os.path.join(WORLD, "World_JoshuaTree.fbx"), [j0, j1], "World_JoshuaTree")

# Creosote: a low dome of small leaflets on a few woody stems.
r = random.Random(11)
parts = []
for i in range(7):
    a = 2 * math.pi * i / 7 + r.uniform(-0.3, 0.3)
    tip = (0.3 * math.cos(a), 0.3 * math.sin(a), 0.4 + 0.15 * r.random())
    parts.append(tube(f"Creo_S{i}", [(0, 0, 0), (tip[0] * 0.5, tip[1] * 0.5, tip[2] * 0.5), tip], [0.012, 0.009, 0.005], "Creosote_Stem", sides=4))
for i in range(240):
    phi = math.acos(r.uniform(0.05, 1.0))
    th = r.uniform(0, 2 * math.pi)
    R = 0.16 + 0.2 * r.random()
    pos = (R * math.sin(phi) * math.cos(th) * 1.25, R * math.sin(phi) * math.sin(th) * 1.25, R * math.cos(phi) * 0.8 + 0.1)
    parts.append(ellipsoid(f"Creo_F{i}", (0.03, 0.03, 0.018), pos, "Creosote_Leaf", seg=5, rings=3, bumps=0.2, bump_scale=10))
creo = join("Creosote", parts)
export(os.path.join(WORLD, "World_Creosote.fbx"), [creo], "World_Creosote")

# Utah juniper: a short, multi-stemmed tree with rounded clumps of scale-leaf foliage.
r = random.Random(23)
parts = [tube("Juniper_Trunk", [(0, 0, 0), (0.03, 0.02, 1.0), (-0.02, 0.04, 1.8), (0.02, 0.02, 2.2)],
              [0.11, 0.08, 0.05, 0.03], "Cedar_Bark", sides=7)]
for k, (a, h) in enumerate([(0.3, 1.6), (2.4, 1.9), (4.2, 1.5)]):
    s = Vector((0.02, 0.03, h * 0.8))
    end = s + Vector((0.35 * math.cos(a), 0.35 * math.sin(a), 0.45))
    parts.append(tube(f"Juniper_B{k}", [tuple(s), tuple(end)], [0.045, 0.02], "Cedar_Bark", sides=6))
    for j in range(26):
        c = end + Vector((r.uniform(-0.4, 0.4), r.uniform(-0.4, 0.4), r.uniform(-0.12, 0.18)))
        rad = (r.uniform(0.12, 0.22), r.uniform(0.12, 0.22), r.uniform(0.05, 0.08))
        parts.append(ellipsoid(f"Juniper_F{k}_{j}", rad, tuple(c), "Cedar_Needles", seg=7, rings=5, bumps=0.25, bump_scale=5))
juniper = join("UtahJuniper", parts)
export(os.path.join(WORLD, "World_UtahJuniper.fbx"), [juniper], "World_UtahJuniper")
print("TREES_DONE", json.dumps(REPORT))
