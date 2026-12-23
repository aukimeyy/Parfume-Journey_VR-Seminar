"""Shapes low Mojave granite boulders (rounded, split by joints) for the view behind the visitor.

Shapes after public-domain NPS photos (Docs/art/reference/plant_mojave-yucca_boulders.jpg); no photo is used in the app.
Frame: the visitor stands at (0, 0) and looks along +y, x is to the right, metres. Each group is one mesh with its origin
on the ground at its centre. No UVs: the stone photo is laid on by world position.
Run: blender -b --python Tools/Blender/build_mojave_granite.py -- <output folder>
"""
import bpy, bmesh, math, os, random, sys
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene


def boulder(size, seed, tris, square=2.8, cuts=2, joints=1):
    """One weathered boulder: a rounded block, broken along a few planes, with worn joints."""
    rng = random.Random(seed)
    unit = lambda flat=1.0: Vector((rng.gauss(0, 1), rng.gauss(0, 1), flat * rng.gauss(0, 1))).normalized()
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=6 if tris > 700 else 5 if tris > 150 else 3, radius=1)
    planes = [(unit(0.5), rng.uniform(0.62, 0.85)) for _ in range(cuts)]
    cracks = [(unit(0.25), rng.uniform(-0.3, 0.3)) for _ in range(joints)]
    shift = Vector((seed * 7.3, seed * 3.1, seed * 1.7))
    for v in bm.verts:
        d = v.co.normalized()
        p = d * sum(abs(c) ** square for c in d) ** (-1 / square)
        p *= 1 + 0.16 * noise.noise(d * 1.1 + shift) + 0.09 * noise.noise(d * 2.4 + shift)
        for n, c in planes:
            over = p.dot(n) - c
            if over > -0.12:
                p -= n * 0.8 * (over + 0.12) ** 2 / (over + 0.24)
        for n, c in cracks:
            away = p.dot(n) - c + 0.08 * noise.noise(p * 1.4 + shift)
            p *= 1 - 0.16 * math.exp(-(away / 0.04) ** 2)
        # Weathered skin: slabs that flaked off leave shallow steps, and the rest is pitted.
        flake = noise.noise(d * 2.1 + shift * 1.3)
        p *= 1 - 0.045 * min(1, max(0, (flake - 0.05) / 0.05)) + 0.03 * noise.noise(d * 6 + shift) + 0.014 * noise.noise(d * 15 + shift)
        v.co = Vector((p.x * size[0] / 2, p.y * size[1] / 2, p.z * size[2] / 2))
    mesh = bpy.data.meshes.new('boulder')
    bm.to_mesh(mesh)
    bm.free()
    ob = bpy.data.objects.new('boulder', mesh)
    scene.collection.objects.link(ob)
    mod = ob.modifiers.new('d', 'DECIMATE')
    mod.ratio = min(1, tris / len(mesh.polygons))
    done = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(ob)
    return done


class Group:
    def __init__(self, name, centre):
        self.name, self.centre, self.bm, self.count = name, Vector((*centre, 0)), bmesh.new(), 0

    def ground(self, x, y, reach):
        """The height a stone of this reach comes to rest at, on what already lies there."""
        if not self.bm.faces:
            return 0
        tree = BVHTree.FromBMesh(self.bm)
        hits = []
        for i in range(9):
            a = i * math.pi / 4
            r = 0 if i == 8 else reach
            hit = tree.ray_cast(Vector((x + r * math.cos(a), y + r * math.sin(a), 50)), Vector((0, 0, -1)))[0]
            hits.append(max(0, hit.z) if hit else 0)
        return sorted(hits)[4]

    def add(self, x, y, size, tris, turn=None, tilt=8, sink=0.25, **shape):
        """x, y from the group's centre. sink: the share of the height that lies in what is below."""
        self.count += 1
        rng = random.Random(self.count * 31 + len(self.name))
        mesh = boulder(size, self.count + 10 * len(self.name), tris, **shape)
        z = self.ground(x, y, 0.3 * min(size[0], size[1])) + size[2] * (0.5 - sink)
        lean = lambda: math.radians(rng.uniform(-tilt, tilt))
        turn = rng.uniform(0, 360) if turn is None else turn
        mesh.transform(Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Rotation(lean(), 4, 'X') @ Matrix.Rotation(lean(), 4, 'Y'))
        self.bm.from_mesh(mesh)

    def rubble(self, places, small, large, tris):
        rng = random.Random(len(places) + 5)
        for x, y in places:
            s = rng.uniform(small, large)
            self.add(x, y, (s * rng.uniform(0.9, 1.4), s, s * rng.uniform(0.6, 0.95)), tris, sink=0.3, tilt=25, cuts=1, joints=0, square=2.5)

    def finish(self):
        # What lies more than half a metre under the ground is never seen.
        hidden = [f for f in self.bm.faces if all(v.co.z < -0.6 for v in f.verts)]
        bmesh.ops.delete(self.bm, geom=hidden, context='FACES')
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        ob = bpy.data.objects.new(self.name, mesh)
        scene.collection.objects.link(ob)
        ob.location = self.centre
        for p in mesh.polygons:
            p.use_smooth = True
        top = max(v.co.z for v in mesh.vertices)
        print('GROUP', self.name, 'centre', tuple(round(c, 1) for c in self.centre), 'triangles', len(mesh.polygons), 'height', round(top, 1),
              'width', round(max(v.co.x for v in mesh.vertices) - min(v.co.x for v in mesh.vertices), 1))
        return ob


