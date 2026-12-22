"""Slims the kit's dead branches (Poly Haven, CC0) for the Mojave's ground (Phase 5.2).

  blender -b --python Tools/Blender/build_mojave_twigs.py -- Art/Incoming/mojave/models <sheet folder> <out folder>

Three pieces, each its own FBX (<name>_LOD0.._LOD2) at real size, lying flat, pivot at the foot: Twig_A..C.
Their photo goes into the free corner of the stones' texture sheet (T_FloraRocks_{Albedo,Normal}.png, read from the sheet
folder, written to the out folder), so they can be merged with the stones and cost no draw call. Bleached to the grey-tan
of dead desert wood, without the green. Also renders preview.png.
"""
import math
import sys
import bmesh
import bpy
import numpy as np
from mathutils import Vector

source, sheets, out = sys.argv[sys.argv.index("--") + 1:][:3]
# asset: (piece name, triangles at LOD0, 1, 2, corner of its 256 px tile in the 2048 sheet from the bottom left)
SETS = {"dry_branches_medium_01": ("Twig", (420, 140, 40), (1536, 1792))}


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


bpy.ops.wm.read_factory_settings(use_empty=True)
albedo, normal = pixels(f"{sheets}/T_FloraRocks_Albedo.png"), pixels(f"{sheets}/T_FloraRocks_Normal.png")
pieces = []
for asset, (name, budget, (x, y)) in SETS.items():
    def tile(kind):
        a = pixels(f"{source}/{asset}/textures/{asset}_{kind}_2k.jpg")
        return a.reshape(256, 8, 256, 8, 4).mean((1, 3))
    colour = tile("diff")[..., :3]
    grey = colour @ np.array([.2126, .7152, .0722], np.float32)
    grey = 0.62 + (grey - grey.mean()) * 1.1
    colour = grey[..., None] * np.array([1.0, 0.93, 0.83]) * (0.9 + 0.25 * (colour - grey[..., None]).clip(-.2, .2))
    albedo[y:y + 256, x:x + 256, :3] = colour * (0.55 + 0.45 * tile("arm")[..., :1])
    normal[y:y + 256, x:x + 256, :3] = tile("nor_gl")[..., :3]

    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=f"{source}/{asset}/{asset}.gltf")
    for n, high in enumerate(sorted((o for o in set(bpy.data.objects) - before if o.type == "MESH"), key=lambda o: o.name)):
        bpy.ops.object.select_all(action="DESELECT")
        high.select_set(True)
        bpy.context.view_layer.objects.active = high
        high.parent = None
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        # glTF splits the mesh at every UV seam; weld it first, or slimming opens cracks.
        mesh = bmesh.new()
        mesh.from_mesh(high.data)
        bmesh.ops.remove_doubles(mesh, verts=mesh.verts, dist=0.0002)
        mesh.to_mesh(high.data)
        mesh.free()
        for uv in high.data.uv_layers[0].data:
            u, v = uv.uv
            uv.uv = ((x + 2 + 252 * (u % 1.0 if u not in (0, 1) else u)) / 2048, (y + 2 + 252 * (v % 1.0 if v not in (0, 1) else v)) / 2048)
        corners = [high.matrix_world @ v.co for v in high.data.vertices]
        low, top = Vector([min(c[i] for c in corners) for i in range(3)]), Vector([max(c[i] for c in corners) for i in range(3)])
        for v, c in zip(high.data.vertices, corners):
            v.co = c - Vector(((low.x + top.x) / 2, (low.y + top.y) / 2, low.z))
        high.matrix_world.identity()
        count = sum(len(p.vertices) - 2 for p in high.data.polygons)
        root = bpy.data.objects.new(f"{name}_{'ABCD'[n]}", None)
        bpy.context.collection.objects.link(root)
        lods = []
        for lod, target in enumerate(budget):
            low_ = high.copy()
            low_.data = high.data.copy()
            low_.name = f"{root.name}_LOD{lod}"
            low_.parent = root
            bpy.context.collection.objects.link(low_)
            slim = low_.modifiers.new("slim", "DECIMATE")
            slim.ratio, slim.use_collapse_triangulate = min(1, target / count), True
            bpy.context.view_layer.objects.active = low_
            bpy.ops.object.modifier_apply(modifier="slim")
            low_.data.materials.clear()
            lods.append(low_)
        bpy.data.objects.remove(high)
        bpy.ops.object.select_all(action="DESELECT")
        for o in [root, *lods]:
            o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=f"{out}/{root.name}.fbx", use_selection=True, apply_unit_scale=True, axis_forward="-Z", axis_up="Y",
                                 mesh_smooth_type="FACE", path_mode="STRIP", bake_space_transform=True, use_tspace=True)
        print("TWIG", root.name, [len(o.data.polygons) for o in lods], [round(d, 2) for d in lods[0].dimensions], flush=True)
        pieces.append((root, lods))
write(albedo, f"{out}/T_FloraRocks_Albedo.png")
write(normal, f"{out}/T_FloraRocks_Normal.png")

# The preview: every piece at LOD0 on sand, the lighter ones behind it.
material = bpy.data.materials.new("wood")
material.use_nodes = True
nodes, links = material.node_tree.nodes, material.node_tree.links
for path, colour in ((f"{out}/T_FloraRocks_Albedo.png", True), (f"{out}/T_FloraRocks_Normal.png", False)):
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(path)
    if colour:
        links.new(texture.outputs[0], nodes["Principled BSDF"].inputs["Base Color"])
    else:
        texture.image.colorspace_settings.name = "Non-Color"
        bump = nodes.new("ShaderNodeNormalMap")
        links.new(texture.outputs[0], bump.inputs["Color"])
        links.new(bump.outputs[0], nodes["Principled BSDF"].inputs["Normal"])
nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.95
for i, (root, lods) in enumerate(pieces):
    root.location = ((i - 1) * 0.6, 0, 0)
    for lod, o in enumerate(lods):
        o.data.materials.append(material)
        o.location.y = 1.4 * lod
bpy.ops.mesh.primitive_plane_add(size=30)
ground = bpy.data.materials.new("sand")
ground.use_nodes = True
ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.35, 0.28, 0.19, 1)
bpy.context.object.data.materials.append(ground)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy, sun.rotation_euler = 3.5, (math.radians(50), 0, math.radians(35))
camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
camera.location, camera.rotation_euler, camera.data.lens = (0.1, -2.0, 3.3), (math.radians(42), 0, 0), 32
scene = bpy.context.scene
for o in (sun, camera):
    scene.collection.objects.link(o)
scene.world = bpy.data.worlds.new("sky")
scene.world.color = (0.35, 0.4, 0.5)
scene.camera, scene.render.engine = camera, "CYCLES"
scene.cycles.device, scene.cycles.samples = "CPU", 12
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = 1200, 800
scene.render.filepath = f"{out}/preview.png"
bpy.ops.render.render(write_still=True)
