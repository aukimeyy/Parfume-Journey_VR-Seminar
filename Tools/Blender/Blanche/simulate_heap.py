"""Drops a crumpled linen sheet into a basket-shaped box (cloth simulation with self collision), then freezes it.

Run:  blender -b -P Tools/Blender/Blanche/simulate_heap.py -- <output folder>
Writes heap.npz: vertices (metres, Z up, origin on the floor under the basket), UVs in metres, faces.
"""
import os
import sys
import time

import bpy
import numpy as np
from mathutils import Vector, noise

out = sys.argv[sys.argv.index("--") + 1]
t0 = time.time()
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
FRAMES = 42
sc.frame_start, sc.frame_end = 1, FRAMES
IX, IY, H = 0.235, 0.175, 0.20  # inner half size of the basket, height of the walls


def mesh(name, verts, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    return ob


a, b = (IX * 0.88, IY * 0.88), (IX * 1.12, IY * 1.12)
ring = lambda p, z: [(-p[0], -p[1], z), (p[0], -p[1], z), (p[0], p[1], z), (-p[0], p[1], z)]
wall = mesh("Basket", ring(a, 0.03) + ring(b, H + 0.25), [(0, 1, 2, 3)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)])
wall.modifiers.new("Collision", "COLLISION")
wall.collision.thickness_outer = 0.004
wall.collision.cloth_friction = 12
N, W, SQ = 76, 1.25, 0.34  # cloth 1.25 m wide, squeezed to 34 %, so it has to fold
co, uv = [], []
for j in range(N + 1):
    for i in range(N + 1):
        x, y = (i / N - 0.5) * W, (j / N - 0.5) * W * 0.8
        p = Vector((x * 4.5, y * 4.5, 1.7))
        co.append((x * SQ + 0.03 * noise.noise(p), y * SQ + 0.03 * noise.noise(p + Vector((9, 0, 0))), 0.27 + 0.10 * noise.noise(p * 1.4 + Vector((0, 7, 0)))))
        uv.append((x, y))
faces = [(j * (N + 1) + i, j * (N + 1) + i + 1, (j + 1) * (N + 1) + i + 1, (j + 1) * (N + 1) + i) for j in range(N) for i in range(N)]
cloth = mesh("Heap", co, faces)
m = cloth.modifiers.new("Cloth", "CLOTH")
s = m.settings
s.quality, s.mass, s.air_damping = 7, 0.2, 2.5
s.tension_stiffness = s.compression_stiffness = 12
s.shear_stiffness, s.bending_stiffness = 4, 0.25
s.shrink_min = 1 - 1 / 0.62
c = m.collision_settings
c.collision_quality, c.distance_min = 3, 0.004
c.use_self_collision, c.self_distance_min, c.self_friction = True, 0.0045, 8
m.point_cache.frame_end = FRAMES
for f in range(1, FRAMES + 1):
    sc.frame_set(f)
    if time.time() - t0 > 75:
        print("stopped early at frame", f)
        break
ev = cloth.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
v = np.empty(len(ev.vertices) * 3)
ev.vertices.foreach_get("co", v)
v = v.reshape(-1, 3)
np.savez_compressed(os.path.join(out, "heap.npz"), co=v.astype(np.float32), uv=np.array(uv, np.float32), faces=np.array(faces, np.int32))
print(f"HEAP {len(v)} verts, bounds {v.min(0).round(2)} {v.max(0).round(2)}, frame {sc.frame_current}, {time.time() - t0:.1f} s")
