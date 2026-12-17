"""Slims Poly Haven rock and wood models (CC0) for the Quest: fewer triangles, the lost detail baked into a normal map.

For each asset: import the 1K glTF, decimate every piece to a triangle budget (LOD0) and to a quarter of it (LOD1),
bake the original's surface into a tangent-space normal map on the LOD0 UVs, grade the colour towards the muted
Mojave palette, and export one FBX with all pieces (<piece>_LOD0, <piece>_LOD1) plus a 1K diffuse and normal map.
Four of them share one texture sheet (ATLAS): their UVs move into a quarter each and their colour and normal maps
are put together as T_Mojave_Rocks_{Diffuse,Normal}.png, so every rock in the world is one material.
It also makes the ground's detail texture (three tiling photos as greyscale in R, G, B) and the slab's stone.
Run: blender -b --python Tools/Blender/slim_polyhaven_rocks.py -- <polyhaven folder> <output folder>
"""
import bpy, bmesh, sys, os, numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
SRC, OUT = args[0].rstrip('/'), args[1].rstrip('/')
# asset: (triangles per piece at LOD0, saturation kept, brightness, darker volcanic grade)
BUDGET = {
    'namaqualand_boulder_02': (1400, 0.55, 1.0, False), 'namaqualand_boulder_03': (1400, 0.55, 1.0, False),
    'namaqualand_boulder_04': (1600, 0.5, 0.95, False), 'namaqualand_boulder_05': (1400, 0.45, 0.62, True),
    'namaqualand_boulder_06': (1400, 0.55, 1.0, False), 'namaqualand_cliff_01': (2600, 0.45, 1.45, False),
    'namaqualand_cliff_02': (6000, 0.5, 1.0, False), 'namaqualand_stones_01': (260, 0.45, 1.0, False),
    'namaqualand_rocks_01': (320, 0.5, 0.9, False), 'namaqualand_boulders_01': (700, 0.5, 1.0, False),
    'rock_boulder_dry': (1400, 0.6, 0.9, False), 'dead_quiver_branch_01': (900, 0.6, 0.95, False),
    'dead_quiver_branch_02': (900, 0.6, 0.95, False),
}
# The texture sheet: asset -> quarter (0 bottom left, 1 bottom right, 2 top left, 3 top right).
ATLAS = {'namaqualand_boulder_04': 0, 'namaqualand_cliff_01': 1, 'namaqualand_rocks_01': 2, 'namaqualand_boulder_05': 3}
names = list(ATLAS)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 1

def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for b in list(coll):
            if b.users == 0:
                coll.remove(b)

def grade(path_in, path_out, keep, bright, volcanic):
    im = bpy.data.images.load(path_in)
    w, h = im.size
    a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
    rgb = a[..., :3]
    lum = rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    rgb = lum[..., None] + (rgb - lum[..., None]) * keep
    rgb = rgb * bright * (np.array([0.78, 0.76, 0.78]) if volcanic else np.array([1.0, 0.98, 0.95]))
    a[..., :3] = np.clip(rgb, 0, 1)
    out = bpy.data.images.new('graded', w, h)
    out.pixels = a.ravel().tolist()
    out.filepath_raw = path_out
    out.file_format = 'JPEG'
    scene.render.image_settings.quality = 90
    out.save()
    bpy.data.images.remove(out)
    bpy.data.images.remove(im)

