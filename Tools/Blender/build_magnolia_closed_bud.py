"""Builds the closed magnolia bud the visitor sees at midday: nine smooth petals wrapped over each other (2026-12-23, Phase 6.5).

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/build_magnolia_closed_bud.py [-- preview.png]

The bud of build_magnolia_bud.py is the open flower's petals folded together; they cut through each other and look like
a cut stone. It stays as the closed pose the petals open from, hidden inside this one.
Reads  Assets/Perfume/Models/MojaveStillLife/StillLife_Magnolia_Bud.fbx (the flower's place and axis)
Writes Assets/Perfume/Models/MojaveStillLife/StillLife_Magnolia_BudPetals.fbx: same coordinates; the UVs lie on the petals'
place in the still-life atlas; the vertex colour (linear, grey) is how much of the sky each point sees between the petals.
Deterministic: no random.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DIR = os.path.join(ROOT, "Assets", "Perfume", "Models", "MojaveStillLife")
NAME = "StillLife_Magnolia_BudPetals"
# Where a petal lies in the atlas: across, and along from the base to the tip.
UV_ACROSS, UV_ALONG = (0.006, 0.182), (0.256, 0.494)
FOOT, HEIGHT, RADIUS = -0.0125, 0.073, 0.0236
ALONG, ACROSS = 18, 12
# The bud's outline: share of the height, share of the radius.
OUTLINE = [(0, 0.34), (0.06, 0.56), (0.15, 0.79), (0.27, 0.96), (0.38, 1.0), (0.5, 0.95), (0.62, 0.83), (0.74, 0.65), (0.85, 0.44), (0.94, 0.22), (1, 0.0)]
# Rings from outside in: how far up they reach, how close they lie, half their width in degrees, the first petal's direction, how far the tip
# leans out, how blunt the tip is (None: the three
# inner ones stay wide and close the bud at its point).
RINGS = [(0.78, 1.0, 84, 20, 0.0004, 2.6), (0.9, 0.95, 84, 80, 0.0002, 2.8), (1.0, 0.905, 74, 45, 0.0, None)]


def outline(s):
    s = min(max(s, 0.0), 1.0)
    i = next(k for k in range(1, len(OUTLINE)) if s <= OUTLINE[k][0])
    p = [OUTLINE[min(max(k, 0), len(OUTLINE) - 1)] for k in (i - 2, i - 1, i, i + 1)]
    t = (s - p[1][0]) / (p[2][0] - p[1][0])
    m1 = (p[2][1] - p[0][1]) / (p[2][0] - p[0][0]) * (p[2][0] - p[1][0])
    m2 = (p[3][1] - p[1][1]) / (p[3][0] - p[1][0]) * (p[2][0] - p[1][0])
    return (2 * t**3 - 3 * t**2 + 1) * p[1][1] + (t**3 - 2 * t**2 + t) * m1 + (3 * t**2 - 2 * t**3) * p[2][1] + (t**3 - t**2) * m2


def petal(ring, k):
    reach, close, wide, first, lean, blunt = RINGS[ring]
    points = []
    for i in range(ALONG + 1):
        # Rows closer together towards the tip, where the outline turns fastest.
        v = 1 - (1 - i / ALONG) ** 1.7
        # Broad from low down, rounding into the tip.
        width = wide * (0.72 + 0.28 * math.sin(min(v / 0.45, 1) * math.pi / 2)) * (math.sqrt(max(1 - max((v - 0.42) / 0.58, 0) ** blunt, 0.0)) if blunt else 1.0)
        for j in range(ACROSS + 1):
            u = 2 * j / ACROSS - 1
            # Towards its sides a petal ends lower, so the tip is a curve.
            s = reach * v
            # Each petal lies over its neighbour with one side and under the next with the other, and all turn a little to the tip.
            turn = math.radians(first + 120 * k + 26 * v + width * u)
            r = RADIUS * outline(s) * close * (1 + 0.022 * u)
            r += lean * max((v - 0.72) / 0.28, 0) ** 2 + 0.0004 * abs(u) ** 6 * (1 - v) - 0.0004 * math.exp(-(u / 0.12) ** 2) * math.sin(math.pi * v) * (1 - v)
            points.append((r * math.cos(turn), r * math.sin(turn), FOOT + HEIGHT * s))
    return points


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(DIR, "StillLife_Magnolia_Bud.fbx"))
old = next(o for o in bpy.context.scene.objects if o.type == "MESH")
places = [old.matrix_world @ v.co for v in old.data.vertices]
near = [[] for _ in places]
for e in old.data.edges:
    near[e.vertices[0]].append(e.vertices[1])
    near[e.vertices[1]].append(e.vertices[0])
seen, parts = set(), []
for i in range(len(places)):
    if i in seen:
        continue
    stack, part = [i], []
    seen.add(i)
    while stack:
        x = stack.pop()
        part.append(places[x])
        for y in near[x]:
            if y not in seen:
                seen.add(y)
                stack.append(y)
    parts.append(part)
cone = [p for part in parts if 60 <= len(part) < 91 for p in part]
petals = [p for part in parts if len(part) == 91 for p in part]
assert len(petals) == 18 * 91 and cone, "the folded bud is not as expected"
middle = sum(cone, Vector()) / len(cone)
axis = (sum(petals, Vector()) / len(petals) - middle).normalized()
stand = Matrix.Translation(middle) @ axis.to_track_quat("Z", "Y").to_matrix().to_4x4()
bpy.data.objects.remove(old, do_unlink=True)

verts, faces, uvs = [], [], []
for ring in range(len(RINGS)):
    for k in range(3):
        start = len(verts)
        verts += petal(ring, k)
        for i in range(ALONG + 1):
            for j in range(ACROSS + 1):
                uvs.append((UV_ACROSS[0] + (UV_ACROSS[1] - UV_ACROSS[0]) * j / ACROSS, UV_ALONG[0] + (UV_ALONG[1] - UV_ALONG[0]) * (1 - (1 - i / ALONG) ** 1.7)))
                if i < ALONG and j < ACROSS:
                    a = start + i * (ACROSS + 1) + j
                    faces.append((a, a + 1, a + ACROSS + 2, a + ACROSS + 1))

mesh = bpy.data.meshes.new(NAME)
mesh.from_pydata([stand @ Vector(v) for v in verts], [], faces)
mesh.polygons.foreach_set("use_smooth", [True] * len(faces))
layer = mesh.uv_layers.new(name="UVMap")
for loop in mesh.loops:
    layer.data[loop.index].uv = uvs[loop.vertex_index]
mesh.update()

# How much of the sky a point sees past the other petals: 64 directions around its normal, up to 2 cm.
tree = BVHTree.FromPolygons([v.co for v in mesh.vertices], [tuple(p.vertices) for p in mesh.polygons])
seen_sky = []
for v in mesh.vertices:
    out = (v.co - middle) - axis * (v.co - middle).dot(axis)
    n = v.normal if v.normal.dot(out + axis * 0.004) >= 0 else -v.normal
    basis = n.to_track_quat("Z", "Y")
    free = 0
    for i in range(64):
        z = math.sqrt((i + 0.5) / 64)
        a = i * 2.399963
        d = basis @ Vector((math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z))
        free += tree.ray_cast(v.co + n * 0.0002, d, 0.02)[0] is None
    seen_sky.append(free / 64)
colour = mesh.color_attributes.new(name="Sky", type="FLOAT_COLOR", domain="POINT")
for i, s in enumerate(seen_sky):
    colour.data[i].color = (s, s, s, 1)
print(f"BUD {len(verts)} vertices, {2 * len(faces)} triangles, sky {min(seen_sky):.2f} to {max(seen_sky):.2f}")

bud = bpy.data.objects.new(NAME, mesh)
bpy.context.scene.collection.objects.link(bud)
bpy.context.view_layer.objects.active = bud
bud.select_set(True)
preview = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else None
if preview is None:
    bpy.ops.export_scene.fbx(filepath=os.path.join(DIR, NAME + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")
else:
    # A quick look from two sides, lit like midday.
    material = bpy.data.materials.new("Look")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    sky = nodes.new("ShaderNodeVertexColor")
    sky.layer_name = "Sky"
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs[6].default_value, mix.inputs[7].default_value = (0.3, 0.27, 0.2, 1), (0.82, 0.79, 0.7, 1)
    links.new(sky.outputs[0], mix.inputs[0])
    links.new(mix.outputs[2], nodes["Principled BSDF"].inputs["Base Color"])
    mesh.materials.append(material)
    twin = bud.copy()
    scene = bpy.context.scene
    scene.collection.objects.link(twin)
    side = Vector((1, 0, 0))
    twin.matrix_world = Matrix.Translation(side * 0.06) @ Matrix.Translation(middle) @ Matrix.Rotation(math.radians(130), 4, axis) @ Matrix.Translation(-middle)
    world = scene.world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.6, 0.75, 1)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 2.2
    sun.rotation_euler = (0.6, 0.4, 0.3)
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    at = middle + axis * 0.02 + side * 0.03
    camera.location = at + Vector((0, -0.32, 0.18))
    camera.rotation_euler = (at - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = 85
    for o in (sun, camera):
        scene.collection.objects.link(o)
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = False
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 900, 700
    scene.render.filepath = preview
    bpy.ops.render.render(write_still=True)
