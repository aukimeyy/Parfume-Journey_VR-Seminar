"""The Mojave's low shrub layer and better far bushes (Phase 5.4, brought forward: the world looked like bare dunes).

  blender -b --python-exit-code 1 --python Tools/Blender/build_mojave_shrubs.py -- <T_Flora_Albedo.png> <JoshuaTree_A..E.fbx folder> <out folder>

In: blender-flora's originals (Art/Incoming/blender-flora). 
Paints twiggy cut-outs from branching 3D twigs (own work, shapes and colours after the photos in
Art/Incoming/mojave/references/) and writes them into the plants' shared texture sheet, so nothing costs a draw call:
- free top row, 512 x 256 each: white bursage (bare grey twigs), white bursage in leaf, a golden dry shrub, straw grass;
- the far cards of the creosote and the yucca, repainted in place: airy fans instead of solid lobes;
- a crown of dagger leaves in the last free tile, for the Joshua trees.
The Joshua trees keep their trunks and dead leaves; the single live leaves (1.7 cm wide, thinner than a pixel from 12 m, so
the trees looked dead) become three crossed crowns per branch end, on the far cards too.
Models Shrub_{Bursage,Sage,Gold,Straw}.fbx at real size, pivot at the foot, LODs: 9 cards, 3 cards, 1 card (18, 6, 2
triangles; the single card is turned towards the standing spot by the builder).
Models Tuft_{A..D}.fbx: ankle-high tufts for the teleport floor, two cards that are never both seen edge-on. Few, broad blades:
the shrubs' fine pictures turned to solid lumps at that size. In the tile of the desert lily, which is no longer placed.
Vertex colour blue = 1 marks crossed cards, which the shader hides while they are seen edge-on. Also renders preview.png.
"""
import math
import sys
import bpy
import numpy as np
from mathutils import Vector

sheet, trees, out = sys.argv[sys.argv.index("--") + 1:][:3]
ATLAS, SS = 2048, 3


def srgb(*c):
    return np.array(c, np.float32) / 255


