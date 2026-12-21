"""Splits the open midday magnolia into pieces that can open one after another (2026-12-21, petal split).

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/build_magnolia_petals.py

Reads Assets/Perfume/Models/MojaveStillLife/StillLife_Magnolia.fbx (one mesh, one material slot on the still-life atlas;
the same source as build_magnolia_bud.py) and writes, next to it:
  StillLife_Magnolia_Petal_1.fbx .. _9.fbx  the nine petals (each two thin shells), outer ring first (1-3), then the
                                            middle (4-6) and the inner ring (7-9); in a ring, round the flower's axis.
                                            Each petal's origin is at its base, the vertex nearest the axis, where it turns.
  StillLife_Magnolia_Stamens.fbx            the stamens round the cone (they grow out of the bud with the inner ring);
                                            origin at the cone's centre.
  StillLife_Magnolia_Centre.fbx             the cone and the small parts below it, where the flower sits on its stalk
                                            (they do not move); origin at the cone's centre.
  magnolia_petals.json                      the pieces: file, ring (0 outer .. 2 inner), order, the base, in Blender's metres.
Shapes are not changed (no decimation: 288 triangles a petal, 3094 in all, as the open flower). The pieces keep the
original's coordinates apart from their origin, so they line up with StillLife_Magnolia_Open.fbx. Their closed pose is
not stored here: the Unity builder fits it from StillLife_Magnolia_Bud.fbx (same vertices), so the bud stays the one
source of the closed shape. Deterministic: no random. Safe to run again: Blender writes a new time stamp and new ids into
every FBX, so a piece is written only when its geometry (digest in the JSON) differs from the last run or its file is gone.
"""
import hashlib
import json
import math
import os

import bmesh
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR = os.path.join(ROOT, "Assets", "Perfume", "Models", "MojaveStillLife")
SOURCE = os.path.join(DIR, "StillLife_Magnolia.fbx")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SOURCE)
src = next(o for o in bpy.context.scene.objects if o.type == "MESH")
bpy.context.view_layer.objects.active = src
src.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
for o in list(bpy.context.scene.objects):
    if o is not src:
        bpy.data.objects.remove(o, do_unlink=True)

bm = bmesh.new()
bm.from_mesh(src.data)
bm.verts.ensure_lookup_table()


def loose_parts(b):
    seen, parts = set(), []
    for v in b.verts:
        if v.index in seen:
            continue
        stack, comp = [v], []
        seen.add(v.index)
        while stack:
            x = stack.pop()
            comp.append(x.index)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen:
                    seen.add(y.index)
                    stack.append(y)
        parts.append(comp)
    return parts


def centroid(idx):
    s = Vector()
    for i in idx:
        s += bm.verts[i].co
    return s / len(idx)


# The same reading of the model as build_magnolia_bud.py: petal shells, the head, the cone, the small parts, the axis.
parts = loose_parts(bm)
petals = [p for p in parts if len(p) == 91]
centre = sum((centroid(p) for p in petals), Vector()) / len(petals)
head = [p for p in parts if min(bm.verts[i].co.z for i in p) > 0.075 and (centroid(p) - centre).length < 0.06]
cones = [p for p in head if 60 <= len(p) < 91]
smalls = [p for p in head if len(p) < 60]
assert len(petals) == 18 and len(cones) >= 1 and all(p in head for p in petals), "magnolia parts not as expected"
base = centroid(max(cones, key=len))
points = [centroid(p) for p in petals]
mid = sum(points, Vector()) / len(points)
cov = [[sum((q - mid)[a] * (q - mid)[b] for q in points) for b in range(3)] for a in range(3)]
trace = cov[0][0] + cov[1][1] + cov[2][2]
axis = Vector((0.1, 0.1, 1.0))
for _ in range(200):
    axis = Vector([trace * axis[a] - sum(cov[a][b] * axis[b] for b in range(3)) for a in range(3)]).normalized()
if axis.z < 0:
    axis = -axis


def radial(p):
    d = p - base
    return d - axis * d.dot(axis)


pairs, left = [], list(petals)
while left:
    a = left.pop(0)
    b = min(left, key=lambda q: (centroid(q) - centroid(a)).length)
    assert (centroid(b) - centroid(a)).length < 0.003, "petal shells do not pair"
    left.remove(b)
    pairs.append(a + b)

