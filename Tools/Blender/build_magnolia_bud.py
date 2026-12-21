"""Splits the midday magnolia of the still life into three models, and closes its flower into a bud (2026-12-21).

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/build_magnolia_bud.py

Reads Assets/Perfume/Models/MojaveStillLife/StillLife_Magnolia.fbx (one mesh, one material slot on the still-life atlas)
and writes, next to it:
  StillLife_Magnolia_Stem.fbx  the branch and the five leaves (they do not change);
  StillLife_Magnolia_Open.fbx  the open flower head (petals, cone, stamens) exactly as it was;
  StillLife_Magnolia_Bud.fbx   the same head closed into a bud: each petal turns about its base towards the flower's axis,
                               the stamens shrink into the middle. Same vertices, same UVs, so the atlas still fits.
All three keep the original's coordinates, so they line up when placed at the magnolia's spot. Deterministic: no random.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR = os.path.join(ROOT, "Assets", "Perfume", "Models", "MojaveStillLife")
SOURCE = os.path.join(DIR, "StillLife_Magnolia.fbx")

# How the flower closes: petal tips lean this far from the axis (degrees), petals pulled towards the axis by this share.
BUD_LEAN = 3.0
BUD_PULL = 0.5
STAMEN_SHRINK = 0.45

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SOURCE)
src = next(o for o in bpy.context.scene.objects if o.type == "MESH")
# Work in Blender's world space (metres, Z up); the export below turns it back as the project's other models are turned.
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


parts = loose_parts(bm)
# The flower head: the parts high on the branch near the petals' middle; the stem: everything else (branch, leaves).
petals = [p for p in parts if len(p) == 91]
centre = sum((centroid(p) for p in petals), Vector()) / len(petals)
head, stem = [], []
for p in parts:
    zmin = min(bm.verts[i].co.z for i in p)
    (head if zmin > 0.075 and (centroid(p) - centre).length < 0.06 else stem).append(p)
cones = [p for p in head if 60 <= len(p) < 91]
stamens = [p for p in head if len(p) < 60]
print(f"MAGNOLIA parts {len(parts)}: head {len(head)} (petal shells {len(petals)}, cone {len(cones)}, small {len(stamens)}), stem {len(stem)}")
assert len(petals) == 18 and len(cones) >= 1 and all(p in head for p in petals), "magnolia parts not as expected"

# The flower's axis: the normal of the plane the petals spread in (the smallest direction of their centroids'
# covariance), pointing up, away from the tray. The cone is round enough that its own long direction is not reliable.
cone = max(cones, key=len)
base = centroid(cone)
points = [centroid(p) for p in petals]
mid = sum(points, Vector()) / len(points)
cov = [[sum((q - mid)[a] * (q - mid)[b] for q in points) for b in range(3)] for a in range(3)]
trace = cov[0][0] + cov[1][1] + cov[2][2]
axis = Vector((0.1, 0.1, 1.0))
for _ in range(200):
    # Power iteration on (trace * I - cov) finds cov's smallest direction.
    axis = Vector([trace * axis[a] - sum(cov[a][b] * axis[b] for b in range(3)) for a in range(3)]).normalized()
if axis.z < 0:
    axis = -axis
print(f"MAGNOLIA axis {tuple(round(c, 3) for c in axis)} cone centre {tuple(round(c, 4) for c in base)}")


def radial(p):
    d = p - base
    return d - axis * d.dot(axis)


# The two shells of a petal close together: pair them (same size, centroids within 3 mm), one transform for both.
pairs, left = [], list(petals)
while left:
    a = left.pop(0)
    b = min(left, key=lambda q: (centroid(q) - centroid(a)).length)
    assert (centroid(b) - centroid(a)).length < 0.003, "petal shells do not pair"
    left.remove(b)
    pairs.append((a, b))

bud = {}
for a, b in pairs:
    idx = a + b
    # The petal's base: its vertex nearest the axis; its direction: from there to its centroid.
    root = min((bm.verts[i].co.copy() for i in idx), key=lambda p: radial(p).length + 0.3 * abs((p - base).dot(axis)))
    out = centroid(idx) - root
    side = radial(centroid(idx))
    side = side.normalized() if side.length > 1e-6 else Vector((1, 0, 0))
    want = (axis * math.cos(math.radians(BUD_LEAN)) + side * math.sin(math.radians(BUD_LEAN))).normalized()
    turn = out.normalized().rotation_difference(want).to_matrix().to_4x4()
    # Turn about the base, then pull the whole petal a little towards the axis so the bud is tight.
    pull = -radial(root) * BUD_PULL
    m = Matrix.Translation(root + pull) @ turn @ Matrix.Translation(-root)
    for i in idx:
        bud[i] = m @ bm.verts[i].co
moved_small = 0
for p in stamens:
    # Only the stamens round the cone shrink into the bud; the small parts below it (where the flower sits on its
    # stalk) stay, or the bud would float above the stalk.
    if (centroid(p) - base).dot(axis) < -0.004:
        continue
    moved_small += 1
    for i in p:
        bud[i] = base + (bm.verts[i].co - base) * STAMEN_SHRINK
print(f"MAGNOLIA stamens drawn in: {moved_small} of {len(stamens)} small parts")


def build(name, keep, moved=None):
    me = src.data.copy()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    b = bmesh.new()
    b.from_mesh(me)
    b.verts.ensure_lookup_table()
    keep_set = set(i for p in keep for i in p)
    if moved:
        for i, co in moved.items():
            b.verts[i].co = co
    bmesh.ops.delete(b, geom=[v for v in b.verts if v.index not in keep_set], context="VERTS")
    b.to_mesh(me)
    b.free()
    me.update()
    return obj


def export(obj, file):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(DIR, file), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    print(f"MAGNOLIA wrote {file}: {len(obj.data.vertices)} vertices, {tris} triangles")


export(build("StillLife_Magnolia_Stem", stem), "StillLife_Magnolia_Stem.fbx")
export(build("StillLife_Magnolia_Open", head), "StillLife_Magnolia_Open.fbx")
export(build("StillLife_Magnolia_Bud", head, bud), "StillLife_Magnolia_Bud.fbx")
bm.free()