for name in names:
    tris, keep, bright, volcanic = BUDGET[name]
    clear()
    bpy.ops.import_scene.gltf(filepath=f'{SRC}/{name}/{name}.gltf')
    highs = [o for o in bpy.data.objects if o.type == 'MESH']
    normal = bpy.data.images.new(f'{name}_normal', 1024, 1024, alpha=False, float_buffer=False)
    normal.colorspace_settings.name = 'Non-Color'
    normal.generated_color = (0.5, 0.5, 1.0, 1.0)
    bake_mat = bpy.data.materials.new('bake')
    bake_mat.use_nodes = True
    node = bake_mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = normal
    bake_mat.node_tree.nodes.active = node
    lows = []
    for i, high in enumerate(highs):
        bpy.ops.object.select_all(action='DESELECT')
        high.select_set(True)
        bpy.context.view_layer.objects.active = high
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        # glTF splits the mesh at every UV seam; weld it first, or slimming opens cracks along the seams.
        bm = bmesh.new()
        bm.from_mesh(high.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
        bm.to_mesh(high.data)
        bm.free()
        piece = high.name.replace('.', '_')
        count = sum(len(p.vertices) - 2 for p in high.data.polygons)
        for lod, target in ((0, tris), (1, max(40, tris // 4))):
            low = high.copy()
            low.data = high.data.copy()
            bpy.context.collection.objects.link(low)
            low.name = f'{piece}_LOD{lod}'
            mod = low.modifiers.new('decimate', 'DECIMATE')
            mod.ratio = min(1.0, target / max(1, count))
            mod.use_collapse_triangulate = True
            bpy.ops.object.select_all(action='DESELECT')
            low.select_set(True)
            bpy.context.view_layer.objects.active = low
            bpy.ops.object.modifier_apply(modifier='decimate')
            bpy.ops.object.shade_smooth()
            low.data.materials.clear()
            low.data.materials.append(bake_mat)
            lows.append((low, high, lod))
    # Bake each LOD0 piece from its original into the shared normal map (the pieces share one UV atlas).
    size = max(max(o.dimensions) for o in highs)
    for low, high, lod in lows:
        if lod:
            continue
        bpy.ops.object.select_all(action='DESELECT')
        high.select_set(True)
        low.select_set(True)
        bpy.context.view_layer.objects.active = low
        bpy.ops.object.bake(type='NORMAL', use_selected_to_active=True, cage_extrusion=0.015 * size, max_ray_distance=0.04 * size, margin=8, use_clear=False)
    normal.filepath_raw = f'{OUT}/{name}_normal.png'
    normal.file_format = 'PNG'
    normal.save()
    diff = [f for f in os.listdir(f'{SRC}/{name}/textures') if '_diff_' in f][0]
    grade(f'{SRC}/{name}/textures/{diff}', f'{OUT}/{name}_diffuse.jpg', keep, bright, volcanic)
    for high in highs:
        bpy.data.objects.remove(high, do_unlink=True)
    q = ATLAS[name]
    for low, _, _ in lows:
        for uv in low.data.uv_layers[0].data:
            uv.uv = (uv.uv[0] * 0.5 + 0.5 * (q % 2), uv.uv[1] * 0.5 + 0.5 * (q // 2))
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx', use_selection=True, apply_unit_scale=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', bake_space_transform=True)
    print('SLIM', name, [(o.name, len(o.data.polygons)) for o, _, _ in lows], 'size', round(size, 2))


def load(path, size):
    im = bpy.data.images.load(path)
    if im.size[0] != size:
        im.scale(size, size)
    a = np.array(im.pixels[:], np.float32).reshape(size, size, 4)
    bpy.data.images.remove(im)
    return a

def save(a, path, non_color=False):
    h, w = a.shape[:2]
    im = bpy.data.images.new('out', w, h, alpha=False)
    if non_color:
        im.colorspace_settings.name = 'Non-Color'
    im.pixels = a.ravel().tolist()
    im.filepath_raw = path
    im.file_format = 'PNG'
    im.save()
    bpy.data.images.remove(im)

# The rock sheet: 2048 square, one asset per quarter.
for kind, suffix in (('Diffuse', 'diffuse.jpg'), ('Normal', 'normal.png')):
    sheet = np.zeros((2048, 2048, 4), np.float32)
    for name, q in ATLAS.items():
        y, x = (q // 2) * 1024, (q % 2) * 1024
        sheet[y:y + 1024, x:x + 1024] = load(f'{OUT}/{name}_{suffix}', 1024)
    sheet[..., 3] = 1
    save(sheet, f'{OUT}/T_Mojave_Rocks_{kind}.png', non_color=kind == 'Normal')

# The ground's detail: gravel, sand and bare stone as greyscale around 0.5 in R, G, B (the vertex tint gives the colour).
detail = np.ones((1024, 1024, 4), np.float32)
for c, name in enumerate(('gravelly_sand', 'sand_03', 'rock_face')):
    a = load(f'{SRC}/{name}/{name}_Diffuse_2k.jpg', 1024)
    lum = a[..., :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    detail[..., c] = np.clip(0.5 + (lum / lum.mean() - 1.0) * 0.5, 0, 1)
save(detail, f'{OUT}/T_Mojave_GroundDetail.png', non_color=True)

# The slab: fine-grained weathered stone, its colour pulled towards the pale sandstone of the ledge.
a = load(f'{SRC}/tiger_rock/tiger_rock_Diffuse_2k.jpg', 1024)
rgb = a[..., :3]
lum = rgb @ np.array([0.2126, 0.7152, 0.0722], np.float32)
target = np.array([0.6, 0.53, 0.44], np.float32)
a[..., :3] = np.clip((1 + (lum[..., None] / lum.mean() - 1) * 0.55) * target + (rgb - lum[..., None]) * 0.2, 0, 1)
save(a, f'{OUT}/T_Mojave_Slab_Diffuse.png')
save(load(f'{SRC}/tiger_rock/tiger_rock_nor_gl_2k.jpg', 1024), f'{OUT}/T_Mojave_Slab_Normal.png', non_color=True)
print('SHEETS done')