class Plant:
    """Twigs and leaves as 2D strokes with a depth, drawn from the back to the front."""

    def __init__(self, seed):
        self.rng, self.strokes = np.random.default_rng(seed), []

    def twig(self, start, direction, length, width, colour, forks, spread, lift, leaf, jitter=0.12):
        """Grows a bent twig (x right, y towards the viewer, z up) and its forks; ``leaf`` = (colour, size, count)."""
        rng, p, d = self.rng, np.array(start, float), np.array(direction, float)
        steps = 5
        shade = 1 + rng.normal(0, jitter)
        for i in range(steps):
            d += rng.normal(0, 0.16, 3) + np.array([0, 0, lift])
            d /= np.linalg.norm(d)
            q = p + d * length / steps
            self.strokes.append((p.copy(), q.copy(), width * (1 - 0.45 * i / steps), colour * shade))
            p = q
            if forks and i >= 1 and rng.random() < 0.75:
                side = d + rng.normal(0, spread, 3)
                self.twig(p, side / np.linalg.norm(side), length * rng.uniform(0.45, 0.7), width * 0.65, colour, forks - 1, spread, lift, leaf, jitter)
        if leaf is not None and forks <= 1:
            tint, size, count = leaf
            for _ in range(rng.poisson(count)):
                at = p - d * length * rng.uniform(0, 0.6) + rng.normal(0, size * 1.3, 3)
                off = rng.normal(0, 1, 3)
                self.strokes.append((at, at + off / np.linalg.norm(off) * size, size * 0.8, tint * (1 + rng.normal(0, 0.16))))

    def draw(self, width, height, box, dark=0.34, even=False):
        """An RGBA picture; ``box`` = (left, right, top) share of the picture the plant fills, foot at the bottom."""
        w, h = width * SS, height * SS
        ends = np.array([s[1] for s in self.strokes])
        reach = np.percentile(np.abs(ends[:, 0]), 99.7)
        tall = np.percentile(ends[:, 2], 99.7)
        left, right, top = box[0] * w, box[1] * w, box[2] * h
        sx, sz = (right - left) / 2 / reach, top / tall
        middle = (left + right) / 2
        pixels = np.zeros((h, w, 4), np.float32)
        for a, b, thick, colour in sorted(self.strokes, key=lambda s: s[0][1] + s[1][1]):
            x0, y0, x1, y1 = middle + a[0] * sx, a[2] * sz, middle + b[0] * sx, b[2] * sz
            r = max(thick * sx / 2, 0.62 * SS)
            lx, hx = int(max(min(x0, x1) - r - 1, left)), int(min(max(x0, x1) + r + 2, right))
            ly, hy = int(max(min(y0, y1) - r - 1, 0)), int(min(max(y0, y1) + r + 2, top))
            if lx >= hx or ly >= hy:
                continue
            gx, gy = np.meshgrid(np.arange(lx, hx) + .5, np.arange(ly, hy) + .5)
            dx, dy = x1 - x0, y1 - y0
            t = np.clip(((gx - x0) * dx + (gy - y0) * dy) / max(dx * dx + dy * dy, 1e-6), 0, 1)
            cover = np.clip(r - np.hypot(gx - x0 - t * dx, gy - y0 - t * dy) + .5, 0, 1)[..., None]
            # Light falls on the crown and the near side; the heart and the foot of the plant are dark.
            m = (a + b) / 2
            out_ = min(1.0, math.sqrt((m[0] / reach) ** 2 + (m[1] / reach) ** 2 + (m[2] / tall) ** 2))
            light = dark + (1 - dark) * (0.65 * out_ ** 1.6 + 0.35 * np.clip(0.5 + m[1] / reach, 0, 1)) * (0.35 + 0.65 * min(1, max(1.6 * m[2] / tall, 0.9 * out_)))
            if even:  # a crown: tips in the sun, its underside dark
                light = dark + (1 - dark) * min(1, (0.3 + 0.9 * m[2] / tall) * (0.55 + 0.6 * out_))
            part = pixels[ly:hy, lx:hx]
            part[..., :3] = part[..., :3] * (1 - cover) + np.clip(colour * light, 0, 1) * cover
            part[..., 3:] = np.maximum(part[..., 3:], cover)
        a = pixels.reshape(height, SS, width, SS, 4)
        alpha = a[..., 3].mean((1, 3))
        rgb = (a[..., :3] * a[..., 3:]).sum((1, 3)) / np.maximum(a[..., 3:].sum((1, 3)), 1e-4)
        picture = np.dstack([rgb, np.clip((alpha - 0.5) * 1.6 + 0.62, 0, 1) * (alpha > 0.02)])
        print("SHRUB cover %.2f" % (alpha > 0.5).mean(), flush=True)
        return bleed(picture)


def bleed(a, steps=40):
    """Carries the plant's own colours into the cut-away pixels, so its edges have no halo in the mipmaps."""
    have = (a[..., 3] > 0.3).astype(np.float32)
    rgb = a[..., :3] * have[..., None]
    mean = rgb.sum((0, 1)) / max(have.sum(), 1)
    for _ in range(steps):
        total = np.zeros_like(rgb)
        n = np.zeros_like(have)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                total += np.roll(rgb, (dy, dx), (0, 1))
                n += np.roll(have, (dy, dx), (0, 1))
        fill = (have == 0) & (n > 0)
        rgb[fill], have[fill] = total[fill] / n[fill][:, None], 1
    rgb[have == 0] = mean
    return np.dstack([rgb, a[..., 3]])


