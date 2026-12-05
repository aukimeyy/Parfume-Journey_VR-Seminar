"""Builds the Byredo Mojave Ghost EDP 100 ml bottle (classic: glossy black dome cap) for the VR study.

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/build_mojave_ghost_bottle.py
Needs: Docs/validation/trace.json (Tools/Blender/trace_reference.py) and Assets/Perfume/Fonts/Jost-Variable.ttf.
Writes:
  Assets/Perfume/Models/MojaveGhost/MojaveGhost.fbx   GlassBody, Liquid, Collar, Sprayer, Cap, Label
  Assets/Perfume/Models/MojaveGhost/MG_Label.png      2048 px across the wrapped label width
  Docs/validation/bottle_front.png, bottle_side.png, bottle_overlay.png, bottle_validation.json

Units are metres (1 Blender unit = 1 m), origin at the base centre, Z up in Blender (Y up in Unity).
Outline sizes come from the photo trace; wall thickness, edge radii and the sprayer follow the brief.
"""
import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_MODEL = os.path.join(ROOT, "Assets", "Perfume", "Models", "MojaveGhost")
OUT_VAL = os.path.join(ROOT, "Docs", "validation")
PHOTO = os.path.join(ROOT, "Assets", "Perfume", "Reference~", "MojaveGhost", "front.jpg")
FONT = os.path.join(ROOT, "Assets", "Perfume", "Fonts", "Jost-Variable.ttf")
os.makedirs(OUT_MODEL, exist_ok=True)
os.makedirs(OUT_VAL, exist_ok=True)

trace = json.load(open(os.path.join(OUT_VAL, "trace.json")))
T = trace["mm"]
MM = 0.001

# ---------------------------------------------------------------- dimensions (mm)
BODY_R = T["body_diameter"] / 2          # 30.35
BODY_H = T["body_height"]                # 56.0
GAP = T["collar_gap"]                    # 1.7
CAP_R = T["cap_diameter"] / 2            # 19.0
CAP_H = T["cap_height"]                  # 32.6
CAP_STRAIGHT = T["cap_straight"]         # 15.5
CAP_DOME = CAP_H - CAP_STRAIGHT          # 17.1
COLLAR_R = T["collar_width"] / 2         # 15.6
LABEL_ARC = T["label_arc_width"]         # 66.7
LABEL_H = T["label_height"]              # 39.9
LABEL_BOTTOM = T["label_bottom_above_glass_bottom"]  # 8.4
LINES = T["lines"]                       # cap height, arc width, top offset per line
BASE_T, WALL_T, SHOULDER_T = 5.0, 2.5, 3.5
TOP_EDGE_R, BOTTOM_EDGE_R = 2.0, 2.5
NECK_R, NECK_IN_R = 7.5, 5.5
CAP_BASE = BODY_H + GAP
FILL_BELOW_TOP = 4.5