# Two loose groups, 9 and 16 m away, one of them above the waist; the middle and the left stay open.
right = Group('Granite_Low_Right', (6.4, 9.2))
right.add(0.3, 0.4, (3.1, 2.4, 2.2), 2600, turn=20, sink=0.34, square=2.8, cuts=2, joints=1)
right.add(-1.9, -0.1, (1.8, 1.5, 1.2), 1300, turn=-15, sink=0.34)
right.add(2.4, 0.9, (1.9, 1.6, 1.2), 1300, turn=50, sink=0.36)
right.rubble([(-0.9, -0.9), (-2.8, 0.7), (1.5, -0.8), (3.4, 0.1), (-1, 1.5)], 0.3, 0.65, 200)
back = Group('Granite_Low_Back', (0.6, 16.5))
back.add(0, 0, (3, 2.2, 1.7), 1300, turn=8, sink=0.36, cuts=2, joints=1)
back.add(-2.1, 0.5, (1.6, 1.4, 1), 600, turn=70, sink=0.34)
back.rubble([(1.8, -0.5), (-0.8, -1.2)], 0.4, 0.7, 110)
made = [g.finish() for g in (right, back)]

places = [o.location.copy() for o in made]
bpy.ops.object.select_all(action='DESELECT')
for o in made:
    o.location = (0, 0, 0)
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=f'{OUT}/Granite_Low.fbx', use_selection=True, apply_unit_scale=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
                         path_mode='STRIP', bake_space_transform=True)
for o, p in zip(made, places):
    o.location = p

# Preview: what the visitor sees at midday.
stone = bpy.data.materials.new('stone')
stone.use_nodes = True
stone.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.52, 0.41, 0.3, 1)
stone.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
for o in made:
    o.data.materials.append(stone)
bpy.ops.mesh.primitive_plane_add(size=400)
sand = stone.copy()
sand.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.42, 0.28, 0.17, 1)
bpy.context.object.data.materials.append(sand)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
cam.data.angle = math.radians(80)
cam.location, cam.rotation_euler = (0, 0, 1.6), (math.radians(90), 0, 0)
scene.collection.objects.link(cam)
scene.camera = cam
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy = 3.5
scene.collection.objects.link(sun)
world = scene.world = bpy.data.worlds.new('w')
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (0.4, 0.55, 0.8, 1)
scene.render.engine, scene.cycles.samples, scene.cycles.use_denoising = 'CYCLES', 16, True
scene.view_settings.view_transform = 'Standard'
scene.render.resolution_x, scene.render.resolution_y = 1100, 620
# App bearings (0 = ahead, clockwise): midday 242 degrees and 43 high. The visitor looks at 180.
turn, height = math.radians(242 - 180), math.radians(42.9)
sun.rotation_euler = (-Vector((math.sin(turn) * math.cos(height), math.cos(turn) * math.cos(height), math.sin(height)))).to_track_quat('-Z', 'Y').to_euler()
scene.render.filepath = f'{OUT}/low.png'
bpy.ops.render.render(write_still=True)