def mound(seed, stems, tall, colour, twig, leaf, forks=2, spread=0.55, lift=0.05, flat=0.75):
    """A loose, lopsided shrub about 1 wide each way: stems of very different length leave the foot in every direction of the upper half."""
    plant = Plant(seed)
    for i in range(stems):
        turn = i * 2.39996 + plant.rng.normal(0, 0.3)
        up = plant.rng.uniform(0.04, 1) ** flat
        flatness = math.sqrt(max(0, 1 - up * up))
        d = np.array([math.cos(turn) * flatness, math.sin(turn) * flatness, up * tall])
        lobe = 1 + 0.22 * math.sin(2 * turn + seed) + 0.14 * math.sin(3 * turn + 2 * seed)
        size = np.linalg.norm(d) * lobe * (plant.rng.uniform(0.35, 0.9) if i % 4 else plant.rng.uniform(0.95, 1.25)) * 0.72
        plant.twig(np.append(plant.rng.normal(0, 0.05, 2), 0), d / np.linalg.norm(d), size, twig, colour, forks, spread, lift, leaf)
    return plant


def grass(seed, blades):
    plant = Plant(seed)
    straw = [srgb(205, 182, 128), srgb(186, 160, 108), srgb(166, 148, 112), srgb(150, 140, 98)]
    for _ in range(blades):
        turn, lean = plant.rng.uniform(0, 2 * math.pi), abs(plant.rng.normal(0, 0.55))
        d = np.array([math.cos(turn) * math.sin(lean), math.sin(turn) * math.sin(lean), math.cos(lean)])
        plant.twig(np.append(plant.rng.normal(0, 0.13, 2), 0), d, plant.rng.uniform(0.5, 1.0), 0.013, straw[plant.rng.integers(4)], 0, 0, -0.05, None, 0.14)
    return plant


def creosote(seed, stems, leaf, bare):
    """The far creosote: a vase of thin stems, open at the foot, with leaves in loose tufts at the ends."""
    plant = Plant(seed)
    for i in range(stems):
        turn = i * 2.39996 + plant.rng.normal(0, 0.4)
        lean = plant.rng.uniform(0.1, 0.95)
        d = np.array([math.cos(turn) * math.sin(lean), math.sin(turn) * math.sin(lean), math.cos(lean)])
        plant.twig(np.append(plant.rng.normal(0, 0.05, 2), 0), d, plant.rng.uniform(0.65, 1.05), 0.018, bare, 2, 0.42, 0.03, (leaf, 0.026, 5.5), 0.14)
    return plant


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
atlas = pixels(sheet)

# name: (left pixel, bottom pixel, plant, width m, height m)
BOX = (0.03, 0.97, 0.93)
SHRUBS = {
    "Shrub_Bursage": (0, 1792, mound(11, 46, 0.62, srgb(200, 184, 164), 0.013, (srgb(174, 170, 142), 0.014, 1.2)), 0.95, 0.46),
    "Shrub_Sage": (512, 1792, mound(23, 40, 0.68, srgb(168, 152, 130), 0.012, (srgb(168, 165, 126), 0.022, 6.0)), 0.85, 0.44),
    "Shrub_Gold": (1024, 1792, mound(37, 40, 0.8, srgb(140, 116, 88), 0.012, (srgb(178, 146, 92), 0.018, 4.5), lift=0.1), 0.90, 0.55),
    "Shrub_Straw": (1536, 1792, grass(5, 330), 0.70, 0.42),
}
for name, (x, y, plant, _, _) in SHRUBS.items():
    atlas[y:y + 256, x:x + 512] = plant.draw(512, 256, BOX)

# The far creosotes keep their places and outlines' size in the sheet (blender-flora's CARD_SLOTS and cards/fit.json).
# The trunks were nearly black at midday.
atlas[0:512, 512:1024, :3] *= 1.3

