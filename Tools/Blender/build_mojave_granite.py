"""Shapes Mojave granite (rounded, split by joints) for the view behind the visitor: a boulder hill and low boulders.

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
    bmesh.ops.create_icosphere(bm, subdivisions=5 if tris > 150 else 3, radius=1)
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
            p *= 1 - 0.13 * math.exp(-(away / 0.055) ** 2)
        p *= 1 + 0.02 * noise.noise(d * 6 + shift)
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


# The boulder hill: two massifs with a cleft between them, 30 m behind the visitor.
hill = Group('Granite_Hill', (-1, 31))
for x, y, size, turn in ((-8.4, 1.5, (7.6, 6.5, 6.4), 14), (-3.2, 2.4, (5.8, 6, 7.6), -10), (5.2, 2, (7.2, 6.4, 8.8), 8), (11, 1.6, (6.4, 5.8, 6), -16),
                         (-13.4, 1.8, (5.6, 5, 4), -24), (16, 2.4, (5.4, 4.8, 3.4), 28), (1, 4, (5, 4.6, 5.6), 0)):
    hill.add(x, y, size, 760, turn=turn, tilt=9, sink=0.27, square=2.9, cuts=4, joints=3)
for x, y, size in ((-6.4, -2.2, (4.8, 3.6, 4)), (7.6, -2, (5, 3.8, 4.4)), (2, -1.6, (3.8, 3.4, 3.4)), (-10.8, -1.8, (3.8, 3.2, 2.8)), (12.8, -1.8, (3.8, 3.2, 2.8)),
                   (-1.8, -2, (3.2, 3, 2.6)), (-7.6, 1.6, (4.2, 3.2, 1.7)), (-3, 2, (3.6, 3, 2)), (4.2, 2, (4, 3.4, 2.2)), (14.4, -3, (3.2, 2.6, 1.9)), (10.6, 1.4, (5.2, 4, 1.8)),
                   (0.6, 0.8, (2.8, 2.6, 2.4)), (-4.8, -4.2, (3, 2.4, 1.9)), (4.6, -4, (3.4, 2.6, 2)), (9.8, -4, (2.8, 2.4, 1.7)), (0.4, -4, (2.6, 2.2, 1.6)), (-8.8, -4, (2.6, 2.4, 1.6)),
                   (-17.4, 1.4, (3.2, 2.8, 1.6)), (19.6, 2, (3, 2.6, 1.5)), (-13.6, -1.6, (2.4, 2, 1.5)), (16, -1.4, (2.6, 2.2, 1.5))):
    hill.add(x, y, size, 330, tilt=14, sink=0.24, cuts=3, joints=1)
hill.rubble([(-0.6, -0.4), (0.2, -5.6), (-3, -5.2), (6.8, -5.4), (8.4, -5.8), (-7, -5.6), (12.2, -4), (-11.4, -4), (-1.6, -6.2), (2.4, -5.4), 
             (17.8, -1), (-15.6, -1.2), (12, -5.6), (-10, -5.8), (4, -6.6), (-19.6, 0.6), (21.6, 1)], 0.6, 1.4, 90)

# Low boulders: three loose groups 9 to 16 m away, none above the waist but one; the middle stays open.
groups = [hill]
right = Group('Granite_Low_Right', (6.4, 9.2))
right.add(0.3, 0.4, (3.1, 2.4, 2.2), 900, turn=20, sink=0.34, square=2.8, cuts=2, joints=1)
right.add(-1.9, -0.1, (1.8, 1.5, 1.2), 520, turn=-15, sink=0.34)
right.add(2.4, 0.9, (1.9, 1.6, 1.2), 520, turn=50, sink=0.36)
right.rubble([(-0.9, -0.9), (-2.8, 0.7), (1.5, -0.8), (3.4, 0.1), (-1, 1.5)], 0.3, 0.65, 130)
left = Group('Granite_Low_Left', (-6.8, 10.8))
left.add(0, 0, (3.6, 2.4, 1.6), 860, turn=-12, sink=0.36, cuts=2, joints=1)
left.add(2.3, 0.6, (1.5, 1.4, 1.1), 480, turn=35, sink=0.32)
left.rubble([(1.4, -0.9), (-1.9, -0.6), (-2.5, 0.8), (3.2, -0.2)], 0.3, 0.7, 130)
back = Group('Granite_Low_Back', (0.6, 16.5))
back.add(0, 0, (3, 2.2, 1.7), 560, turn=8, sink=0.36, cuts=2, joints=1)
back.add(-2.1, 0.5, (1.6, 1.4, 1), 340, turn=70, sink=0.34)
back.rubble([(1.8, -0.5), (-0.8, -1.2)], 0.4, 0.7, 110)
groups += [right, left, back]
made = [g.finish() for g in groups]

for name, obs in (('Granite_Hill', made[:1]), ('Granite_Low', made[1:])):
    places = [o.location.copy() for o in obs]
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.location = (0, 0, 0)
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx', use_selection=True, apply_unit_scale=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE',
                             path_mode='STRIP', bake_space_transform=True)
    for o, p in zip(obs, places):
        o.location = p

# Preview: what the visitor sees, midday and sunset.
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
for name, shown in (('hill', made[:1]), ('low', made[1:])):
    for o in made:
        o.hide_render = o not in shown
    # App bearings (0 = ahead, clockwise): midday 242 degrees and 43 high. The visitor looks at 180.
    turn, height = math.radians(242 - 180), math.radians(42.9)
    sun.rotation_euler = (-Vector((math.sin(turn) * math.cos(height), math.cos(turn) * math.cos(height), math.sin(height)))).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = f'{OUT}/{name}.png'
    bpy.ops.render.render(write_still=True)
