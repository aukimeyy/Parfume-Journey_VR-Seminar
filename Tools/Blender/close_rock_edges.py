"""Closes the open border of the slimmed Poly Haven rock face (namaqualand_cliff_01, CC0), so no thin sheet shows.

The model is a relief: one open shell that faces the visitor (Blender -Y). Its border gets a strip of new faces:
the foot goes straight down, the two sides become walls down to the ground and below it, and the top rim turns back
into the rock. The old surface (points, UVs, normals) is not touched. The strips' UVs run back into the texture island
they start from (mirrored at the border), so the stone continues without a seam.
Run: blender -b --python-exit-code 1 --python Tools/Blender/close_rock_edges.py -- build | render <old|new> [close]
"""
import bpy, bmesh, math, os, sys, numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

P = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')) + '/'
OUT = P + 'Art/Incoming/blender-environment/rockface/'
# As slim_polyhaven_rocks.py wrote it; the model in Assets already has the strips.
OLD = OUT + 'original/namaqualand_cliff_01.fbx'
NEW = OUT + 'namaqualand_cliff_01.fbx'
SMALLEST = 0.9          # height in metres of the lowest rock in MojaveLayout()
BELOW = 0.36            # metres the strips reach below the lowest foot, on that rock
FOOT, RIM = 0.35, 2.72  # border height (model units): lower is foot, higher is the top rim, between them a side
EXTRA = 0.118           # share of extra triangles allowed