TUFTS = {}
for n, (name, colours, blades, lean) in enumerate((("Tuft_A", ((212, 188, 132), (188, 160, 108)), 13, 0.6), ("Tuft_B", ((196, 172, 118), (150, 142, 96)), 9, 0.85),
                                                   ("Tuft_C", ((140, 146, 98), (168, 166, 118)), 12, 0.7), ("Tuft_D", ((184, 170, 150), (156, 142, 122)), 10, 0.95))):
    plant = Plant(400 + n)
    for i in range(blades):
        a = lean * (2 * (i + 0.5) / blades - 1) + plant.rng.normal(0, 0.08)
        d = np.array([math.sin(a), plant.rng.normal(0, 0.3), math.cos(a)])
        plant.twig((plant.rng.normal(0, 0.06), 0, 0), d / np.linalg.norm(d), plant.rng.uniform(0.5, 1.05), 0.055, srgb(*colours[i % 2]), 0, 0, -0.05, None, 0.1)
    TUFTS[name] = 256 + 128 * (n % 2), 1024 + 128 * (n // 2)
    atlas[TUFTS[name][1]:TUFTS[name][1] + 128, TUFTS[name][0]:TUFTS[name][0] + 128] = plant.draw(128, 128, (0.07, 0.93, 0.9), dark=0.5)

OLIVE, GOLD, GREY = srgb(146, 148, 92), srgb(176, 152, 88), srgb(148, 144, 110)
FAR = [((1280, 512), 0.6979, OLIVE), ((1536, 512), 0.6224, GOLD), ((1792, 512), 0.6944, OLIVE), ((1280, 768), 0.6291, GREY),
       ((1792, 1280), 0.6661, OLIVE), ((1024, 1536), 0.7266, GREY), ((1280, 1536), 0.6877, GOLD), ((1536, 1536), 0.6517, OLIVE)]
for n, ((x, y), top, leaf) in enumerate(FAR):
    atlas[y:y + 256, x:x + 256] = creosote(100 + n, 15, leaf, srgb(128, 116, 102)).draw(256, 256, (0.0614, 0.9386, top), dark=0.5)


def daggers(plant, heart, size, count, low, colour, width):
    """Stiff leaves in every direction from ``heart``, from ``low`` (-1 down) to straight up."""
    for i in range(count):
        up = low + (1 - low) * (i + 0.5) / count
        turn, flatness = i * 2.39996 + plant.rng.normal(0, 0.15), math.sqrt(1 - up * up)
        d = np.array([math.cos(turn) * flatness, math.sin(turn) * flatness, up])
        shade = colour * (1 + plant.rng.normal(0, 0.13))
        length = size * plant.rng.uniform(0.8, 1.05)
        a = np.array(heart, float)
        for s in range(3):
            plant.strokes.append((a + d * length * s / 3, a + d * length * (s + 1) / 3, width * (1 - 0.3 * s), shade * (0.8 + 0.13 * s)))


LEAF, YUCCA, DEAD, TRUNK = srgb(104, 116, 70), srgb(114, 124, 82), srgb(168, 148, 118), srgb(112, 94, 78)
YUCCAS = [((1536, 768), (0.0614, 0.9386, 0.8286), [(0, 0.78, 0.76)]), ((1792, 768), (0.1089, 0.8911, 0.8772), [(-0.28, 1.35, 0.66), (0.36, 0.8, 0.56)]),
          ((1024, 1024), (0.0614, 0.9386, 0.5548), [(0, 0.22, 0.7)])]
for n, ((x, y), box, heads) in enumerate(YUCCAS):
    plant = Plant(200 + n)
    for side, up, size in heads:
        plant.strokes += [(np.array([side * k / 6, 0, up * k / 6]), np.array([side * (k + 1) / 6, 0, up * (k + 1) / 6]), 0.13, TRUNK) for k in range(6)]
        daggers(plant, (side, 0, up), min(size * 0.75, up), 40, -1, DEAD, 0.035)
        plant.strokes = [s for s in plant.strokes if s[1][2] >= 0]
        daggers(plant, (side, 0, up), size, 110, -0.35, YUCCA, 0.03)
    atlas[y:y + 256, x:x + 256] = plant.draw(256, 256, box, dark=0.5)

# The Joshua tree's crown: green daggers over a collar of dead ones.
plant = Plant(300)
daggers(plant, (0, 0, 0.42), 0.4, 60, -1, DEAD, 0.034)
for step in range(3):
    daggers(plant, (0, 0, 0.44 + 0.07 * step), 0.52 - 0.03 * step, 60, -0.5, LEAF, 0.036)
CROWN = (1792, 1536)
crown = plant.draw(256, 256, (0.03, 0.97, 0.97), dark=0.34, even=True)
atlas[CROWN[1]:CROWN[1] + 256, CROWN[0]:CROWN[0] + 256] = crown


def stamp(slot, tiles, at, size):
    """Lays a crown ``size`` pixels wide over a far card, its middle at ``at`` (pixels from the slot's lower left)."""
    n = max(8, int(round(size)))
    pick = ((np.arange(n) + 0.5) / n * 256).astype(int)
    k = max(1, 256 // n)
    soft = sum(np.roll(crown, (-i, -j), (0, 1)) * [1, 1, 1, 1] for i in range(k) for j in range(k)) / k ** 2
    small = soft[pick][:, pick]
    x0, y0 = int(at[0] - n / 2), int(at[1] - n / 2)
    for y in range(max(0, y0), min(tiles * 256, y0 + n)):
        for x in range(max(0, x0), min(256, x0 + n)):
            c = small[y - y0, x - x0]
            if c[3] > 0.45:
                atlas[slot[1] + y, slot[0] + x] = [*c[:3], 1]


def crowned(name, slot):
    """The tree with crowns instead of single live leaves, exported under the same names."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f"{trees}/{name}.fbx")
    parts = {o.name[-1]: o for o in set(bpy.data.objects) - before if o.type == "MESH"}
    built, heads = [], []
    for lod, live in (("0", 176), ("1", 60), ("2", None)):
        o = parts[lod]
        mesh, world = o.data, o.matrix_world
        turn = world.to_3x3().normalized()
        uv, tint, corner = mesh.uv_layers[0].data, mesh.color_attributes[0], mesh.corner_normals
        points, faces, lookup, leaves = [], [], {}, []
        if lod == "0":
            tips = np.array([(world @ p.center)[:] for p in mesh.polygons if tuple(np.mean([uv[l].uv[:] for l in p.loop_indices], 0) * ATLAS // 256) == (0, 2)]).reshape(-1, live, 3)
            heads = [(Vector(e.mean(0)), 1.5 * (np.percentile(np.linalg.norm(e - e.mean(0), axis=1), 90) + 0.16)) for e in tips]
        for p in mesh.polygons:
            # The branch ends inside a crown showed through its cards as a dark eye.
            if live and any((world @ p.center - h).length < 0.3 * size for h, size in heads):
                if tuple(np.mean([uv[l].uv[:] for l in p.loop_indices], 0) * ATLAS // 256) != (0, 2):
                    continue
            middle = np.mean([uv[l].uv[:] for l in p.loop_indices], 0) * ATLAS // 256
            if live and tuple(middle) == (0, 2):
                leaves.append((world @ p.center)[:])
                continue
            face = []
            for l in p.loop_indices:
                v = mesh.loops[l].vertex_index
                c = tint.data[v if tint.domain == "POINT" else l].color
                key = tuple(round(k, 5) for k in (*(world @ mesh.vertices[v].co), *uv[l].uv, *(turn @ corner[l].vector), *c))
                face.append(lookup.setdefault(key, len(lookup)))
            faces.append(face)
        points = list(lookup)
        if live:
            assert len(leaves) % live == 0, (name, len(leaves))
            for h, (middle, size) in enumerate(heads):
                wide, tall = 0.88 + 0.28 * ((h * 0.618) % 1), 0.85 + 0.25 * ((h * 0.382 + 0.3) % 1)
                for k in range(3 if lod == "0" else 2):
                    a = h * 1.3 + math.pi * k / (3 if lod == "0" else 2)
                    half, up = Vector((math.cos(a), math.sin(a), 0)) * size * wide / 2, Vector((0, 0, size * tall / 2))
                    start = len(points)
                    for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                        n = (half.normalized() * 0.35 * s + Vector((0, 0, 1))).normalized()
                        points.append((*(middle + half * s + up * t), (CROWN[0] + 128 + 122 * s) / ATLAS, (CROWN[1] + 128 + 124 * t) / ATLAS, *n, 0, 0, 1, 1))
                    faces.append([start, start + 1, start + 2, start + 3])
        made = bpy.data.meshes.new(f"{name}_LOD{lod}")
        made.from_pydata([p[:3] for p in points], [], faces)
        layer, colours = made.uv_layers.new(name="UVMap"), made.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for loop in made.loops:
            layer.data[loop.index].uv = points[loop.vertex_index][3:5]
        for i, p in enumerate(points):
            colours.data[i].color = p[8:12]
        made.normals_split_custom_set_from_vertices([p[5:8] for p in points])
        built.append(bpy.data.objects.new(f"{name}_LOD{lod}x", made))
        if lod == "0":
            box = np.array([world @ v.co for v in mesh.vertices])
    # The far card, as blender-flora rendered it: seen from the front, 14 % free round the tree.
    low, high = box.min(0), box.max(0)
    size = max(high[0] - low[0], high[1] - low[1]), high[2] - max(low[2], 0)
    scale = 512 / max(size[1] * 1.14, size[0] * 1.14 * 2)
    for middle, width in sorted(heads, key=lambda h: -h[0].y):
        stamp(slot, 2, (128 + (middle.x - (low[0] + high[0]) / 2) * scale, middle.z * scale), width * scale)
    for o in set(bpy.data.objects) - before - set(built):
        bpy.data.objects.remove(o)
    export(name, built)
    print("SHRUB", name, len(heads), "crowns", [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in built], flush=True)
    return built


def export(name, lods):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    bpy.ops.object.select_all(action="DESELECT")
    for i, o in enumerate(lods):
        if not o.users_collection:
            bpy.context.scene.collection.objects.link(o)
        o.parent, o.name = root, f"{name}_LOD{i}"
        o.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=f"{out}/{name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")


TREES = {"JoshuaTree_A": (1024, 0), "JoshuaTree_B": (1280, 0), "JoshuaTree_C": (1536, 0), "JoshuaTree_D": (1792, 0), "JoshuaTree_E": (1024, 512)}
crowned_trees = [crowned(name, slot) for name, slot in TREES.items()]
write(atlas, f"{out}/T_Flora_Albedo.png")


def cards(name, x, width, height, places, y=1792, w=512, h=256, box=BOX):
    """Upright cards from (turn in degrees, sideways m, depth m, share of the full size, lean) with mostly-up normals."""
    verts, faces, uvs, normals = [], [], [], []
    left, right, low, high = (x + w * box[0]) / ATLAS, (x + w * box[1]) / ATLAS, (y + 2) / ATLAS, (y + h * box[2]) / ATLAS
    for n, (turn, side, depth, share, lean) in enumerate(places):
        a = math.radians(turn)
        across, away = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        foot = across * side + away * depth
        half, up = across * width * share / 2, (Vector((0, 0, 1)) + away * lean).normalized() * height * share
        start = len(verts)
        verts += [foot - half, foot + half, foot + half + up, foot - half + up]
        faces.append(range(start, start + 4))
        # Every other card mirrored, so the same twigs are not seen twice side by side.
        u0, u1 = (left, right) if n % 2 == 0 else (right, left)
        uvs += [(u0, low), (u1, low), (u1, high), (u0, high)]
        tilt = [(-half.normalized() * 0.35 + Vector((0, 0, 1))).normalized(), (half.normalized() * 0.35 + Vector((0, 0, 1))).normalized()]
        normals += [tilt[0], tilt[1], tilt[1], tilt[0]]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    layer = mesh.uv_layers.new(name="UVMap")
    for loop in mesh.loops:
        layer.data[loop.index].uv = uvs[loop.vertex_index]
    mesh.normals_split_custom_set_from_vertices(normals)
    # Red: how far the tips sway in the wind (the foot stands still).
    colour = mesh.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i in range(len(verts)):
        colour.data[i].color = (0.25 if i % 4 > 1 else 0, 0, 1 if len(places) > 1 else 0, 1)
    made = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(made)
    return made


rng = np.random.default_rng(3)
models = []
for name, (x, _, _, width, height) in SHRUBS.items():
    near = [(20, 0, 0, 1, 0), (80, 0, 0, 0.95, 0), (140, 0, 0, 1, 0)]
    # Six smaller ones round the outside, leaning outwards: the mound has a front and a back from every side.
    near += [(60 * i + rng.uniform(-12, 12), rng.uniform(-0.05, 0.05), -width * 0.2, rng.uniform(0.42, 0.78), -0.35) for i in range(6)]
    lods = [cards(f"{name}_LOD{i}", x, width, height, c) for i, c in enumerate((near, near[:3], [(0, 0, 0, 1, 0)]))]
    export(name, lods)
    models.append(lods)
    print("SHRUB", name, [2 * len(o.data.polygons) for o in lods], flush=True)

for name, (x, y) in TUFTS.items():
    export(name, [cards(f"{name}_LOD0", x, 0.17, 0.11, [(38, 0.012, 0, 1, 0.1), (-38, -0.012, 0, 0.9, 0.1)], y, 128, 128, (0.07, 0.93, 0.9))])

# The preview: each shrub from 2 m at its three detail levels, on sand.
material = bpy.data.materials.new("shrub")
material.use_nodes = True
nodes, links = material.node_tree.nodes, material.node_tree.links
texture = nodes.new("ShaderNodeTexImage")
texture.image = bpy.data.images.load(f"{out}/T_Flora_Albedo.png")
cut = nodes.new("ShaderNodeMath")
cut.operation, cut.inputs[1].default_value = "GREATER_THAN", 0.5
links.new(texture.outputs[0], nodes["Principled BSDF"].inputs["Base Color"])
links.new(texture.outputs[1], cut.inputs[0])
links.new(cut.outputs[0], nodes["Principled BSDF"].inputs["Alpha"])
nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
for i, lods in enumerate(models):
    for lod, o in enumerate(lods):
        o.data.materials.append(material)
        o.location = ((i - 1.5) * 1.15, 1.6 * lod, 0)
# Behind them the Joshua trees, up close and as far cards.
for i, lods in enumerate(crowned_trees):
    for lod, o in enumerate(lods):
        o.data.materials.append(material)
        o.location = ((i - 2) * 4.2, 9 + 7 * lod, 0)
bpy.ops.mesh.primitive_plane_add(size=80)
ground = bpy.data.materials.new("sand")
ground.use_nodes = True
ground.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.36, 0.28, 0.2, 1)
bpy.context.object.data.materials.append(ground)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy, sun.rotation_euler = 3.5, (math.radians(48), 0, math.radians(35))
camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
camera.location, camera.rotation_euler, camera.data.lens = (0, -4.6, 1.6), (math.radians(86), 0, 0), 30
scene = bpy.context.scene
for o in (sun, camera):
    scene.collection.objects.link(o)
scene.world = bpy.data.worlds.new("sky")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.6, 0.75, 1)
scene.camera, scene.render.engine = camera, "CYCLES"
scene.cycles.device, scene.cycles.samples, scene.cycles.transparent_max_bounces = "CPU", 24, 32
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = 1400, 800
scene.render.filepath = f"{out}/preview.png"
bpy.ops.render.render(write_still=True)