# Rings by length (outer petals are the longest and lie flattest); in a ring, by angle round the axis from one fixed
# direction, so the order is the same on every run.
ref = radial(centroid(sorted(pairs, key=lambda p: min(p))[0])).normalized()


def root_of(idx):
    return min((bm.verts[i].co.copy() for i in idx), key=lambda p: radial(p).length + 0.3 * abs((p - base).dot(axis)))


def length_of(idx):
    r = root_of(idx)
    return max((bm.verts[i].co - r).length for i in idx)


def angle_of(idx):
    r = radial(centroid(idx))
    return math.degrees(math.atan2(axis.dot(ref.cross(r)), ref.dot(r))) % 360.0


by_length = sorted(pairs, key=lambda p: (-round(length_of(p), 4), angle_of(p)))
rings = [sorted(by_length[k * 3:(k + 1) * 3], key=angle_of) for k in range(3)]
stamens = [p for p in smalls if (centroid(p) - base).dot(axis) >= -0.004]  # as the bud: these shrink into it
centre_parts = cones + [p for p in smalls if p not in stamens]
assert sum(len(p) for p in centre_parts + stamens) + sum(len(p) for p in pairs) == sum(len(p) for p in head)


def build(name, keep, origin):
    me = src.data.copy()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    b = bmesh.new()
    b.from_mesh(me)
    b.verts.ensure_lookup_table()
    keep_set = set(i for p in keep for i in p)
    bmesh.ops.delete(b, geom=[v for v in b.verts if v.index not in keep_set], context="VERTS")
    # The origin at the turning point: move the vertices, then the object, so nothing moves in the world.
    for v in b.verts:
        v.co -= origin
    b.to_mesh(me)
    b.free()
    me.update()
    obj.location = origin
    return obj


JSON = os.path.join(DIR, "magnolia_petals.json")
last = {}
if os.path.exists(JSON):
    with open(JSON) as f:
        last = {p["file"]: p.get("digest") for p in json.load(f)["pieces"]}
digests = {}


def digest(obj):
    me = obj.data
    h = hashlib.sha1()
    h.update(repr([tuple(round(c, 6) for c in obj.location)]).encode())
    h.update(repr([tuple(round(c, 6) for c in v.co) for v in me.vertices]).encode())
    h.update(repr([tuple(p.vertices) for p in me.polygons]).encode())
    if me.uv_layers:
        h.update(repr([tuple(round(c, 6) for c in d.uv) for d in me.uv_layers[0].data]).encode())
    return h.hexdigest()[:16]


def export(obj, file):
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    digests[file] = d = digest(obj)
    if last.get(file) == d and os.path.exists(os.path.join(DIR, file)):
        print(f"MAGNOLIA unchanged {file}: {len(obj.data.vertices)} vertices, {tris} triangles")
        return tris
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(DIR, file), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    print(f"MAGNOLIA wrote {file}: {len(obj.data.vertices)} vertices, {tris} triangles")
    return tris


pieces, total = [], 0
order = 0
for ring, members in enumerate(rings):
    for p in members:
        order += 1
        file = f"StillLife_Magnolia_Petal_{order}.fbx"
        root = root_of(p)
        total += export(build(f"Magnolia_Petal_{order}", [p], root), file)
        pieces.append({"file": file, "kind": "petal", "ring": ring, "order": order,
                       "base": [round(c, 5) for c in root], "angle": round(angle_of(p), 1),
                       "length_mm": round(length_of(p) * 1000, 1)})
total += export(build("Magnolia_Stamens", stamens, base), "StillLife_Magnolia_Stamens.fbx")
pieces.append({"file": "StillLife_Magnolia_Stamens.fbx", "kind": "stamens", "ring": 2, "base": [round(c, 5) for c in base]})
total += export(build("Magnolia_Centre", centre_parts, base), "StillLife_Magnolia_Centre.fbx")
pieces.append({"file": "StillLife_Magnolia_Centre.fbx", "kind": "centre", "ring": -1, "base": [round(c, 5) for c in base]})
print(f"MAGNOLIA petals: {len(pairs)} in rings of {[len(r) for r in rings]}, stamens {len(stamens)} parts, centre {len(centre_parts)} parts, {total} triangles")
for p in pieces:
    p["digest"] = digests[p["file"]]
with open(JSON, "w") as f:
    json.dump({"source": "StillLife_Magnolia.fbx", "axis": [round(c, 4) for c in axis], "pieces": pieces}, f, indent=2)
    f.write("\n")
bm.free()
