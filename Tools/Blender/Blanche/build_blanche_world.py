"""Builds the Blanche "white linen" world as a realistic Blender look scene (Cycles), and renders it.

Run:  blender -b -P Tools/Blender/Blanche/build_blanche_world.py -- <sheets folder> <output .blend> <render folder> [view[:width:samples] ...]
Metres, Z up. The visitor stands at the origin and looks along +Y (Unity: +Z). The bottle stands at (0, 0.85, 0.96),
the same spot as in every world. Linen, wood, grass, basket and sky photos: Poly Haven, CC0 (fetch_sources.py).
"""
import math
import os
import random
import sys
import time

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, noise

sheets, blend, renders, *views = sys.argv[sys.argv.index("--") + 1:]
T0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
rng = random.Random(2009)
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "sources")
GOLDEN = math.pi * (3 - math.sqrt(5))


def collection(name, hidden=False):
    c = bpy.data.collections.new(name)
    sc.collection.children.link(c)
    return c


ENV, LINEN, TOP, HEART, BASE, KIT = (collection(n) for n in ("Environment", "Linen", "Spawn Top (rose)", "Spawn Heart (peony, violet)", "Spawn Base (sandalwood, musk)", "Kit (templates)"))

# ---------------------------------------------------------------- materials


class Mat:
    """Small helper around a Principled material."""

    def __init__(self, name, rough=0.6, spec=0.4):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.t = self.m.node_tree
        self.b = self.t.nodes["Principled BSDF"]
        self.b.inputs["Roughness"].default_value = rough
        self.b.inputs["Specular IOR Level"].default_value = spec
        self.out = self.t.nodes["Material Output"]

    def node(self, kind, **kw):
        n = self.t.nodes.new(kind)
        for k, v in kw.items():
            if k.startswith("in_"):
                n.inputs[k[3:].replace("_", " ")].default_value = v
            else:
                setattr(n, k, v)
        return n

    def link(self, a, b):
        self.t.links.new(a, b)

    def ramp(self, fac, stops):
        r = self.node("ShaderNodeValToRGB")
        el = r.color_ramp.elements
        while len(el) < len(stops):
            el.new(0.5)
        for e, (p, c) in zip(el, stops):
            e.position, e.color = p, (*c, 1)
        self.link(fac, r.inputs[0])
        return r.outputs[0]

    def color(self, socket):
        self.link(socket, self.b.inputs["Base Color"])
        return socket

    def bump(self, height, strength=0.3, distance=0.002, normal=None):
        n = self.node("ShaderNodeBump", in_Strength=strength, in_Distance=distance)
        self.link(height, n.inputs["Height"])
        if normal:
            self.link(normal, n.inputs["Normal"])
        self.link(n.outputs[0], self.b.inputs["Normal"])
        return n.outputs[0]

    def translucent(self, color, amount, normal=None):
        tr = self.node("ShaderNodeBsdfTranslucent")
        if isinstance(color, tuple):
            tr.inputs[0].default_value = (*color, 1)
        else:
            self.link(color, tr.inputs[0])
        if normal:
            self.link(normal, tr.inputs["Normal"])
        mix = self.node("ShaderNodeMixShader")
        mix.inputs[0].default_value = amount
        self.link(self.b.outputs[0], mix.inputs[1])
        self.link(tr.outputs[0], mix.inputs[2])
        self.link(mix.outputs[0], self.out.inputs[0])


def photo(k, asset, kind, vector, data=False):
    n = k.node("ShaderNodeTexImage")
    n.image = bpy.data.images.load(os.path.join(SRC, asset, "textures", f"{asset}_{kind}.jpg"), check_existing=True)
    if data:
        n.image.colorspace_settings.name = "Non-Color"
    k.link(vector, n.inputs[0])
    return n.outputs[0]


