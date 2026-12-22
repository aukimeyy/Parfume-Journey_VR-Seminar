"""Packs the far pictures of Joshua trees F to I into the plants' texture sheet and points the trees' last detail level at them.

  blender -b --python-exit-code 1 --python Tools/Blender/pack_joshua_far.py -- <T_Flora_Albedo.png> <folder with JoshuaTree_F..I.fbx and Far_F..I.png> <out folder>

Run after build_mojave_shrubs.py, which paints the rest of the sheet. The four pictures (256 x 512) are halved and go into two
tiles that no placed plant uses: a spare leaf tile and the old ghost flower (Phase 5.5 gives that flower its own model).
"""
import sys

import bpy
import numpy as np

sheet, trees, out = sys.argv[sys.argv.index("--") + 1:]
SLOTS = {"F": (0, 512), "G": (128, 512), "H": (0, 1024), "I": (128, 1024)}
W, H = 128, 256
# Clear pixels at the right, bottom and top of each slot: its neighbours there are solid tiles, which would bleed into the
# smaller mipmaps as dark dashes in the sky.
RIGHT, BOTTOM, TOP = 10, 12, 12


def pixels(path):
    image = bpy.data.images.load(path)
    image.colorspace_settings.name = "Non-Color"
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    return a.reshape(h, w, 4)


atlas = pixels(sheet)
for tree, (x, y) in SLOTS.items():
    far = pixels(f"{trees}/Far_{tree}.png")
    assert far.shape == (2 * H, 2 * W, 4), far.shape
    atlas[y:y + H, x:x + W] = 0
    h, w = H - BOTTOM - TOP, W - RIGHT
    # A box filter: the mean of every source pixel that falls into the smaller one.
    rows, columns = (np.arange(2 * H) * h) // (2 * H), (np.arange(2 * W) * w) // (2 * W)
    small, count = np.zeros((h, w, 4), np.float32), np.zeros((h, w, 1), np.float32)
    np.add.at(small, (rows[:, None], columns[None, :]), far)
    np.add.at(count, (rows[:, None], columns[None, :]), 1)
    small /= count
    atlas[y:y + H, x:x + W, :3] = small[..., :3][small[..., 3] > 0.3].mean(0)
    atlas[y + BOTTOM:y + BOTTOM + h, x:x + w] = small
image = bpy.data.images.new("sheet", atlas.shape[1], atlas.shape[0], alpha=True)
image.colorspace_settings.name = "Non-Color"
image.alpha_mode = "CHANNEL_PACKED"
image.pixels.foreach_set(atlas.ravel())
image.filepath_raw, image.file_format = f"{out}/T_Flora_Albedo.png", "PNG"
image.save()

for tree, (x, y) in SLOTS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f"{trees}/JoshuaTree_{tree}.fbx")
    far = bpy.data.objects[f"JoshuaTree_{tree}_LOD2"].data
    uv = np.empty(len(far.loops) * 2, np.float32)
    far.uv_layers[0].data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    assert uv.min() > -0.01 and uv.max() < 1.01 and np.ptp(uv, axis=0).min() > 0.9, "the far cards fill the whole square"
    uv = (np.array([x, y + BOTTOM]) + uv.clip(0, 1) * [W - RIGHT, H - BOTTOM - TOP]) / atlas.shape[0]
    far.uv_layers[0].data.foreach_set("uv", uv.astype(np.float32).ravel())
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=f"{out}/JoshuaTree_{tree}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")
    print(f"JoshuaTree_{tree}", {o.name: (len(o.data.polygons), tuple(round(v, 2) for v in o.dimensions)) for o in bpy.data.objects if o.type == "MESH"})