def load(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    bpy.context.view_layer.update()
    return sorted((o for o in bpy.data.objects if o not in before and o.type == 'MESH'), key=lambda o: o.name)


def bounds(o):
    v = np.array([o.matrix_world @ x.co for x in o.data.vertices])
    return v.min(0), v.max(0)


def inside(p, tris):
    """Is the UV point p in any of the triangles (n, 3, 2)?"""
    a, b, c = tris[:, 0], tris[:, 1], tris[:, 2]
    side = lambda u, v: (v[:, 0] - u[:, 0]) * (p[1] - u[:, 1]) - (v[:, 1] - u[:, 1]) * (p[0] - u[:, 0])
    d = np.stack([side(a, b), side(b, c), side(c, a)])
    return bool(((d >= 0).all(0) | (d <= 0).all(0)).any())


def close(o, floor, two_rings):
    me = o.data
    me.transform(o.matrix_world)
    o.matrix_world = Matrix.Identity(4)
    old_normals = [c.vector.normalized() for c in me.corner_normals]
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    uv = bm.loops.layers.uv[0]
    old_tris = sum(len(f.verts) - 2 for f in bm.faces)
    density = np.median([(l[uv].uv - l.link_loop_next[uv].uv).length / l.edge.calc_length() for f in bm.faces for l in f.loops])

    # The texture islands.
    island = {}
    for f in bm.faces:
        if f in island:
            continue
        k = len(set(island.values()))
        island[f] = k
        todo = [f]
        while todo:
            for l in todo.pop().loops:
                for m in l.edge.link_loops:
                    if m.face not in island and (m[uv].uv - l.link_loop_next[uv].uv).length < 1e-4 and (m.link_loop_next[uv].uv - l[uv].uv).length < 1e-4:
                        island[m.face] = k
                        todo.append(m.face)
    tris = {k: np.array([[tuple(l[uv].uv) for l in f.loops] for f in island if island[f] == k]) for k in set(island.values())}

    # The border as one loop of face corners, in the direction of the faces.
    follow = {e.link_loops[0].vert: e.link_loops[0] for e in bm.edges if e.is_boundary}
    start = min(follow, key=lambda v: abs(v.co.x) + (100 if v.co.z > 1 else 0))
    loop = [follow[start]]
    while loop[-1].link_loop_next.vert != start:
        loop.append(follow[loop[-1].link_loop_next.vert])
    n = len(loop)
    assert n == len(follow), 'more than one border loop'
    co = [l.vert.co.copy() for l in loop]
    normal = [old_normals[l.index] for l in loop]
    kind = ['foot' if c.z < FOOT else 'rim' if c.z > RIM else 'side' for c in co]

    # Runs of border edges in one island; UV and inward UV direction at each border point of the run.
    run_of, runs = [], []
    for i in range(n):
        k = island[loop[i].face]
        joined = runs and runs[-1]['island'] == k and (loop[i][uv].uv - runs[-1]['uv'][-1]).length < 1e-4
        if not joined:
            runs.append({'island': k, 'first': i, 'uv': [loop[i][uv].uv.copy()], 'in': []})
        r = runs[-1]
        a, b = loop[i][uv].uv, loop[i].link_loop_next[uv].uv
        third = loop[i].link_loop_prev[uv].uv
        across = Vector((-(b - a).y, (b - a).x))
        r['in'].append(across if across.dot(third - a) > 0 else -across)
        r['uv'].append(b.copy())
        run_of.append(len(runs) - 1)
    for r in runs:
        m = len(r['in'])
        r['dir'] = []
        for i in range(m + 1):
            d = sum((r['in'][j] for j in range(max(0, i - 4), min(m, i + 4))), Vector((0, 0)))
            r['dir'].append(d.normalized())
        r['reach'] = {}

    def strip_uv(run, i, metres):
        """The UV at the given way from border point i, run back into the run's island."""
        r = runs[run]
        at_run = (i - r['first'] + n // 2) % n - n // 2
        j = min(max(at_run, 0), len(r['uv']) - 1)
        if j not in r['reach']:
            best = (-1, None)
            for turn in (0, 15, -15, 30, -30, 45, -45, 60, -60):
                c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
                d = Vector((r['dir'][j].x * c - r['dir'][j].y * s, r['dir'][j].x * s + r['dir'][j].y * c))
                way = 0.003
                while way < 0.22 and inside(r['uv'][j] + d * (way + 0.004), tris[r['island']]):
                    way += 0.004
                score = min(way, 0.13) * (1 - abs(turn) / 200)
                if score > best[0]:
                    best = (score, d, way)
            r['reach'][j] = best[1:]
        d, way = r['reach'][j]
        want = metres * density
        # Never past the island's far side: the last tenth is shared by everything below.
        depth = want if want < way * 0.85 else way * (0.85 + 0.15 * (1 - math.exp(-(want / way - 0.85))))
        if at_run == j:
            return r['uv'][j] + d * depth
        # The point belongs to a neighbouring island: keep its distance along the border too, as far as this one goes.
        along = (co[i] - co[(r['first'] + j) % n]).length * density * (1 if at_run > j else -1)
        side = Vector((d.y, -d.x))
        side *= math.copysign(1, side.dot(r['uv'][-1] - r['uv'][0]))
        options = [(min(x, 1) * max(y, 0.3), r['uv'][j] + side * along * x + d * depth * y) for x in (1, 0.7, 0.45, 0.25, 0.1) for y in (1, 0.8, 0.6, 0.4)]
        return max((o for o in options if inside(o[1], tris[r['island']])), default=(0, r['uv'][j] + d * depth), key=lambda o: o[0])[1]

    def stretch(points, uvs):
        """How far the texture is pulled on a triangle, 1 = as on the rest of the rock."""
        e1, e2 = points[1] - points[0], points[2] - points[0]
        bx = e1.normalized()
        by = (e2 - bx * e2.dot(bx)).normalized()
        q = [[uvs[1].x - uvs[0].x, uvs[2].x - uvs[0].x], [uvs[1].y - uvs[0].y, uvs[2].y - uvs[0].y]]
        j = np.array(q) @ np.linalg.pinv(np.array([[e1.dot(bx), e2.dot(bx)], [0, e2.dot(by)]]))
        return density / max(np.linalg.svd(j)[1][1], 1e-5)

    # Where the strip goes from border point i: the first ring and the second (below the ground), or one of them.
    middle = 0.5 * (min(c.x for c in co) + max(c.x for c in co))
    def target(i):
        c, inwards = co[i], -math.copysign(1, co[i].x - middle)
        if kind[i] == 'rim':
            back = (-normal[i] * 0.55 + Vector((0.25 * inwards, 0.8, -0.35))).normalized() * 0.4
            return c + back, None
        if kind[i] == 'foot':
            corner = min(1, max(0, abs(c.x - middle) - 3.3))
            return None, Vector((c.x + 0.2 * inwards * corner, c.y + 0.3 * (1 - 0.7 * corner), floor))
        low = Vector((c.x + 0.25 * inwards, c.y + 0.1, floor))
        return (Vector((c.x + 0.12 * inwards, c.y + 0.04, 0.0)) if two_rings else None), low

    def pick(step):
        keep, way = [0], 0
        for i in range(1, n):
            way += (co[i] - co[i - 1]).length
            turned = kind[i] != kind[i - 1] or kind[i] != kind[(i + 1) % n]
            if way >= step * (1.6 if kind[i] == 'foot' else 1) or (turned and two_rings):
                keep.append(i)
                way = 0
        return keep

    def count(keep):
        total = n + len(keep)
        for a, b in zip(keep, keep[1:] + keep[:1]):
            if kind[a] != 'rim' and kind[b] != 'rim' and two_rings:
                total += (kind[a] == 'side') + (kind[b] == 'side')
        return total

    step = 0.2
    while count(pick(step)) > EXTRA * old_tris:
        step *= 1.03
    keep = pick(step)

    # Only the depth may grow: the app fits the rocks by their bounds.
    lowest, highest = (np.array([f(v.co[k] for v in bm.verts) for k in range(3)]) for f in (min, max))
    fit = lambda p: Vector((min(max(p.x, lowest[0]), highest[0]), min(max(p.y, lowest[1]), highest[1]), min(p.z, highest[2])))
    rings = {}
    for i in keep:
        a, b = (p and fit(p) for p in target(i))
        a, b = (bm.verts.new(a) if a else None), (bm.verts.new(b) if b else None)
        rings[i] = (a or b, b)
    fresh = []

    def add(points, run, others, limit=3):
        """points: (vertex, border index, way from the border); others: runs to use instead if the texture smears."""
        pull = lambda k: stretch([p[0].co for p in points], [strip_uv(k, i, way) for _, i, way in points])
        if pull(run) > limit:
            run = min({run, *others}, key=pull)
        f = bm.faces.new([p[0] for p in points])
        f.smooth = True
        f.material_index = loop[0].face.material_index
        for l, (v, i, way) in zip(f.loops, points):
            l[uv].uv = strip_uv(run, i, way)
        fresh.append(f)

    border = lambda i: (loop[i % n].vert, i % n, 0.0)
    def ring(i, second=False):
        a, b = rings[i]
        way = (a.co - co[i]).length
        return (b, i, way + (b.co - a.co).length) if second else (a, i, way)

    for x, a in enumerate(keep):
        b = keep[(x + 1) % len(keep)]
        stop = b if b > a else b + n
        # One border edge at a time, and the ring's own edge where the two rows are nearest in step.
        half = min(range(a, stop + 1), key=lambda i: abs((co[i % n] - co[a]).length - (co[i % n] - co[b]).length))
        near = {run_of[i % n] for i in range(a - 6, stop + 6)}
        for i in range(a, stop):
            add([border(i + 1), border(i), ring(a if i < half else b)], run_of[i % n], near, limit=5)
        across = run_of[min(half, stop - 1) % n]
        add([border(half), ring(a), ring(b)], across, near)
        if two_rings and kind[a] != 'rim' and kind[b] != 'rim':
            if kind[a] == 'side':
                add([ring(a), ring(a, True), ring(b)] if kind[b] != 'side' else [ring(a), ring(a, True), ring(b, True)], across, near)
            if kind[b] == 'side':
                add([ring(a), ring(b, True), ring(b)], across, near)

    bm.normal_update()
    bm.verts.index_update()
    # New points: the strips' own normal, never pointing down; border points keep the old one, so the edge looks round.
    at = {l.vert: normal[i] for i, l in enumerate(loop)}
    for a, b in rings.values():
        for v in {a, b} - {None}:
            d = sum((f.normal * f.calc_area() for f in v.link_faces), Vector())
            d.z = 0 if v is b else d.z
            d.normalize()
            d.z = max(d.z, 0.12)
            at[v] = d.normalized()
    normals = list(old_normals)
    for f in fresh:
        normals += [at[l.vert] for l in f.loops]
    print('CLOSE', o.name, 'triangles', old_tris, '->', old_tris + len(fresh), f'(+{100 * len(fresh) / old_tris:.1f}%)',
          'open edges', n, '->', sum(e.is_boundary for e in bm.edges), 'over-shared', sum(len(e.link_faces) > 2 for e in bm.edges),
          'folded', sum(len(e.link_loops) == 2 and e.link_loops[0].vert == e.link_loops[1].vert for e in bm.edges), 'step', round(step, 2))
    small = [f for f in fresh if f.calc_area() < 1e-5]
    smear = []
    for f in fresh:
        q, w = [l[uv].uv for l in f.loops], [l.vert.co for l in f.loops]
        if any(k.z > 0.05 for k in w):
            smear.append(stretch(w, q))
            if smear[-1] > 5:
                print('  stretched', round(smear[-1], 1), 'at', [round(x, 2) for x in f.calc_center_median()], 'height', round(max(k.z for k in w), 2), 'area', round(f.calc_area(), 2))
    print('  tiny faces', len(small), 'stretch median/90%/max', np.percentile(smear, [50, 90, 100]).round(1))
    bm.to_mesh(me)
    bm.free()
    me.normals_split_custom_set(normals)


def build():
    lods = load(OLD)
    names = [(o.name, o.data.name) for o in lods]
    was = [bounds(o) for o in lods]
    points = [np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in lods]
    normals = [np.array([(o.matrix_world.to_3x3() @ c.vector).normalized() for c in o.data.corner_normals]) for o in lods]
    height = was[0][1][2] - was[0][0][2]
    floor = min(b[0][2] for b in was) - BELOW * height / SMALLEST
    for i, o in enumerate(lods):
        close(o, floor, two_rings=i == 0)
    bpy.ops.object.select_all(action='DESELECT')
    for o in lods:
        o.select_set(True)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=NEW, use_selection=True, apply_unit_scale=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', bake_space_transform=True)
    for o in lods:
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    # Read it back and compare with the old file.
    for i, o in enumerate(load(NEW)):
        v = np.array([o.matrix_world @ x.co for x in o.data.vertices])
        c = np.array([(o.matrix_world.to_3x3() @ k.vector).normalized() for k in o.data.corner_normals])
        b = bounds(o)
        print('BACK', o.name, o.data.name, names[i], 'matrix', [round(x, 3) for r in o.matrix_world for x in r])
        print('  bounds before', *(x.round(3) for x in was[i]), 'after', *(x.round(3) for x in b))
        print('  old points moved', abs(v[:len(points[i])] - points[i]).max().round(5), 'old normals changed', abs(c[:len(normals[i])] - normals[i]).max().round(4))


def dotnet_random(seed):
    """System.Random(seed).NextDouble(), as MojaveLayout() draws the turns."""
    big, a = 2147483647, [0] * 56
    mj = 161803398 - abs(seed)
    a[55], mk = mj, 1
    for i in range(1, 55):
        ii = 21 * i % 55
        a[ii], mk = mk, mj - mk
        mk += big if mk < 0 else 0
        mj = a[ii]
    for _ in range(4):
        for i in range(1, 56):
            a[i] -= a[1 + (i + 30) % 55]
            a[i] += big if a[i] < 0 else 0
    x, y = 0, 21
    while True:
        x, y = x % 55 + 1, y % 55 + 1
        r = a[x] - a[y]
        r -= r == big
        r += big if r < 0 else 0
        a[x] = r
        yield r / big


def render(which, close_ups):
    scene = bpy.context.scene
    size = Vector(bounds(load(OLD)[0])[1] - bounds(bpy.data.objects['drone_rock_01_LOD0'])[0])
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    rock, spare = load(OLD if which == 'old' else NEW)
    bpy.data.objects.remove(spare, do_unlink=True)
    rock.data.transform(rock.matrix_world)
    # Rock material: the app's sheets, back faces not drawn.
    m = bpy.data.materials.new('rock')
    m.use_nodes = True
    nt = m.node_tree
    N, L = nt.nodes, nt.links
    out = next(k for k in N if k.type == 'OUTPUT_MATERIAL')
    lit, clear, mix, geo = N.new('ShaderNodeBsdfDiffuse'), N.new('ShaderNodeBsdfTransparent'), N.new('ShaderNodeMixShader'), N.new('ShaderNodeNewGeometry')
    img, nrm, nmap = N.new('ShaderNodeTexImage'), N.new('ShaderNodeTexImage'), N.new('ShaderNodeNormalMap')
    img.image = bpy.data.images.load(P + 'Assets/Perfume/Textures/Mojave/T_Mojave_Rocks_Diffuse.png')
    nrm.image = bpy.data.images.load(P + 'Assets/Perfume/Textures/Mojave/T_Mojave_Rocks_Normal.png')
    nrm.image.colorspace_settings.name = 'Non-Color'
    L.new(img.outputs[0], lit.inputs[0]); L.new(nrm.outputs[0], nmap.inputs['Color']); L.new(nmap.outputs[0], lit.inputs['Normal'])
    L.new(geo.outputs['Backfacing'], mix.inputs[0]); L.new(lit.outputs[0], mix.inputs[1]); L.new(clear.outputs[0], mix.inputs[2]); L.new(mix.outputs[0], out.inputs[0])
    rock.data.materials.clear()
    rock.data.materials.append(m)
    # The land, turned by 180 degrees as in PerfumeSetup.MojaveLand.cs.
    parts = load(P + 'Assets/Perfume/Models/MojaveLand/MojaveGround.fbx')
    land = next(o for o in parts if o.name.startswith('Ground_Near'))
    for o in parts:
        if o is not land:
            bpy.data.objects.remove(o, do_unlink=True)
    land.data.transform(Matrix.Rotation(math.pi, 4, 'Z') @ land.matrix_world)
    land.matrix_world = Matrix.Identity(4)
    soil = bpy.data.materials.new('soil')
    soil.use_nodes = True
    next(k for k in soil.node_tree.nodes if k.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0.42, 0.28, 0.17, 1)
    land.data.materials.clear()
    land.data.materials.append(soil)
    tree = BVHTree.FromPolygons([v.co for v in land.data.vertices], [p.vertices for p in land.data.polygons])
    rng = dotnet_random(1216)
    for x, z, w, h, d in ((-6.2, -8.6, 4.2, 2.4, 3), (-2.8, -9.2, 4.6, 3.9, 3.4), (1.1, -9.6, 4.8, 4.7, 3.6), (4.9, -9, 4.2, 3.3, 3.2),
                          (8, -7.6, 3.4, 2, 2.8), (-0.8, -7.9, 2.6, 1.5, 1.6), (3.2, -7.7, 2.2, 1.1, 1.5), (-4.6, -7.2, 1.7, 0.9, 1.3)):
        o = bpy.data.objects.new('rock', rock.data)
        scene.collection.objects.link(o)
        ground = tree.ray_cast(Vector((-x, -z, 300)), Vector((0, 0, -1)))[0].z
        yaw = -14 + next(rng) * 28
        # Unity (x, y, z) is Blender (-x, -z, y); a turn clockwise from above is negative here.
        o.matrix_world = Matrix.Translation((-x, -z, ground - 0.1)) @ Matrix.Rotation(-math.radians(yaw), 4, 'Z') @ Matrix.Diagonal((w / size.x, d / size.y, h / size.z, 1))
    bpy.data.objects.remove(rock, do_unlink=True)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy, sun.data.angle = 3.6, 0.03
    yaw, pitch = math.radians(200), math.radians(47)
    to_sun = Vector((-math.sin(yaw) * math.cos(pitch), -math.cos(yaw) * math.cos(pitch), math.sin(pitch)))
    sun.rotation_euler = to_sun.to_track_quat('Z', 'Y').to_euler()
    scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new('sky')
    scene.world.use_nodes = True
    bg = next(k for k in scene.world.node_tree.nodes if k.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = (0.4, 0.58, 0.9, 1), 0.7
    scene.render.engine = 'CYCLES'
    scene.cycles.device, scene.cycles.samples, scene.cycles.use_denoising = 'CPU', 12, False
    scene.cycles.max_bounces, scene.cycles.transparent_max_bounces = 3, 16
    scene.view_settings.view_transform = 'Standard'
    scene.render.threads_mode, scene.render.threads = 'FIXED', 4
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.sensor_fit = 'VERTICAL'
    # name, eye (Unity x, y, z), looked-at point (Unity), upright field of view, size
    views = [('back', (0, 1.6, 0), (0, 1.6 - 10 * math.tan(math.radians(4)), -10), 70, (1280, 960))]
    if close_ups:
        views += [('left_rock', (0, 1.6, 0), (6.5, 0.6, -7.3), 22, (900, 675)), ('low_rock', (0, 1.6, 0), (2.4, 0.5, -7.4), 20, (900, 675)),
                  ('right_rocks', (3, 1.6, -3), (-3.9, 0.6, -7.4), 32, (900, 675)), ('middle_side', (5.2, 1.6, -3), (1, 0.9, -8), 42, (900, 675)),
                  ('middle_left', (-5.2, 1.6, -3), (0.5, 0.9, -8), 42, (900, 675))]
    for name, eye, at, fov, res in views:
        to = lambda p: Vector((-p[0], -p[2], p[1]))
        cam.location = to(eye)
        cam.rotation_euler = (to(at) - to(eye)).to_track_quat('-Z', 'Y').to_euler()
        cam.data.angle_y = math.radians(fov)
        scene.render.resolution_x, scene.render.resolution_y = res
        scene.render.filepath = f'{OUT}preview_{name}_{"before" if which == "old" else "after"}.png'
        bpy.ops.render.render(write_still=True)


args = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
if args[0] == 'build':
    build()
else:
    render(args[1], 'close' in args)