def arc(cx, cy, r, a0, a1, n):
    """Points on a quarter arc (degrees, 0 = +r direction, 90 = +y)."""
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def lathe(name, profile, segments, closed_top=True):
    """Revolves (radius, height) mm points around Z. Points on the axis close the shape."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new()
    lengths = [0.0]
    for a, b in zip(profile[:-1], profile[1:]):
        lengths.append(lengths[-1] + math.dist(a, b))
    total = lengths[-1] or 1.0
    rings = []
    for (r, z) in profile:
        ring = []
        for j in range(segments):
            ang = 2 * math.pi * j / segments
            ring.append(bm.verts.new((r * math.cos(ang) * MM, r * math.sin(ang) * MM, z * MM)))
        rings.append(ring)
    for i in range(len(profile) - 1):
        for j in range(segments):
            a, b = rings[i][j], rings[i][(j + 1) % segments]
            c, d = rings[i + 1][(j + 1) % segments], rings[i + 1][j]
            if profile[i][0] == 0 and profile[i + 1][0] == 0:
                continue
            verts = [a, b, c, d]
            if profile[i][0] == 0:
                verts = [a, c, d]
            elif profile[i + 1][0] == 0:
                verts = [a, b, d]
            try:
                f = bm.faces.new(verts)
            except ValueError:
                continue
            for loop in f.loops:
                vi = rings.index(next(rg for rg in rings if loop.vert in rg))
                ji = rings[vi].index(loop.vert)
                u = ji / segments
                if loop.vert in (b, c) and j == segments - 1:
                    u = 1.0
                loop[uv_layer].uv = (u, lengths[vi] / total)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def material(name, rgba, metallic=0.0, roughness=0.5, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*rgba[:3], alpha)
    m.metallic = metallic
    m.roughness = roughness
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgba[:3], 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Alpha"].default_value = alpha
    return m


def hex_rgb(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb]


# ---------------------------------------------------------------- clean scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0

# ---------------------------------------------------------------- glass body: one closed shell (outer + inner cavity)
R, Rin = BODY_R, BODY_R - WALL_T
outer = [(0.0, 0.0)] + arc(R - BOTTOM_EDGE_R, BOTTOM_EDGE_R, BOTTOM_EDGE_R, -90, 0, 2) + \
        [(R - 0.25, BODY_H * 0.5)] + arc(R - TOP_EDGE_R, BODY_H - TOP_EDGE_R, TOP_EDGE_R, 0, 90, 2) + \
        [(NECK_R, BODY_H), (NECK_R, BODY_H + GAP + 2.0), (NECK_IN_R, BODY_H + GAP + 2.0)]
inner = [(NECK_IN_R, BODY_H - SHOULDER_T)] + arc(Rin - 2.0, BODY_H - SHOULDER_T - 2.0, 2.0, 90, 0, 1) + \
        arc(Rin - 2.0, BASE_T + 2.0, 2.0, 0, -90, 1) + [(0.0, BASE_T)]
glass = lathe("GlassBody", outer + inner, 40)

liquid_top = BODY_H - SHOULDER_T - FILL_BELOW_TOP
liquid = lathe("Liquid", [(0.0, BASE_T + 0.15), (Rin - 1.6, BASE_T + 0.15), (Rin - 0.25, BASE_T + 1.2), (Rin - 0.25, liquid_top), (0.0, liquid_top)], 24)

# ---------------------------------------------------------------- collar (with a thin groove that reads as a dark line) and sprayer
collar_top = CAP_BASE + 4.5
collar = lathe("Collar", [(NECK_R - 0.2, BODY_H - 0.3), (COLLAR_R, BODY_H - 0.3), (COLLAR_R, BODY_H + GAP * 0.45), (COLLAR_R - 0.35, BODY_H + GAP * 0.55),
                          (COLLAR_R, BODY_H + GAP * 0.65), (COLLAR_R, collar_top), (10.0, collar_top), (10.0, collar_top + 3.5), (0.0, collar_top + 3.5)], 24)
act_base = collar_top + 3.5
sprayer = lathe("Sprayer", [(0.0, act_base), (7.0, act_base), (7.0, act_base + 9.4), (6.4, act_base + 10.0), (0.0, act_base + 10.0)], 16)
# Spray hole facing the label side (-Y in Blender = the front).
hole = lathe("SprayHole", [(0.0, 0.0), (0.6, 0.0), (0.6, 0.05), (0.0, 0.05)], 8)
hole.rotation_euler = (math.radians(90), 0, 0)
hole.location = (0, -7.02 * MM, (act_base + 6.0) * MM)

# ---------------------------------------------------------------- cap: chamfered cylinder + dome (height/radius = CAP_DOME/CAP_R)
dome = [(CAP_R * math.cos(math.radians(a)), CAP_BASE + CAP_STRAIGHT + CAP_DOME * math.sin(math.radians(a))) for a in range(0, 91, 10)]
cap_profile = [(0.0, CAP_BASE), (CAP_R - 0.8, CAP_BASE), (CAP_R, CAP_BASE + 0.8)] + dome
cap = lathe("Cap", cap_profile, 40)
# Origin at the cap's seat so Unity can snap it back by position.
cap.data.transform(__import__("mathutils").Matrix.Translation((0, 0, -CAP_BASE * MM)))
cap.location = (0, 0, CAP_BASE * MM)

# ---------------------------------------------------------------- label strip 0.2 mm outside the glass, centred on the front (-Y)
label_r = R + 0.2
half = LABEL_ARC / label_r / 2
bm = bmesh.new()
uvl = bm.loops.layers.uv.new()
steps = 20
cols = []
for i in range(steps + 1):
    a = -math.pi / 2 - half + 2 * half * i / steps
    x, y = label_r * math.cos(a) * MM, label_r * math.sin(a) * MM
    cols.append((bm.verts.new((x, y, LABEL_BOTTOM * MM)), bm.verts.new((x, y, (LABEL_BOTTOM + LABEL_H) * MM))))
for i in range(steps):
    f = bm.faces.new((cols[i][0], cols[i + 1][0], cols[i + 1][1], cols[i][1]))
    for loop, uv in zip(f.loops, ((i / steps, 0), ((i + 1) / steps, 0), ((i + 1) / steps, 1), (i / steps, 1))):
        loop[uvl].uv = uv
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
lm = bpy.data.meshes.new("Label")
bm.to_mesh(lm)
bm.free()
for p in lm.polygons:
    p.use_smooth = True
label = bpy.data.objects.new("Label", lm)
scene.collection.objects.link(label)
# Normals must face outwards (towards -Y at the front).
if lm.polygons[steps // 2].normal.y > 0:
    lm.flip_normals()

# ---------------------------------------------------------------- materials (Unity replaces them; these drive the validation renders)
mat_glass = material("MG_Glass", hex_rgb("#DCE3CF"), roughness=0.05, alpha=0.35)
mat_liquid = material("MG_Liquid", hex_rgb("#F3EFD6"), roughness=0.2, alpha=0.25)
mat_cap = material("MG_Cap", hex_rgb("#0A0A0A"), roughness=0.05)
mat_metal = material("MG_Metal", hex_rgb("#C9CCD0"), metallic=1.0, roughness=0.15)
mat_label = material("MG_Label", hex_rgb("#F2F1EE"), roughness=0.9)
for obj, mat in ((glass, mat_glass), (liquid, mat_liquid), (cap, mat_cap), (collar, mat_metal), (sprayer, mat_metal), (hole, mat_cap), (label, mat_label)):
    obj.data.materials.append(mat)

# ---------------------------------------------------------------- label texture: Jost text, letter spacing fitted to the traced widths
font = bpy.data.fonts.load(FONT)
label_scene = bpy.data.scenes.new("LabelTexture")
TEX_W = 2048
TEX_H = round(TEX_W * LABEL_H / LABEL_ARC)


def text_obj(scn, body, size, spacing):
    cu = bpy.data.curves.new("t_" + body, "FONT")
    cu.body = body
    cu.font = font
    cu.size = size
    cu.space_character = spacing
    cu.align_x = "CENTER"
    ob = bpy.data.objects.new("t_" + body, cu)
    scn.collection.objects.link(ob)
    return ob


def bounds(ob):
    # Only the active scene is evaluated in background mode, so measuring happens there.
    dg = bpy.context.evaluated_depsgraph_get()
    dg.update()
    ev = ob.evaluated_get(dg)
    me = ev.to_mesh()
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    ev.to_mesh_clear()
    return min(xs), max(xs), min(ys), max(ys)


probe = text_obj(scene, "H", 1.0, 1.0)
cap_ratio = bounds(probe)[3] - bounds(probe)[2]  # cap height per unit size
bpy.data.objects.remove(probe)

texts = ["BYREDO", "MOJAVE GHOST", "EAU DE PARFUM"]
fitted = []
for body, ln in zip(texts, LINES):
    size = ln["cap_height"] / cap_ratio
    lo, hi = 0.5, 3.0
    for _ in range(40):
        mid = (lo + hi) / 2
        ob = text_obj(scene, body, size, mid)
        x0, x1, y0, y1 = bounds(ob)
        bpy.data.objects.remove(ob)
        if x1 - x0 > ln["arc_width"]:
            hi = mid
        else:
            lo = mid
    ob = text_obj(scene, body, size, (lo + hi) / 2)
    x0, x1, y0, y1 = bounds(ob)
    scene.collection.objects.unlink(ob)
    label_scene.collection.objects.link(ob)
    top_y = LABEL_H - ln["top_from_label_top"]
    ob.location = (LABEL_ARC / 2 - (x0 + x1) / 2, top_y - y1, 0.01)
    ob.data.materials.append(material("Ink_" + body, hex_rgb("#1A1A1A")))
    fitted.append({"text": body, "cap_height_mm": round(y1 - y0, 2), "arc_width_mm": round(x1 - x0, 2), "spacing": round((lo + hi) / 2, 3)})

paper = bpy.data.meshes.new("Paper")
paper.from_pydata([(0, 0, 0), (LABEL_ARC, 0, 0), (LABEL_ARC, LABEL_H, 0), (0, LABEL_H, 0)], [], [(0, 1, 2, 3)])
paper_ob = bpy.data.objects.new("Paper", paper)
paper_ob.data.materials.append(material("Paper", hex_rgb("#F2F1EE")))
label_scene.collection.objects.link(paper_ob)
cam_data = bpy.data.cameras.new("LabelCam")
cam_data.type = "ORTHO"
cam_data.ortho_scale = LABEL_ARC
cam = bpy.data.objects.new("LabelCam", cam_data)
cam.location = (LABEL_ARC / 2, LABEL_H / 2, 10)
label_scene.collection.objects.link(cam)
label_scene.camera = cam
label_scene.render.engine = "BLENDER_WORKBENCH"
label_scene.display.shading.light = "FLAT"
label_scene.display.shading.color_type = "MATERIAL"
label_scene.display.render_aa = "32"
label_scene.view_settings.view_transform = "Standard"
label_scene.render.resolution_x = TEX_W
label_scene.render.resolution_y = TEX_H
label_scene.render.resolution_percentage = 100
label_png = os.path.join(OUT_MODEL, "MG_Label.png")
label_scene.render.filepath = label_png
label_scene.render.image_settings.file_format = "PNG"
bpy.ops.render.render(write_still=True, scene=label_scene.name)

# Label material shows the texture in the validation renders.
tex = bpy.data.images.load(label_png)
nt = mat_label.node_tree
node = nt.nodes.new("ShaderNodeTexImage")
node.image = tex
nt.links.new(node.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])

# ---------------------------------------------------------------- triangle budget
bottle_objs = [glass, liquid, collar, sprayer, hole, cap, label]
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bottle_objs)

# ---------------------------------------------------------------- export FBX (Y up, -Z forward; transforms baked)
for o in bpy.data.objects:
    o.select_set(False)
hole.parent = sprayer
for o in bottle_objs:
    o.select_set(True)
fbx = os.path.join(OUT_MODEL, "MojaveGhost.fbx")
bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"},
                         mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP", embed_textures=False)

# ---------------------------------------------------------------- validation renders: front (same scale as the photo) and side
s = trace["mm_per_px"]["mid"]
px = trace["px"]
photo_cx = (px["label"][0] + px["label"][2]) / 2.0
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "MATERIAL"
scene.display.render_aa = "16"
scene.view_settings.view_transform = "Standard"
scene.render.film_transparent = True
scene.render.resolution_x = 2000
scene.render.resolution_y = 2000
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
vcam_data = bpy.data.cameras.new("ValCam")
vcam_data.type = "ORTHO"
vcam_data.ortho_scale = 2000 * s * MM
vcam = bpy.data.objects.new("ValCam", vcam_data)
scene.collection.objects.link(vcam)
scene.camera = vcam
# Photo row 'bottom' is the glass bottom (z = 0); image centre row 1000.
cz = (px["bottom"] - 1000) * s * MM
cx = (1000 - photo_cx) * s * MM
vcam.location = (cx, -1.0, cz)
vcam.rotation_euler = (math.radians(90), 0, 0)
front_png = os.path.join(OUT_VAL, "bottle_front.png")
scene.render.filepath = front_png
bpy.ops.render.render(write_still=True)
vcam.location = (1.0, cx, cz)
vcam.rotation_euler = (math.radians(90), 0, math.radians(90))
side_png = os.path.join(OUT_VAL, "bottle_side.png")
scene.render.filepath = side_png
bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- 50 % overlay on the photo + silhouette comparison
def load_rgba(path):
    im = bpy.data.images.load(path)
    a = np.array(im.pixels[:], dtype=np.float32).reshape(im.size[1], im.size[0], 4)
    return a


photo = load_rgba(PHOTO)
render = load_rgba(front_png)
blend = photo.copy()
alpha = render[:, :, 3:4]
blend[:, :, :3] = photo[:, :, :3] * (1 - 0.5 * alpha) + render[:, :, :3] * 0.5 * alpha
blend[:, :, 3] = 1.0
out = bpy.data.images.new("overlay", 2000, 2000, alpha=True)
out.pixels = blend.ravel()
out.filepath_raw = os.path.join(OUT_VAL, "bottle_overlay.png")
out.file_format = "PNG"
out.save()

mask = render[::-1, :, 3] > 0.5          # row 0 = top
rows = np.where(mask.any(axis=1))[0]
r_top, r_bottom = int(rows.min()), int(rows.max())
render_h = (r_bottom - r_top + 1) * s
photo_h = (px["bottom"] - px["top"] + 1) * s
validation = {
    "triangles": tris,
    "render_height_mm": round(render_h, 2), "photo_height_mm": round(photo_h, 2),
    "height_error_pct": round(100 * (render_h - photo_h) / photo_h, 2),
    "render_top_px": r_top, "render_bottom_px": r_bottom, "photo_top_px": px["top"], "photo_bottom_px": px["bottom"],
    "label_lines": fitted, "label_texture_px": [TEX_W, TEX_H], "cap_height_ratio_of_font": round(cap_ratio, 4),
}
json.dump(validation, open(os.path.join(OUT_VAL, "bottle_validation.json"), "w"), indent=2)
print("VALIDATION", json.dumps(validation))
