"""Four more Joshua trees with their own silhouettes: JoshuaTree_F (tall, sparse), _G (wide, leaning), _H (young spear), _I (old, crooked).

  blender -b --python-exit-code 1 --python Tools/Blender/build_joshua2.py -- <T_Flora_Albedo.png> <JoshuaTree_E.fbx> <out folder> <scratch folder>

Shapes after the NPS photos joshua_2 and joshua_4 (public domain). Bark, dead leaves and crowns come from the plants' shared
texture sheet, which is only read. Same layout as build_mojave_shrubs.py: _LOD0.._LOD2 under one root, pivot at the foot,
vertex colour blue = 1 on crossed crown cards. LOD2 maps to the whole of Far_<letter>.png; far.json holds the cards' sizes.
pack_joshua_far.py then puts those pictures into the sheet.
"""
import json
import math
import sys
import bpy
import numpy as np
from mathutils import Matrix, Vector as V

sheet, tree_e, out, work = sys.argv[sys.argv.index("--") + 1:][:4]
ATLAS = 2048
SHAG, BARK, DEAD, CROWN = (644, 4, 892, 508), (900, 4, 1020, 508), (520, 520, 760, 760), (1796, 1540, 2044, 2044 - 252)
UP = V((0, 0, 1))


class Mesh:
    def __init__(self):
        self.points, self.faces = [], []

    def add(self, p, uv, n, blue=0):
        self.points.append((tuple(p), uv, tuple(n), blue))
        return len(self.points) - 1

    def build(self, name):
        made = bpy.data.meshes.new(name)
        made.from_pydata([p[0] for p in self.points], [], self.faces)
        layer, tint = made.uv_layers.new(name="UVMap"), made.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        for loop in made.loops:
            layer.data[loop.index].uv = self.points[loop.vertex_index][1]
        for i, p in enumerate(self.points):
            tint.data[i].color = (0, 0, p[3], 1)
        made.normals_split_custom_set_from_vertices([p[2] for p in self.points])
        made.validate()
        o = bpy.data.objects.new(name, made)
        bpy.context.scene.collection.objects.link(o)
        return o


def cell(c, u, v):
    return (c[0] + (c[2] - c[0]) * u) / ATLAS, (c[1] + (c[3] - c[1]) * v) / ATLAS