def linen():
    k = Mat("Linen", 0.85, 0.2)
    k.b.inputs["Sheen Weight"].default_value = 0.25
    uv = k.node("ShaderNodeUVMap").outputs[0]
    mp = k.node("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (2.2, 2.2, 2.2)  # the photo shows about 45 cm of cloth
    k.link(uv, mp.inputs[0])
    # The photographed linen is blue: keep its yarns, drop its colour, bring it up to washed white.
    grey = k.node("ShaderNodeRGBToBW")
    k.link(photo(k, "rough_linen", "diff_2k", mp.outputs[0]), grey.inputs[0])
    col = k.color(k.ramp(grey.outputs[0], [(0.22, (0.60, 0.585, 0.55)), (0.42, (0.84, 0.83, 0.805)), (0.62, (0.93, 0.925, 0.91))]))
    nm = k.node("ShaderNodeNormalMap", in_Strength=0.9)
    k.link(photo(k, "rough_linen", "nor_gl_2k", mp.outputs[0], True), nm.inputs["Color"])
    crease = k.node("ShaderNodeTexNoise", in_Scale=7.0, in_Detail=5.0, in_Roughness=0.55, in_Distortion=0.6)
    k.link(uv, crease.inputs[0])
    n2 = k.bump(crease.outputs[0], 0.30, 0.012, nm.outputs[0])
    k.translucent((0.96, 0.92, 0.85), 0.5, n2)
    return k.m


def wood(name, dark, light, scale=1.0, rough=0.55):
    k = Mat(name, rough, 0.35)
    co = k.node("ShaderNodeTexCoord").outputs["Object"]
    info = k.node("ShaderNodeObjectInfo").outputs["Random"]
    mp = k.node("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (22 * scale, 1.3 * scale, 22 * scale)
    k.link(co, mp.inputs[0])
    off = k.node("ShaderNodeVectorMath", operation="ADD")
    comb = k.node("ShaderNodeCombineXYZ")
    mul = k.node("ShaderNodeMath", operation="MULTIPLY")
    mul.inputs[1].default_value = 91
    k.link(info, mul.inputs[0])
    for i in range(3):
        k.link(mul.outputs[0], comb.inputs[i])
    k.link(mp.outputs[0], off.inputs[0])
    k.link(comb.outputs[0], off.inputs[1])
    grain = k.node("ShaderNodeTexNoise", in_Scale=1.0, in_Detail=8.0, in_Roughness=0.62, in_Distortion=0.9)
    k.link(off.outputs[0], grain.inputs[0])
    col = k.ramp(grain.outputs[0], [(0.32, dark), (0.52, tuple((a + b) / 2 for a, b in zip(dark, light))), (0.72, light)])
    hsv = k.node("ShaderNodeHueSaturation")
    rmap = k.node("ShaderNodeMapRange")
    rmap.inputs["To Min"].default_value, rmap.inputs["To Max"].default_value = 0.82, 1.12
    k.link(info, rmap.inputs[0])
    k.link(rmap.outputs[0], hsv.inputs["Value"])
    k.link(col, hsv.inputs["Color"])
    k.color(hsv.outputs[0])
    k.bump(grain.outputs[0], 0.3, 0.002)
    return k.m


def planks():
    k = Mat("Hinoki Deck", 0.6, 0.35)
    uv = k.node("ShaderNodeUVMap").outputs[0]
    hsv = k.node("ShaderNodeHueSaturation")
    hsv.inputs["Saturation"].default_value, hsv.inputs["Value"].default_value = 0.72, 1.55
    k.link(photo(k, "hinoki_planks", "diff_2k", uv), hsv.inputs["Color"])
    k.color(hsv.outputs[0])
    nm = k.node("ShaderNodeNormalMap", in_Strength=0.8)
    k.link(photo(k, "hinoki_planks", "nor_gl_2k", uv, True), nm.inputs["Color"])
    k.link(nm.outputs[0], k.b.inputs["Normal"])
    sep = k.node("ShaderNodeSeparateColor")
    k.link(photo(k, "hinoki_planks", "arm_2k", uv, True), sep.inputs[0])
    k.link(sep.outputs[1], k.b.inputs["Roughness"])
    return k.m


def petal(name, inner, outer, trans):
    k = Mat(name, 0.55, 0.25)
    k.b.inputs["Sheen Weight"].default_value = 0.15
    uv = k.node("ShaderNodeUVMap").outputs[0]
    sep = k.node("ShaderNodeSeparateXYZ")
    k.link(uv, sep.inputs[0])
    col = k.color(k.ramp(sep.outputs[1], [(0.0, inner), (0.85, outer)]))
    mp = k.node("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (26, 2.5, 1)
    k.link(uv, mp.inputs[0])
    veins = k.node("ShaderNodeTexNoise", in_Scale=1.0, in_Detail=3.0)
    k.link(mp.outputs[0], veins.inputs[0])
    n = k.bump(veins.outputs[0], 0.25, 0.0008)
    k.translucent(col, trans, n)
    return k.m


def leaf(name, a, b, trans=0.3, rough=0.45):
    k = Mat(name, rough, 0.4)
    info = k.node("ShaderNodeObjectInfo").outputs["Random"]
    base = k.ramp(info, [(0, a), (1, b)])
    uv = k.node("ShaderNodeUVMap").outputs[0]
    sep = k.node("ShaderNodeSeparateXYZ")
    k.link(uv, sep.inputs[0])
    mix = k.node("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    mix.inputs[0].default_value = 1
    k.link(base, mix.inputs[6])
    k.link(k.ramp(sep.outputs[1], [(0, (0.45, 0.5, 0.4)), (0.8, (1, 1, 1))]), mix.inputs[7])
    k.color(mix.outputs[2])
    k.translucent(mix.outputs[2], trans)
    return k.m


def plain(name, rgb, rough=0.6, **kw):
    k = Mat(name, rough)
    k.b.inputs["Base Color"].default_value = (*rgb, 1)
    for key, v in kw.items():
        k.b.inputs[key].default_value = v
    return k.m


def meadow():
    k = Mat("Meadow Ground", 0.95, 0.1)
    co = k.node("ShaderNodeTexCoord").outputs["Object"]
    a = k.node("ShaderNodeTexNoise", in_Scale=0.12, in_Detail=6.0)
    b = k.node("ShaderNodeTexNoise", in_Scale=9.0, in_Detail=6.0, in_Roughness=0.7)
    for n in (a, b):
        k.link(co, n.inputs[0])
    mix = k.node("ShaderNodeMix", data_type="RGBA", blend_type="MULTIPLY")
    mix.inputs[0].default_value = 0.8
    k.link(k.ramp(a.outputs[0], [(0.3, (0.13, 0.19, 0.055)), (0.7, (0.30, 0.33, 0.12))]), mix.inputs[6])
    k.link(k.ramp(b.outputs[0], [(0.3, (0.45, 0.45, 0.4)), (0.7, (1, 1, 1))]), mix.inputs[7])
    k.color(mix.outputs[2])
    k.bump(b.outputs[0], 0.7, 0.05)
    return k.m


M_LINEN = linen()
M_DECK = planks()
M_POST = wood("Pale Post", (0.54, 0.36, 0.20), (0.84, 0.66, 0.44), 0.8)
M_SANDAL = wood("Sandalwood", (0.42, 0.22, 0.11), (0.74, 0.50, 0.30), 2.2, 0.6)
M_ROSE = petal("Rose Petal", (0.74, 0.22, 0.30), (0.92, 0.62, 0.64), 0.35)
M_PEONY = petal("Peony Petal", (0.90, 0.72, 0.70), (0.94, 0.92, 0.90), 0.38)
M_VIOLET = petal("Violet Petal", (0.75, 0.65, 0.85), (0.22, 0.10, 0.50), 0.3)
M_DAISY = petal("Meadow White", (0.85, 0.85, 0.7), (0.93, 0.93, 0.92), 0.3)
M_LEAF = leaf("Flower Leaf", (0.055, 0.13, 0.04), (0.11, 0.20, 0.06))
M_GRASS = leaf("Grass", (0.10, 0.19, 0.035), (0.30, 0.36, 0.11), 0.42, 0.5)
M_TREE = leaf("Tree Leaf", (0.07, 0.13, 0.04), (0.14, 0.20, 0.07), 0.3)
M_STEM = plain("Stem", (0.12, 0.20, 0.06))
M_YELLOW = plain("Stamen", (0.85, 0.62, 0.15), 0.8)
M_BARK = plain("Bark", (0.16, 0.12, 0.09), 0.9)
M_ROPE = plain("Cotton Line", (0.78, 0.74, 0.66), 0.9)
M_GROUND = meadow()

# ---------------------------------------------------------------- mesh helpers


def add(name, verts, faces, mats, col, uvs=None, idx=None, smooth=True, loc=(0, 0, 0), rot=(0, 0, 0), scale=1.0):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    for m in mats if isinstance(mats, (list, tuple)) else [mats]:
        me.materials.append(m)
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        flat = np.empty((len(me.loops), 2), np.float32)
        vi = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", vi)
        flat[:] = np.asarray(uvs, np.float32)[vi]
        layer.data.foreach_set("uv", flat.ravel())
    if idx is not None:
        me.polygons.foreach_set("material_index", idx)
    me.polygons.foreach_set("use_smooth", [smooth] * len(me.polygons))
    me.update()
    ob = bpy.data.objects.new(name, me)
    col.objects.link(ob)
    ob.location, ob.rotation_euler = loc, rot
    ob.scale = (scale,) * 3 if isinstance(scale, (int, float)) else scale
    return ob


class Builder:
    """Collects parts with UVs and material slots into one mesh."""

    def __init__(self):
        self.v, self.f, self.uv, self.i = [], [], [], []

    def grid(self, pts, slot, uv=None):
        """pts[row][col] of Vectors."""
        o, rows, cols = len(self.v), len(pts), len(pts[0])
        for j, row in enumerate(pts):
            for i, p in enumerate(row):
                self.v.append(p)
                self.uv.append((i / max(1, cols - 1), j / (rows - 1)))
        for j in range(rows - 1):
            for i in range(cols - 1):
                a = o + j * cols + i
                self.f.append((a, a + 1, a + cols + 1, a + cols))
                self.i.append(slot)

    def tube(self, pts, radii, slot, sides=6):
        pts = [Vector(p) for p in pts]
        ring = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            a = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
            u = t.cross(a).normalized()
            w = t.cross(u)
            ring.append([p + (u * math.cos(2 * math.pi * k / sides) + w * math.sin(2 * math.pi * k / sides)) * radii[i] for k in range(sides + 1)])
        self.grid(ring, slot)

    def merge(self, other, matrix):
        o = len(self.v)
        self.v += [matrix @ v for v in other.v]
        self.uv += other.uv
        self.f += [tuple(o + k for k in f) for f in other.f]
        self.i += other.i

    def build(self, name, mats, col, **kw):
        return add(name, self.v, self.f, mats, col, self.uv, self.i, **kw)


def petal_grid(b, slot, az, r0, z0, a0, a1, length, width, wrap, ruffle, seed, rows=7, cols=7):
    """One petal: grows from (r0, z0), its angle above the horizon goes from a0 to a1, and it wraps around the axis."""
    pts, r, z = [], r0, z0
    for j in range(rows):
        v = j / (rows - 1)
        ang = a0 + (a1 - a0) * v ** 1.6
        if j:
            r += math.cos(ang) * length / (rows - 1)
            z += math.sin(ang) * length / (rows - 1)
        half = width * (0.22 + 0.78 * math.sin(min(1, v * 1.15) * math.pi * 0.5) ** 0.8) * (1 if v < 0.75 else math.sqrt(max(0.03, 1 - ((v - 0.75) / 0.262) ** 2)))
        rc = max(abs(r), width * 0.55) * wrap
        row = []
        for i in range(cols):
            s = (2 * i / (cols - 1) - 1) * half
            q = s / rc
            n = noise.noise(Vector((i * 0.55, j * 0.45, seed * 3.7))) * ruffle * v * v
            rr, lat = r - rc * (1 - math.cos(q)) + n * math.sin(ang), rc * math.sin(q)
            p = Vector((rr, lat, z + n * math.cos(ang)))
            row.append(Matrix.Rotation(az, 3, "Z") @ p)
        pts.append(row)
    b.grid(pts, slot)


def rose_head(n=88, size=0.040, slot=0):
    b = Builder()
    for k in range(n):
        t = (k / (n - 1)) ** 0.8
        tilt = math.radians(112 - 82 * t)
        petal_grid(b, slot, k * GOLDEN, 0.0010 + 0.011 * t, 0.010 - 0.009 * t, math.radians(80 - 52 * t), tilt - math.radians(rng.uniform(0, 26) * t), size * (0.62 + 0.30 * t), size * (0.17 + 0.27 * t), 1.0 + 0.45 * t, 0.007, k + rng.random())
    return b


def peony_head(slot=0, stamen=1):
    b = Builder()
    for k in range(12):  # wide guard petals
        petal_grid(b, slot, k * GOLDEN * 1.02, 0.008, 0.0, math.radians(8 + (k % 3) * 8), math.radians(38 + (k % 3) * 14), 0.074, 0.040, 1.5, 0.014, k)
    for k in range(84):  # the full, ruffled heart
        t = k / 83
        petal_grid(b, slot, k * GOLDEN, 0.002 + 0.016 * t, 0.012 - 0.006 * t, math.radians(75 - 38 * t), math.radians(100 - 45 * t + rng.uniform(-12, 12)), rng.uniform(0.036, 0.052), rng.uniform(0.010, 0.019), 1.2, 0.017, 50 + k, 6, 5)
    return b


def leaf_grid(b, slot, m, length, width, fold=0.25, droop=0.4, rows=6):
    pts = []
    for j in range(rows):
        v = j / (rows - 1)
        half = width * math.sin(math.pi * min(0.985, 0.06 + v * 0.94) ** 0.75)
        y, z = length * v, -droop * length * v * v
        pts.append([m @ Vector((s * half, y, z + abs(s) * half * fold)) for s in (-1, -0.5, 0, 0.5, 1)])
    b.grid(pts, slot)


def leaf_matrix(p, az, tilt):
    return Matrix.Translation(p) @ Matrix.Rotation(az, 4, "Z") @ Matrix.Rotation(tilt, 4, "X")


def flower_bush(name, heads, col, stems, height, spread, leaf_len, leaf_w, leaflets, head_scale):
    """A flowering plant: arching stems with leaves, heads on top."""
    b = Builder()
    for s in range(stems):
        az = s * GOLDEN + rng.uniform(-0.3, 0.3)
        out = spread * math.sqrt((s + 0.4) / stems)
        h = height * rng.uniform(0.72, 1.05) * (1 - 0.25 * (out / spread) ** 2)
        d = Vector((math.cos(az), math.sin(az), 0))
        pts = [d * out * (0.12 + 0.88 * (t / 6) ** 1.5) + Vector((0, 0, h * math.sin(t / 6 * math.pi / 2) ** 0.9)) for t in range(7)]
        b.tube(pts, [0.0042 - 0.0004 * t for t in range(7)], 1, 6)
        for t in range(1, 6):
            for side in range(3):
                p = pts[t].lerp(pts[t + 1], rng.random())
                a = az + side * 2.1 + t * 1.3 + rng.uniform(-0.4, 0.4)
                base = leaf_matrix(p, a, rng.uniform(-0.1, 0.55))
                for q in range(leaflets):
                    k = 0 if leaflets == 1 else (q - (leaflets - 1) / 2)
                    m = base @ Matrix.Translation((k * leaf_w * 0.7, leaf_len * (0.55 - 0.18 * abs(k)), 0)) @ Matrix.Rotation(-k * 0.62, 4, "Z")
                    leaf_grid(b, 2, m, leaf_len * rng.uniform(0.75, 1.1), leaf_w)
        axis = (pts[-1] - pts[-2]).normalized().lerp(Vector((0, -0.45, 0.75)), 0.45).normalized()
        q = axis.to_track_quat("Z", "Y").to_matrix().to_4x4()
        b.merge(heads[s % len(heads)], Matrix.Translation(pts[-1]) @ q @ Matrix.Rotation(rng.uniform(0, 6), 4, "Z") @ Matrix.Scale(head_scale * rng.uniform(0.78, 1.1), 4))
    return b


def instance(ob, col, loc, rz=0.0, scale=1.0, name=None):
    o = bpy.data.objects.new(name or ob.name, ob.data)
    col.objects.link(o)
    o.location, o.rotation_euler, o.scale = loc, (0, 0, rz), (scale,) * 3
    return o


def models(asset, res):
    """Imports a Poly Haven model; returns its mesh objects, kept in the kit."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, asset, f"{asset}_{res}.gltf"))
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        KIT.objects.link(o)
    return {o.name.split("_LOD")[0]: o for o in new if o.type == "MESH"}


def scatter(name, template, points, col, lo, hi):
    """Instances a template on many points (random turn and size) through one carrier mesh of small faces."""
    v, f = [], []
    for p in points:
        a, s, o = rng.uniform(0, 2 * math.pi), rng.uniform(lo, hi) / 2, len(v)
        tx, ty = rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12)
        for k in range(4):
            c, d = math.cos(a + k * math.pi / 2) * s * math.sqrt(2), math.sin(a + k * math.pi / 2) * s * math.sqrt(2)
            v.append((p[0] + c, p[1] + d, p[2] + c * tx + d * ty))
        f.append((o, o + 1, o + 2, o + 3))
    carrier = add(name, v, f, M_GRASS, col)
    carrier.instance_type = "FACES"
    carrier.use_instance_faces_scale = True
    carrier.show_instancer_for_render = False
    t = bpy.data.objects.new(name + " template", template.data)
    col.objects.link(t)
    t.parent = carrier
    return carrier


def box(name, size, loc, mat, col, bevel=0.004, rot=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, verts=bm.verts, vec=size)
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect="EDGES")
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    col.objects.link(ob)
    ob.location, ob.rotation_euler = loc, rot
    return ob


# ---------------------------------------------------------------- ground, deck

DECK_X, DECK_Y0, DECK_Y1 = 2.6, -2.2, 2.7


def ground_z(x, y):
    r = math.hypot(x, y)
    near = min(1.0, max(0.0, (r - 6) / 5))  # flat where the visitor can walk
    far = min(1.0, max(0.0, (r - 18) / 60))
    return -0.05 + near * 0.16 * noise.noise(Vector((x * 0.14, y * 0.14, 2))) + far * far * (1.2 * noise.noise(Vector((x * 0.02, y * 0.02, 5))))


v, f = [(0, 0, ground_z(0, 0))], []
RINGS, SEGS = 70, 96
for i in range(1, RINGS + 1):
    r = 170 * (i / RINGS) ** 2.1
    v += [(math.sin(2 * math.pi * j / SEGS) * r, math.cos(2 * math.pi * j / SEGS) * r, 0) for j in range(SEGS)]
v = [(x, y, ground_z(x, y)) for x, y, _ in v]
f += [(0, 1 + (j + 1) % SEGS, 1 + j) for j in range(SEGS)]
for i in range(1, RINGS):
    for j in range(SEGS):
        a, b_ = 1 + (i - 1) * SEGS + j, 1 + (i - 1) * SEGS + (j + 1) % SEGS
        f.append((a, b_, b_ + SEGS, a + SEGS))
add("Meadow", v, f, M_GROUND, ENV)

x = -DECK_X
while x < DECK_X - 0.01:
    joint = rng.uniform(-1.2, 1.6)
    for y0, y1 in ((DECK_Y0, joint - 0.003), (joint + 0.003, DECK_Y1)):
        o = box("Deck Board", (0.138, y1 - y0, 0.028), (x + 0.0715, (y0 + y1) / 2, -0.014 + rng.uniform(-0.001, 0.001)), M_DECK, ENV, 0.003)
        # Each board shows one of the photo's 13 planks (1.8 m of wood), starting anywhere along it.
        row, start = rng.randrange(13), rng.random()
        uvl = o.data.uv_layers.new(name="UVMap")
        for loop in o.data.loops:
            co = o.data.vertices[loop.vertex_index].co
            uvl.data[loop.index].uv = (start + co.y / 1.8, (row + 0.5 + 0.88 * (co.x + co.z * 0.2) / 0.138) / 13)
    x += 0.143
box("Deck Edge", (2 * DECK_X + 0.02, 0.03, 0.06), (0, DECK_Y1 + 0.017, -0.034), M_POST, ENV)

# ---------------------------------------------------------------- washing lines

LINE_Z = 2.12


def washing_line(a, b, hung):
    a, b = Vector(a), Vector(b)
    along = (b - a).normalized()
    side = Vector((-along.y, along.x, 0))
    span = (b - a).length
    for p in (a, b):
        g = ground_z(p.x, p.y) - 0.1
        box("Line Post", (0.075, 0.075, LINE_Z + 0.1 - g), (p.x, p.y, (LINE_Z + 0.1 + g) / 2), M_POST, LINEN, 0.008, (0, 0, math.atan2(along.y, along.x)))
        box("Line Arm", (0.05, 0.62, 0.06), (p.x, p.y, LINE_Z + 0.02), M_POST, LINEN, 0.006, (0, 0, math.atan2(along.y, along.x)))

    def at(d):
        t = d / span
        return a + along * d + Vector((0, 0, LINE_Z - 0.10 * 4 * t * (1 - t)))

    rope = Builder()
    rope.tube([at(span * k / 24) for k in range(25)], [0.0032] * 25, 0, 6)
    rope.build("Line", [M_ROPE], LINEN)
    for variant, centre, flip in hung:
        d = np.load(os.path.join(sheets, f"sheet_{variant}.npz"))
        co = d["co"].copy()
        verts = []
        for px, py, pz in co:
            px *= flip
            top = at(centre + px)
            verts.append(top + side * float(py) * flip + Vector((0, 0, float(pz) - 0.002)))
        faces = [tuple(q) if flip > 0 else tuple(q[::-1]) for q in d["faces"].tolist()]
        s = add("Linen Sheet " + variant, verts, faces, M_LINEN, LINEN, d["uv"])
        sub = s.modifiers.new("Smooth", "SUBSURF")
        sub.levels, sub.render_levels = 0, 1
        # A hem: the folded edge is thicker, and it reads as real cloth up close.
        sol = s.modifiers.new("Thickness", "SOLIDIFY")
        sol.thickness = 0.0012
        for px in d["pegs"]:
            c = at(centre + float(px) * flip)
            for k in (-1, 1):
                box("Peg", (0.011, 0.008, 0.075), c + side * 0.0075 * k + Vector((0, 0, -0.012)), M_POST, LINEN, 0.002, (0.10 * k, 0, math.atan2(along.y, along.x)))


washing_line((-4.6, 3.2, 0), (-1.45, 5.4, 0), [("a", 1.35, 1), ("d", 3.02, -1)])
washing_line((1.35, 4.4, 0), (4.5, 2.0, 0), [("b", 0.98, 1), ("a", 2.95, -1)])
washing_line((-3.2, 7.4, 0), (3.4, 7.9, 0), [("c", 1.55, 1), ("b", 5.2, -1)])
washing_line((-4.9, -1.6, 0), (-5.2, 1.4, 0), [("c", 1.5, -1)])

# ---------------------------------------------------------------- the bottle's stand (same place in every world)

stand = box("Bottle Stand (Return Rock)", (0.36, 0.36, 0.96), (0, 0.85, 0.48), M_POST, ENV, 0.012)
runner = Builder()  # a small linen cloth over the stand
N = 28
pts = []
for j in range(N + 1):
    row = []
    for i in range(N + 1):
        a, b_ = (i / N - 0.5) * 0.62, (j / N - 0.5) * 0.62
        half = 0.186
        ox, oy = max(0, abs(a) - half), max(0, abs(b_) - half)
        drop = math.hypot(ox, oy)
        px = math.copysign(min(abs(a), half) + 0.10 * ox + 0.018 * (oy > 0) * math.sin(b_ * 60 + a * 25) * min(1, ox * 9), a)
        py = math.copysign(min(abs(b_), half) + 0.10 * oy + 0.012 * min(1, oy * 9) * math.sin(a * 48), b_)
        row.append(Vector((px, 0.85 + py, 0.9615 - drop * 0.97 + 0.0008 * noise.noise(Vector((a * 20, b_ * 20, 1))))))
    pts.append(row)
runner.grid(pts, 0)
r_ob = runner.build("Stand Cloth", [M_LINEN], ENV)
r_ob.modifiers.new("Smooth", "SUBSURF").render_levels = 1

glass = plain("Bottle Glass", (0.97, 0.98, 0.97), 0.02, **{"Transmission Weight": 1.0, "IOR": 1.46})
liquid = plain("Bottle Liquid", (0.98, 0.97, 0.90), 0.02, **{"Transmission Weight": 1.0, "IOR": 1.36})
black = plain("Bottle Cap", (0.012, 0.012, 0.013), 0.12)
paper = plain("Bottle Label", (0.90, 0.90, 0.885), 0.7)


def lathe(name, prof, mat, loc, segs=64):
    b = Builder()
    b.grid([[Vector((r * math.cos(2 * math.pi * k / segs), r * math.sin(2 * math.pi * k / segs), z)) for k in range(segs + 1)] for r, z in prof], 0)
    return b.build(name, [mat], ENV, loc=loc)


# Sizes from Docs/validation (Mojave Ghost bottle, 90.2 mm tall): the BYREDO bottle shape is the same for Blanche.
BOTTLE = (0, 0.85, 0.9635)
lathe("Glass", [(0, 0), (0.0275, 0), (0.0300, 0.002), (0.0303, 0.005), (0.0303, 0.050), (0.0285, 0.0545), (0.017, 0.056), (0, 0.056)], glass, BOTTLE)
lathe("Liquid", [(0, 0.006), (0.0262, 0.006), (0.0272, 0.008), (0.0272, 0.044), (0, 0.044)], liquid, BOTTLE)
cap = [(0, 0.0563), (0.0172, 0.0563), (0.0176, 0.058), (0.0176, 0.0726)] + [(0.0176 * math.cos(t), 0.0726 + 0.0176 * math.sin(t)) for t in np.linspace(0.1, math.pi / 2, 14)]
lathe("Cap", cap, black, BOTTLE)
lab = Builder()
lab.grid([[Vector((0.03045 * math.sin(a), -0.03045 * math.cos(a), z)) for a in np.linspace(-1.05, 1.05, 24)] for z in (0.010, 0.045)], 0)
lab.build("Label", [paper], ENV, loc=BOTTLE)
black_ink = plain("Ink", (0.03, 0.03, 0.03), 0.6)
font_path = os.path.join(os.path.dirname(__file__), "..", "..", "..", "Assets", "Perfume", "Fonts", "Jost-Variable.ttf")
for body, size, z in (("BYREDO", 0.0034, 0.0375), ("BLANCHE", 0.0052, 0.0265), ("EAU DE PARFUM", 0.0020, 0.0150)):
    c = bpy.data.curves.new(body, "FONT")
    c.body, c.size, c.align_x, c.align_y, c.space_character = body, size, "CENTER", "CENTER", 1.18
    if os.path.exists(font_path):
        c.font = bpy.data.fonts.load(font_path, check_existing=True)
    c.materials.append(black_ink)
    o = bpy.data.objects.new("Text " + body, c)
    KIT.objects.link(o)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bpy.data.objects.remove(o)
    for vert in me.vertices:
        a = vert.co.x / 0.0306
        vert.co = (0.0306 * math.sin(a), -0.0306 * math.cos(a), vert.co.y + z)
    t = bpy.data.objects.new("Text " + body, me)
    ENV.objects.link(t)
    t.location = BOTTLE

# ---------------------------------------------------------------- flowers

roses = [rose_head(), rose_head(76, 0.036)]
peonies = [peony_head(), peony_head()]
rose_bush = [flower_bush(f"Rose Bush {k}", roses, KIT, 11, 0.95, 0.42, 0.055, 0.017, 5, 1.0).build(f"Rose Bush {k}", [M_ROSE, M_STEM, M_LEAF], KIT) for k in range(2)]
peony_bush = [flower_bush(f"Peony {k}", peonies, KIT, 9, 0.72, 0.40, 0.13, 0.021, 3, 1.0).build(f"Peony {k}", [M_PEONY, M_STEM, M_LEAF], KIT) for k in range(2)]

violet = Builder()
for s in range(16):
    az, rad = s * GOLDEN, 0.10 * math.sqrt(s / 16)
    p = Vector((math.cos(az) * rad, math.sin(az) * rad, 0))
    if s % 2:
        top = p * 1.5 + Vector((0, 0, rng.uniform(0.07, 0.11)))
        violet.tube([p, p.lerp(top, 0.6) + Vector((0, 0, 0.012)), top], [0.0012] * 3, 1, 5)
        face = leaf_matrix(top, az - math.pi / 2, math.radians(20))
        for q, (ang, ln) in enumerate(((-2.2, 0.010), (-0.75, 0.011), (0.0, 0.012), (0.75, 0.011), (2.2, 0.010))):
            m = face @ Matrix.Rotation(math.radians(80), 4, "X") @ Matrix.Rotation(ang, 4, "Z")
            leaf_grid(violet, 0, m, ln * 1.25, ln * 0.55, 0.15, -0.15, 5)
    else:
        for q in range(2):
            leaf_grid(violet, 2, leaf_matrix(p + Vector((0, 0, 0.03 + 0.015 * q)), az + q * 1.6, 0.35), 0.055, 0.024, 0.35, 0.5)
violet_ob = violet.build("Violet", [M_VIOLET, M_STEM, M_LEAF], KIT)

for k, (px, py, s) in enumerate(((-3.0, 1.35, 1.0), (-2.95, 0.45, 0.9), (-3.15, 2.15, 0.85), (-1.9, 3.1, 0.8))):
    instance(rose_bush[k % 2], TOP, (px, py, ground_z(px, py)), k * 1.9, s, "Rose Centifolia")
for k, (px, py, s) in enumerate(((2.95, 1.2, 1.05), (3.05, 0.3, 0.95), (2.75, 2.35, 1.0), (1.15, 3.15, 0.9), (0.45, 3.25, 0.75), (3.6, 1.7, 1.0))):
    instance(peony_bush[k % 2], HEART, (px, py, ground_z(px, py)), k * 2.3, s, "Peony")
for k in range(16):
    px, py = rng.uniform(-1.6, 1.0), rng.uniform(2.82, 3.25)
    instance(violet_ob, HEART, (px, py, ground_z(px, py)), rng.uniform(0, 6), rng.uniform(0.9, 1.4), "Violet")

# Sandalwood pieces and folded linen on a low bench, right of the visitor.
bench = (1.35, 1.55)
box("Bench", (0.95, 0.36, 0.045), (*bench, 0.45), M_POST, ENV, 0.006, (0, 0, -0.5))
for sx in (-0.38, 0.38):
    c, s_ = math.cos(-0.5), math.sin(-0.5)
    box("Bench Leg", (0.05, 0.30, 0.43), (bench[0] + sx * c, bench[1] + sx * s_, 0.215), M_POST, ENV, 0.006, (0, 0, -0.5))
def folded(k, size, loc, rz):
    """One folded sheet: a soft slab whose front shows the layers of the fold."""
    b, n = Builder(), 26
    ring = []
    for i in range(n + 1):
        a = 2 * math.pi * i / n
        c, s_ = math.cos(a), math.sin(a)
        ring.append((math.copysign(abs(c) ** 0.16, c) * size[1] / 2, math.copysign(abs(s_) ** 0.75, s_) * size[2] / 2))
    rows = []
    for j in range(25):
        t = j / 24 * 2 - 1
        end = (1 - abs(t) ** 14) ** 0.5 if abs(t) < 1 else 0.0
        row = []
        for y, z in ring:
            w = noise.noise(Vector((t * 2.2, y * 9, k * 5.1)))
            row.append(Vector((t * size[0] / 2 + 0.003 * w, y * (0.985 + 0.02 * w), z * (0.25 + 0.75 * end) + 0.0045 * w + 0.003 * noise.noise(Vector((t * 7, y * 30, k))))))
        rows.append(row)
    b.grid(rows, 0)
    o = b.build("Folded Linen", [M_LINEN], BASE, loc=loc, rot=(0, 0, rz))
    uvl = o.data.uv_layers[0]
    for loop in o.data.loops:
        co = o.data.vertices[loop.vertex_index].co
        uvl.data[loop.index].uv = (co.x + k * 0.3, co.y + co.z)
    return o


pile_z = 0.4725
for k, th in enumerate((0.046, 0.034, 0.042, 0.030)):
    folded(k, (0.35 + rng.uniform(-0.02, 0.015), 0.26 + rng.uniform(-0.015, 0.01), th), (bench[0] - 0.20 + rng.uniform(-0.008, 0.008), bench[1] + 0.11 + rng.uniform(-0.008, 0.008), pile_z + th / 2), -0.5 + rng.uniform(-0.07, 0.07))
    pile_z += th * 0.94

# A wicker basket with crumpled, just washed linen on the deck.
basket = models("wicker_basket_01", "2k")["wicker_basket_01"]
BX, BY, BS = -1.10, 2.05, 1.45
instance(basket, ENV, (BX, BY, 0.0), 0.35, BS, "Wicker Basket")
d = np.load(os.path.join(sheets, "heap.npz"))
heap_ob = add("Washed Linen in Basket", d["co"], d["faces"].tolist(), M_LINEN, ENV, d["uv"], loc=(BX, BY, 0.0), rot=(0, 0, 0.35))
heap_ob.modifiers.new("Smooth", "SUBSURF").render_levels = 1

for k, (dx, dy, rz, ln) in enumerate(((0.16, -0.10, 0.3, 0.16), (0.24, -0.06, -0.5, 0.13), (0.20, -0.10, 1.2, 0.12))):
    box("Sandalwood", (0.035, ln, 0.028), (bench[0] + dx, bench[1] + dy, 0.488 + (0.029 if k == 2 else 0)), M_SANDAL, BASE, 0.0025, (0, 0, rz))

# ---------------------------------------------------------------- grass, meadow flowers, trees


def tuft(name, blades, length, spread):
    b = Builder()
    for _ in range(blades):
        a, lean, ln = rng.uniform(0, 6.28), rng.uniform(0.15, 0.75), length * rng.uniform(0.5, 1.1)
        p = Vector((rng.gauss(0, spread), rng.gauss(0, spread), 0))
        d, w = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)) * rng.uniform(0.0016, 0.0030)
        rows = []
        for j in range(5):
            t = j / 4
            c = p + d * ln * lean * t * t + Vector((0, 0, ln * (t - 0.28 * lean * t * t)))
            k = 1 - t ** 2.2 * 0.95
            rows.append([c - w * k, c + w * k])
        b.grid(rows, 0)
    return b.build(name, [M_GRASS], KIT)


def off_deck(px, py, m=0.03):
    return not (-DECK_X - m < px < DECK_X + m and DECK_Y0 - m < py < DECK_Y1 + m)


def field_points(n, r0, r1, power=0.5):
    out = []
    while len(out) < n:
        r, a = r0 + (r1 - r0) * rng.random() ** power, rng.uniform(0, 2 * math.pi)
        px, py = math.sin(a) * r, math.cos(a) * r
        if off_deck(px, py):
            out.append((px, py, ground_z(px, py) - 0.01))
    return out


grass_a, grass_b = tuft("Grass A", 26, 0.24, 0.055), tuft("Grass B", 34, 0.34, 0.09)
scans = models("grass_medium_01", "1k")
for m in bpy.data.materials:
    if m.name.startswith("grass_medium_01"):  # let light through the scanned blades
        k = Mat.__new__(Mat)
        k.m, k.t = m, m.node_tree
        k.b, k.out = next(n for n in k.t.nodes if n.type == "BSDF_PRINCIPLED"), next(n for n in k.t.nodes if n.type == "OUTPUT_MATERIAL")
        tex = k.b.inputs["Base Color"].links[0].from_socket
        hsv = k.node("ShaderNodeHueSaturation")
        hsv.inputs["Value"].default_value = 3.0
        k.link(tex, hsv.inputs["Color"])
        k.link(hsv.outputs[0], k.b.inputs["Base Color"])
        k.translucent(hsv.outputs[0], 0.4)
        # The photo sheet is black around its blades: cut that away.
        grey, cut = k.node("ShaderNodeRGBToBW"), k.node("ShaderNodeMath", operation="GREATER_THAN")
        cut.inputs[1].default_value = 0.012
        k.link(tex, grey.inputs[0])
        k.link(grey.outputs[0], cut.inputs[0])
        clip, body = k.node("ShaderNodeMixShader"), k.out.inputs[0].links[0].from_socket
        k.link(cut.outputs[0], clip.inputs[0])
        k.link(k.node("ShaderNodeBsdfTransparent").outputs[0], clip.inputs[1])
        k.link(body, clip.inputs[2])
        k.link(clip.outputs[0], k.out.inputs[0])
for part, n, lo, hi in (("large_a", 1500, 1.0, 1.7), ("large_b", 1500, 1.0, 1.7), ("large_c", 1500, 1.0, 1.7), ("mid_a", 2200, 1.0, 1.6), ("mid_b", 2200, 1.0, 1.6), ("mid_c", 2200, 1.0, 1.6)):
    scatter("Grass near " + part, scans["grass_medium_01_" + part], field_points(n, 2.2, 9.5, 0.7), ENV, lo, hi)
scatter("Grass long", grass_a, field_points(5200, 2.4, 10, 0.75), ENV, 0.6, 1.05)
scatter("Grass middle", grass_b, field_points(16000, 7, 30, 0.75), ENV, 0.9, 1.9)

daisy = Builder()
daisy.tube([(0, 0, 0), (0.006, 0, 0.16), (0.0, 0.01, 0.31)], [0.0011] * 3, 1, 5)
for k in range(13):
    leaf_grid(daisy, 0, leaf_matrix(Vector((0, 0.01, 0.31)), k * 2 * math.pi / 13, 0.18), 0.019, 0.0036, 0.1, 0.2, 4)
for k in range(8):
    daisy.tube([(0.0042 * math.cos(k), 0.01 + 0.0042 * math.sin(k), 0.310), (0.003 * math.cos(k), 0.01 + 0.003 * math.sin(k), 0.3145)], [0.0022, 0.0012], 2, 5)
daisy_ob = daisy.build("Meadow Daisy", [M_DAISY, M_STEM, M_YELLOW], KIT)
clumps = [(rng.uniform(-12, 12), rng.uniform(3.4, 20)) for _ in range(34)]
pts = []
while len(pts) < 1500:
    cx, cy = rng.choice(clumps)
    px, py = rng.gauss(cx, 0.8), rng.gauss(cy, 0.8)
    if off_deck(px, py, 0.1):
        pts.append((px, py, ground_z(px, py)))
scatter("Meadow flowers", daisy_ob, pts, ENV, 0.8, 1.5)


for o in list(KIT.objects):
    o.hide_render = True
    o.hide_viewport = True

# ---------------------------------------------------------------- light: a clear morning sun in front, left, behind the linen

world = bpy.data.worlds.new("Morning Sky")
world.use_nodes = True
sc.world = world
nt = world.node_tree
SUN_AZ, SUN_EL = -38.0, 41.8  # from straight ahead, to the right; the photo's own sun height
env = nt.nodes.new("ShaderNodeTexEnvironment")
env.image = bpy.data.images.load(os.path.join(SRC, "alps_field", "alps_field_4k.hdr"))
mapping, coord = nt.nodes.new("ShaderNodeMapping"), nt.nodes.new("ShaderNodeTexCoord")
mapping.inputs["Rotation"].default_value[2] = math.radians(-35.9 - (90 - SUN_AZ))  # turns the photo's sun to SUN_AZ
soft = nt.nodes.new("ShaderNodeVectorMath")  # the lamp below is the sun; the photo's own disc is capped
soft.operation = "MINIMUM"
soft.inputs[1].default_value = (9, 9, 9)
nt.links.new(coord.outputs["Generated"], mapping.inputs[0])
nt.links.new(mapping.outputs[0], env.inputs[0])
nt.links.new(env.outputs[0], soft.inputs[0])
nt.links.new(soft.outputs[0], nt.nodes["Background"].inputs[0])
nt.nodes["Background"].inputs[1].default_value = 1.0
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
ENV.objects.link(sun)
az, el = math.radians(SUN_AZ), math.radians(SUN_EL)
direction = Vector((math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el)))
sun.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
sun.data.energy = 5.2
sun.data.color = (1.0, 0.91, 0.78)
sun.data.angle = math.radians(1.2)

# ---------------------------------------------------------------- cameras and render

VIEWS = {  # position, look at, vertical size of view (deg)
    "arrival": ((0, 0, 1.6), (0, 3.5, 1.28), 62),
    "left": ((0, 0, 1.6), (-2.7, 1.9, 0.95), 58),
    "right": ((0, 0, 1.6), (2.2, 2.0, 0.85), 58),
    "bottle": ((0.10, 0.36, 1.13), (0, 0.85, 1.0), 34),
    "basket": ((-0.60, 1.15, 1.05), (-1.10, 2.05, 0.1), 38),
    "bench": ((0.75, 0.55, 1.2), (1.3, 1.55, 0.5), 36),
    "linen": ((1.3, 2.3, 1.55), (2.6, 3.5, 1.5), 40),
    "rose": ((-2.30, 0.80, 1.18), (-2.95, 1.30, 0.80), 36),
    "peony": ((2.10, 0.55, 1.00), (2.85, 1.15, 0.45), 40),
}
for name, (pos, look, fov) in VIEWS.items():
    cam = bpy.data.objects.new("View " + name, bpy.data.cameras.new("View " + name))
    sc.collection.objects.link(cam)
    cam.location = pos
    cam.rotation_euler = (Vector(look) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam.data.sensor_fit = "VERTICAL"
    cam.data.angle = math.radians(fov)
    cam.data.clip_start, cam.data.clip_end = 0.02, 600
sc.camera = bpy.data.objects["View arrival"]
sc.render.engine = "CYCLES"
cy = sc.cycles
cy.use_denoising = True
cy.use_adaptive_sampling, cy.adaptive_threshold = True, 0.04
cy.max_bounces, cy.diffuse_bounces, cy.transmission_bounces, cy.transparent_max_bounces = 7, 3, 7, 16
cy.sample_clamp_indirect = 6
sc.view_settings.view_transform = "AgX"
sc.view_settings.look = "AgX - Medium High Contrast"
sc.view_settings.exposure = 0.75
os.makedirs(os.path.dirname(blend), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
print(f"BUILT {len(bpy.data.objects)} objects, {sum(len(m.polygons) for m in bpy.data.meshes)} stored faces, {time.time() - T0:.1f} s", flush=True)
for spec in views:
    name, *rest = spec.split(":")
    wide = int(rest[0]) if rest else 640
    sc.camera = bpy.data.objects["View " + name]
    sc.render.resolution_x, sc.render.resolution_y = wide, int(wide * 0.66)
    cy.samples = int(rest[1]) if len(rest) > 1 else 48
    sc.render.filepath = os.path.join(renders, name + ".png")
    t = time.time()
    bpy.ops.render.render(write_still=True)
    print(f"RENDER {name} {time.time() - t:.1f} s", flush=True)