def curve(points, steps):
    """A smooth line (Catmull-Rom) through ``points``; returns places and directions."""
    p = [V(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    line = []
    for k in range(steps + 1):
        t = k / steps * (len(p) - 3)
        i = min(int(t), len(p) - 4)
        t -= i
        a, b, c, d = p[i:i + 4]
        line.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    ways = [(line[min(k + 1, steps)] - line[max(k - 1, 0)]).normalized() for k in range(steps + 1)]
    return line, ways


def tube(mesh, points, r0, r1, sides, steps, skin, seed, foot=False, shaggy=0.0, cap=True):
    line, ways = curve(points, steps)
    if foot:  # straight down into the ground, as wide as at the surface
        line, ways = [line[0] - UP * 0.2] + line, [UP] + ways
    side = ways[0].orthogonal().normalized()
    rings, run, lengths = [], 0, [0]
    for a, b in zip(line, line[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    for k, (p, d) in enumerate(zip(line, ways)):
        side = (side - d * side.dot(d)).normalized()
        across = d.cross(side)
        t = lengths[k] / lengths[-1]
        r = r0 + (r1 - r0) * t
        if foot:
            r *= 1 + 0.45 * math.exp(-max(p.z, 0) / 0.22)
        v = lengths[k] / 1.6 + seed * 0.37
        v = 1 - abs(v % 2 - 1)  # there and back, so the bark never stretches
        ring = []
        for i in range(sides + 1):
            a = 2 * math.pi * i / sides
            n = side * math.cos(a) + across * math.sin(a)
            lump = 1 + 0.09 * math.sin(k * 2.3 + (i % sides) * 2.1 + seed) + (shaggy * (1 if (k + i % sides) % 2 else -1))
            ring.append(mesh.add(p + n * r * lump, cell(skin, i / sides, v), n))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            mesh.faces.append((a[i], a[i + 1], b[i + 1], b[i]))
    if cap:
        tip = mesh.add(line[-1] + ways[-1] * r1 * 0.5, cell(skin, 0.5, 0.5), ways[-1])
        for i in range(sides):
            mesh.faces.append((rings[-1][i], rings[-1][i + 1], tip))
    return line, ways


def dagger(mesh, base, way, length, width, normal, rng):
    """One dead leaf: a single long triangle."""
    across = way.cross(normal).normalized() * width / 2
    u = rng.uniform(0.05, 0.8)
    a = mesh.add(base - across, cell(DEAD, u, 0.95), normal)
    b = mesh.add(base + across, cell(DEAD, u + 0.15, 0.95), normal)
    c = mesh.add(base + way * length, cell(DEAD, u + 0.07, 0.05), normal)
    mesh.faces.append((a, b, c))


def around(axis, turn):
    side = axis.orthogonal().normalized()
    return (side * math.cos(turn) + axis.cross(side) * math.sin(turn)).normalized()


def collar(mesh, tip, axis, count, length, radius, rng, back=0.3):
    """Dead leaves folded down round the branch below a crown."""
    for i in range(count):
        n = around(axis, i * 2.39996 + rng.uniform(-0.3, 0.3))
        way = (n * rng.uniform(0.35, 0.8) - axis * 0.7 - UP * 0.45).normalized()
        dagger(mesh, tip - axis * back * rng.uniform(-0.2, 1) + n * radius * 0.7, way, length * rng.uniform(0.7, 1.15), 0.055, (n + UP * 0.35).normalized(), rng)


def crown(mesh, tip, axis, wide, tall, cards, rng):
    """Crossed cards along the branch's own direction; the branch ends in the dead collar at the picture's lower edge."""
    middle = tip + axis * tall * 0.26
    first = rng.uniform(0, math.pi)
    for k in range(cards):
        half = around(axis, first + math.pi * k / cards)
        # No two cards of a crown share a size or a lean, so its outline is never one clean disc.
        w, h = wide * rng.uniform(0.86, 1.12), tall * rng.uniform(0.88, 1.1)
        lean = (axis + half * rng.uniform(-0.16, 0.16)).normalized()
        flip = -1 if rng.random() < 0.5 else 1
        ids = []
        for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            n = (half * 0.35 * s + UP + axis * 0.2).normalized()
            uv = ((CROWN[0] + 124 + 122 * s * flip) / ATLAS, (1536 + 128 + 124 * t) / ATLAS)
            ids.append(mesh.add(middle + half * s * w / 2 + lean * t * h / 2, uv, n, 1))
        mesh.faces.append(ids)


# A limb: (points, radius at the start, radius at the end, skin, crown or None); a crown: (width, height, cards, half dead?)
def tree_f(rng):
    return [
        ([(0, 0, 0), (0.05, 0.02, 1.2), (-0.03, 0.05, 2.4), (0.12, 0, 3.4)], 0.20, 0.135, BARK, None),
        ([(0.09, 0, 3.2), (0.38, 0.08, 4.2), (0.22, 0.18, 5.2), (0.42, 0.12, 6.0)], 0.13, 0.07, SHAG, (0.86, 1.4, 4, 0)),
        ([(-0.02, 0.04, 2.1), (-0.75, -0.15, 2.55), (-1.4, -0.3, 3.4), (-1.42, -0.35, 4.35)], 0.115, 0.065, SHAG, (0.92, 0.8, 3, 0)),
        ([(0.2, 0.03, 3.6), (0.95, -0.3, 3.85), (1.5, -0.5, 4.6), (1.42, -0.45, 5.45)], 0.105, 0.065, SHAG, (0.72, 1.2, 3, 0)),
        ([(0.3, 0.14, 4.7), (-0.3, 0.4, 5.0), (-0.62, 0.6, 5.7)], 0.085, 0.055, SHAG, (0.74, 0.6, 3, 0)),
        ([(1.3, -0.42, 4.2), (1.9, -0.1, 4.25), (2.25, 0.05, 4.6)], 0.07, 0.045, SHAG, (0.5, 0.5, 2, 1)),
        ([(0.06, 0, 2.9), (0.1, 0.75, 3.2), (0.45, 1.3, 4.05)], 0.1, 0.06, SHAG, (0.78, 1.0, 3, 0)),
    ]


def tree_g(rng):
    limbs = [([(0, 0, 0), (0.22, 0, 0.55), (0.5, 0.05, 0.95), (0.74, 0.05, 1.2)], 0.27, 0.16, BARK, None)]
    root = V((0.7, 0.05, 1.2))
    for turn, reach, rise, forks in ((-12, 1.55, 0.8, 3), (48, 1.1, 1.5, 2), (118, 1.2, 1.25, 3), (182, 1.7, 0.9, 3), (242, 0.85, 1.75, 2), (300, 1.25, 1.2, 3)):
        a = math.radians(turn)
        way = V((math.cos(a), math.sin(a), 0))
        start = root - UP * rng.uniform(0, 0.25) - (V((0.3, 0, 0.15)) if turn == 182 else V())
        end = start + way * reach + UP * rise
        limbs.append(([start, start + way * reach * 0.55 + UP * rise * 0.22, end], 0.14, 0.095, SHAG, None))
        for f in range(forks):
            b = a + (f - (forks - 1) / 2) * 1.25 + rng.uniform(-0.2, 0.2)
            out_, length, high = V((math.cos(b), math.sin(b), 0)), rng.uniform(0.4, 0.75), rng.uniform(0.35, 1.25)
            bad = 1 if rng.random() < 0.16 else 0
            size = rng.uniform(0.58, 0.95) * (0.75 if bad else 1)
            limbs.append(([end - way * 0.1 - UP * 0.08, end + out_ * length * 0.7 + UP * high * 0.3, end + out_ * length + UP * high], 0.088, 0.058, SHAG,
                          (size, size * rng.uniform(0.75, 1.55), int(rng.integers(2, 5)), bad)))
    return limbs


def tree_h(rng):
    return [
        ([(0, 0, 0), (0.04, 0.02, 0.8), (-0.02, 0, 1.6), (0.05, 0.02, 2.25)], 0.12, 0.10, SHAG, (1.05, 1.4, 4, 0)),
        ([(0.0, 0, 1.3), (0.3, -0.1, 1.5), (0.42, -0.14, 1.95)], 0.09, 0.07, SHAG, (0.66, 0.75, 3, 0)),
    ]


def tree_i(rng):
    return [
        ([(0, 0, 0), (0.2, 0.05, 0.8), (0.02, 0.1, 1.7), (-0.42, 0, 2.5), (-0.3, -0.05, 3.2)], 0.29, 0.17, BARK, None),
        ([(-0.36, -0.03, 2.95), (0.15, 0.1, 3.7), (0.05, 0.2, 4.5), (0.6, 0.15, 5.25)], 0.15, 0.08, SHAG, (0.95, 1.3, 4, 0)),
        ([(0.06, 0.16, 4.2), (-0.45, 0.35, 4.6), (-0.6, 0.3, 5.2)], 0.09, 0.06, SHAG, (0.84, 0.62, 3, 0)),
        ([(0.2, 0.2, 4.75), (0.75, 0.55, 4.7), (1.2, 0.7, 4.95)], 0.08, 0.055, SHAG, (0.62, 0.75, 3, 0)),
        # A heavy arm that sank under its own weight and turned up again.
        ([(-0.4, 0, 2.6), (-1.15, -0.25, 3.05), (-1.95, -0.35, 2.75), (-2.3, -0.3, 3.3)], 0.13, 0.065, SHAG, (1.0, 0.8, 3, 0)),
        ([(-1.3, -0.28, 3.02), (-1.5, -0.6, 3.5), (-1.3, -0.8, 4.0)], 0.08, 0.055, SHAG, (0.7, 1.15, 3, 0)),
        ([(-1.85, -0.35, 2.8), (-2.25, -0.65, 2.45), (-2.5, -0.85, 2.5)], 0.06, 0.045, SHAG, (0.46, 0.46, 2, 1)),
        ([(-0.3, -0.02, 3.1), (-0.65, 0.35, 3.8), (-1.0, 0.6, 4.3)], 0.1, 0.06, SHAG, (0.66, 0.7, 2, 0)),
        # The dead arm: bare, grey, snapped off.
        ([(0.08, 0.08, 1.45), (0.7, -0.15, 1.95), (1.15, -0.2, 2.65), (1.72, -0.1, 2.95)], 0.13, 0.075, BARK, "broken"),
    ]


TREES = {"F": (tree_f, 61), "G": (tree_g, 74), "H": (tree_h, 83), "I": (tree_i, 92)}
SHAPE = {"F": (8, 7, 6, 9, 5), "G": (9, 5, 5, 4, 3), "H": (9, 7, 9, 5, 4), "I": (9, 9, 6, 7, 5)}  # trunk sides, trunk steps, arm sides, arm steps (long), LOD1 trunk sides


def model(letter, lod):
    make, seed = TREES[letter]
    limbs = make(np.random.default_rng(seed))
    mesh, rng = Mesh(), np.random.default_rng(seed + 1)
    ts, tn, ls, ln, ts1 = SHAPE[letter]
    for i, (points, r0, r1, skin, head) in enumerate(limbs):
        length = sum((V(b) - V(a)).length for a, b in zip(points, points[1:]))
        if lod == 0:
            sides, steps = (ts, tn) if i == 0 else (ls, max(3, min(ln, round(length / 0.33))))
        else:
            sides, steps = (ts1 + 1, max(4, tn - 3)) if i == 0 else (4, max(2, min(3 if letter == "G" else 5, round(length / 0.55))))
        line, ways = tube(mesh, points, r0, r1, sides, steps, skin, i + seed, foot=i == 0, shaggy=0.05 if skin is SHAG and lod == 0 else 0,
                          cap=not isinstance(head, tuple))  # a crown covers the open end
        if head is None:
            continue
        tip, way = line[-1], ways[-1]
        if head == "broken":
            for k in range(7 if lod == 0 else 3):
                n = around(way, k * 2.4)
                dagger(mesh, tip + n * r1 * 0.6 - way * 0.05, (way + n * rng.uniform(-0.25, 0.3)).normalized(), rng.uniform(0.12, 0.34), 0.06, (n + UP * 0.3).normalized(), rng)
            continue
        wide, tall, cards, bad = head
        axis = (way + UP * 0.25).normalized()
        crown(mesh, tip, axis, wide, tall, cards if lod == 0 else 2, np.random.default_rng(seed * 100 + i))
        collar(mesh, tip, axis, (26 if bad else 12) if lod == 0 else (9 if bad else 2 if letter == "G" else 4), wide * (0.62 if bad else 0.45), r1, rng, 0.32 if bad else 0.22)
        if letter == "H":
            skirt(mesh, line, ways, (r0, r1), (560 if i == 0 else 110) if lod == 0 else (230 if i == 0 else 40), 0.72 if i == 0 else 0.4, 0.5 if i == 0 else 0, rng)
    if letter == "F":  # its leader keeps a short beard of dead leaves
        line, ways = curve(limbs[1][0], 8)
        skirt(mesh, line, ways, (0.12, 0.07), 60 if lod == 0 else 16, 0.36, 0, rng, first=0.72)
    return mesh.build(f"JoshuaTree_{letter}_LOD{lod}x")


def skirt(mesh, line, ways, radii, count, length, clear, rng, first=0.0):
    """Hanging dead leaves along a stem, thicker and longer towards the crown; none below ``clear`` metres."""
    for i in range(count):
        t = first + (1 - first) * ((i + 0.5) / count) ** 0.8
        k = min(int(t * (len(line) - 1)), len(line) - 2)
        s = t * (len(line) - 1) - k
        p, d = line[k].lerp(line[k + 1], s), ways[k]
        if p.z < clear:
            continue
        n = around(d, i * 2.39996 + rng.uniform(-0.4, 0.4))
        r = radii[0] + (radii[1] - radii[0]) * t
        way = (n * rng.uniform(0.2, 0.62) - d * 0.55 - UP * 0.5).normalized()
        long = min(length * rng.uniform(0.6, 1.1) * (0.65 + 0.35 * t), p.z / 0.9)
        dagger(mesh, p + n * r * 0.9, way, long, rng.uniform(0.05, 0.085), (n + UP * 0.3).normalized(), rng)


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
    bpy.data.images.remove(image)


def bleed(a, steps=48):
    """Carries the tree's own colours into the cut-away pixels, so its edges have no halo in the mipmaps."""
    have = (a[..., 3] > 0.3).astype(np.float32)
    rgb = a[..., :3] * have[..., None]
    mean = rgb.sum((0, 1)) / max(have.sum(), 1)
    for _ in range(steps):
        big, some = np.pad(rgb, ((1, 1), (1, 1), (0, 0))), np.pad(have, 1)
        total = sum(big[1 + y:big.shape[0] - 1 + y, 1 + x:big.shape[1] - 1 + x] for y in (-1, 0, 1) for x in (-1, 0, 1))
        n = sum(some[1 + y:some.shape[0] - 1 + y, 1 + x:some.shape[1] - 1 + x] for y in (-1, 0, 1) for x in (-1, 0, 1))
        fill = (have == 0) & (n > 0)
        rgb[fill], have[fill] = total[fill] / n[fill][:, None], 1
    rgb[have == 0] = mean
    return np.dstack([rgb, a[..., 3]])


def material(name, path, lit):
    """Cut-out from the picture; crossed crown cards (blue = 1) vanish while seen edge-on, as in the game's shader."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    nodes.clear()

    def node(kind, op=None, **values):
        n = nodes.new(kind)
        if op:
            n.operation = op
        for k, v in values.items():
            n.inputs[int(k[1:])].default_value = v
        return n
    texture = node("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(path, check_existing=True)
    space, tint, parts = node("ShaderNodeNewGeometry"), node("ShaderNodeVertexColor"), node("ShaderNodeSeparateColor")
    tint.layer_name = "Col"
    links.new(tint.outputs[0], parts.inputs[0])
    dot, size, edge = node("ShaderNodeVectorMath", "DOT_PRODUCT"), node("ShaderNodeMath", "ABSOLUTE"), node("ShaderNodeMath", "LESS_THAN", _1=0.3)
    links.new(space.outputs["True Normal"], dot.inputs[0])
    links.new(space.outputs["Incoming"], dot.inputs[1])
    links.new(dot.outputs["Value"], size.inputs[0])
    links.new(size.outputs[0], edge.inputs[0])
    hide, keep, cut, alpha = node("ShaderNodeMath", "MULTIPLY"), node("ShaderNodeMath", "SUBTRACT", _0=1.0), node("ShaderNodeMath", "GREATER_THAN", _1=0.5), node("ShaderNodeMath", "MULTIPLY")
    links.new(edge.outputs[0], hide.inputs[0])
    links.new(parts.outputs[2], hide.inputs[1])
    links.new(hide.outputs[0], keep.inputs[1])
    links.new(texture.outputs[1], cut.inputs[0])
    links.new(cut.outputs[0], alpha.inputs[0])
    links.new(keep.outputs[0], alpha.inputs[1])
    mix, clear, end = node("ShaderNodeMixShader"), node("ShaderNodeBsdfTransparent"), node("ShaderNodeOutputMaterial")
    # Plain colour with a little roundness for the far pictures (the game's sun does the rest), a stronger sun for the preview.
    low, more = (0.45, 0.75) if lit else (0.74, 0.32)
    skin, sun, shade, colour = node("ShaderNodeEmission"), node("ShaderNodeVectorMath", "DOT_PRODUCT"), node("ShaderNodeMath", "MULTIPLY_ADD", _1=more, _2=low), node("ShaderNodeVectorMath", "SCALE")
    sun.inputs[1].default_value = V((-0.45, -0.45, 0.77))
    # The normal as stored: Blender turns it round on back faces, the game does not.
    side, turned, above = node("ShaderNodeMath", "MULTIPLY_ADD", _1=-2.0, _2=1.0), node("ShaderNodeMath", "MULTIPLY"), node("ShaderNodeMath", "MAXIMUM", _1=0.0)
    links.new(space.outputs["Backfacing"], side.inputs[0])
    links.new(space.outputs["Normal"], sun.inputs[0])
    links.new(sun.outputs["Value"], turned.inputs[0])
    links.new(side.outputs[0], turned.inputs[1])
    links.new(turned.outputs[0], above.inputs[0])
    links.new(above.outputs[0], shade.inputs[0])
    links.new(texture.outputs[0], colour.inputs[0])
    links.new(shade.outputs[0], colour.inputs["Scale"])
    links.new(colour.outputs[0], skin.inputs[0])
    links.new(alpha.outputs[0], mix.inputs[0])
    links.new(clear.outputs[0], mix.inputs[1])
    links.new(skin.outputs[0], mix.inputs[2])
    links.new(mix.outputs[0], end.inputs[0])
    return m


def shrink(a, w, h):
    """Area average to w x h, colours weighted by alpha."""
    a = a.astype(np.float64)
    a[..., :3] *= a[..., 3:]
    for axis, n in ((0, h), (1, w)):
        cuts = np.arange(n) * a.shape[axis] // n
        counts = np.diff(np.append(cuts, a.shape[axis])).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
        a = np.add.reduceat(a, cuts, axis) / counts
    a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
    return a.astype(np.float32)


def far(letter, near, plain):
    co = np.array([v.co[:] for v in near.data.vertices])
    width, height = 2.06 * np.abs(co[:, 0]).max(), co[:, 2].max() * 1.02
    near.data.materials.append(plain)
    for o in scene.objects:
        o.hide_render = o is not near
    camera.data.type, camera.location, camera.rotation_euler = "ORTHO", (0, -20, height / 2), (math.pi / 2, 0, 0)
    camera.data.ortho_scale, scene.render.film_transparent = max(width, height), True
    k = 1536 / max(width, height)
    scene.render.resolution_x, scene.render.resolution_y = round(width * k), round(height * k)
    scene.cycles.samples, scene.render.filepath = 4, f"{work}/far_raw.png"
    bpy.ops.render.render(write_still=True)
    picture = shrink(pixels(f"{work}/far_raw.png"), 256, 512)
    # A thin arm covers less than half a pixel here and would be cut away.
    alpha = np.clip((picture[..., 3] - 0.36) * 1.8 + 0.5, 0, 1) * (picture[..., 3] > 0.05)
    write(bleed(np.dstack([picture[..., :3], alpha])), f"{out}/Far_{letter}.png")
    near.data.materials.clear()
    mesh = Mesh()
    for across in (V((1, 0, 0)), V((0, 1, 0))):
        mesh.faces.append([mesh.add(across * s * width / 2 + UP * height * t, ((s + 1) / 2, t), (across * 0.35 * s + UP).normalized()) for s, t in ((-1, 0), (1, 0), (1, 1), (-1, 1))])
    return mesh.build(f"JoshuaTree_{letter}_LOD2x"), {"width": round(width, 3), "height": round(height, 3)}


def export(name, lods):
    root = bpy.data.objects.new(name, None)
    scene.collection.objects.link(root)
    bpy.ops.object.select_all(action="DESELECT")
    for i, o in enumerate(lods):
        o.parent, o.name, o.data.name, o.hide_render = root, f"{name}_LOD{i}", f"{name}_LOD{i}", False
        o.select_set(True)
    root.select_set(True)
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(filepath=f"{out}/{name}.fbx", use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH", "EMPTY"}, mesh_smooth_type="FACE",
                             add_leaf_bones=False, path_mode="STRIP", colors_type="LINEAR")


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
scene.collection.objects.link(camera)
scene.camera, scene.render.engine = camera, "CYCLES"
scene.cycles.device, scene.cycles.transparent_max_bounces = "CPU", 24
scene.cycles.max_bounces = 2
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.color_mode = "RGBA"

plain, lit = material("plain", sheet, False), material("lit", sheet, True)
trees, sizes = {}, {}
for letter in TREES:
    lods = [model(letter, 0), model(letter, 1)]
    card, sizes[f"Far_{letter}.png"] = far(letter, lods[0], plain)
    lods.append(card)
    export(f"JoshuaTree_{letter}", lods)
    trees[letter] = lods
    co = np.array([v.co[:] for v in lods[0].data.vertices])
    print("JOSHUA", letter, "triangles", [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in lods], "low", co.min(0).round(2), "high", co.max(0).round(2), flush=True)
json.dump(sizes, open(f"{out}/far.json", "w"), indent=2)

before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=tree_e)
trees["E"] = sorted((o for o in set(bpy.data.objects) - before if o.type == "MESH"), key=lambda o: o.name)

# The preview: one strip per detail level, all at the same scale, E last.
bpy.ops.mesh.primitive_plane_add(size=200)
ground = bpy.context.object
sand = bpy.data.materials.new("sand")
sand.use_nodes = True
sand.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.42, 0.31, 0.21, 1)
ground.data.materials.append(sand)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy, sun.rotation_euler = 3.6, (math.radians(45), 0, math.radians(-35))
scene.collection.objects.link(sun)
scene.world = bpy.data.worlds.new("sky")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.56, 0.8, 1)
for letter, lods in trees.items():
    for lod, o in enumerate(lods):
        o.data.materials.clear()
        o.data.materials.append(lit if letter == "E" or lod < 2 else material(letter, f"{out}/Far_{letter}.png", True))
camera.data.type, camera.data.lens = "PERSP", 50
camera.location, camera.rotation_euler = (0, -31, 1.6), (math.radians(94), 0, 0)
scene.render.film_transparent = False
scene.cycles.samples = 20
scene.render.resolution_x, scene.render.resolution_y = 1500, 620
strips = []
for lod in range(3):
    for x, letter in zip((-7.8, -2.6, 1.4, 5.2, 8.6), "FGHIE"):
        for i, o in enumerate(trees[letter]):
            o.parent.location, o.hide_render = (x, 0.05 * x, 0), i != lod
    ground.hide_render = sun.hide_render = False
    scene.render.filepath = f"{work}/strip.png"
    bpy.ops.render.render(write_still=True)
    strips.append(pixels(f"{work}/strip.png"))
write(np.vstack(strips[::-1]), f"{out}/preview.png")
