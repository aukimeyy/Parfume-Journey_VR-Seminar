"""Hangs and simulates white linen sheets in a breeze for the Blanche world (real cloth simulation, then frozen).

Run:  blender -b -P Tools/Blender/Blanche/simulate_linen.py -- <output folder> <variant> [<variant> ...]
Writes sheet_<variant>.npz: vertices (metres, Z up, origin at the middle of the line), UVs in metres, faces.
"""
import math
import os
import random
import sys
import time

import bpy
import numpy as np

out, *variants = sys.argv[sys.argv.index("--") + 1:]
# width, drop, grid step, pegs, wind strength, wind angle (deg from the sheet's normal), frames
SPEC = {
    "a": (2.3, 1.65, 0.027, 4, 420, 12, 58),
    "b": (1.7, 1.50, 0.024, 3, 620, -25, 50),
    "c": (2.6, 1.70, 0.030, 5, 300, 30, 64),
    "d": (1.3, 1.30, 0.021, 3, 800, 15, 44),
}
for name in variants:
    t0 = time.time()
    w, h, step, pegs, wind, angle, frames = SPEC[name]
    rng = random.Random(name)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.frame_start, sc.frame_end = 1, frames
    nx, nz = int(w / step), int(h / step)
    gather = 0.86  # the pegs stand closer than the cloth is wide, so folds form between them
    xs = np.linspace(-w / 2, w / 2, nx + 1)
    zs = np.linspace(0, -h, nz + 1)
    peg_x = np.linspace(-w / 2 + 0.03, w / 2 - 0.03, pegs)
    verts, uvs = [], []
    for z in zs:
        for x in xs:
            verts.append((x * gather, 0.012 * math.sin(x * 9 + len(name)) + 0.004 * math.sin(x * 31 + z * 7), z))
            uvs.append((x + w / 2, z + h))
    faces = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    ob = bpy.data.objects.new(name, me)
    sc.collection.objects.link(ob)
    pin = ob.vertex_groups.new(name="pin")
    pin.add([i for i, x in enumerate(xs) if min(abs(x - p) for p in peg_x) < step * 1.1], 1.0, "REPLACE")
    pin.add([i + nx + 1 for i, x in enumerate(xs) if min(abs(x - p) for p in peg_x) < step * 1.1], 1.0, "REPLACE")

    mod = ob.modifiers.new("Cloth", "CLOTH")
    s = mod.settings
    s.quality = 6
    s.mass = 0.18
    s.tension_stiffness = s.compression_stiffness = 18
    s.shear_stiffness = 6
    s.bending_stiffness = 0.05
    s.air_damping = 1.2
    s.vertex_group_mass = "pin"
    s.shrink_min = 1 - 1 / gather  # negative: rest size is the full cloth width
    mod.collision_settings.use_collision = False
    mod.point_cache.frame_end = frames

    def field(kind, strength, rot, **kw):
        bpy.ops.object.effector_add(type=kind, location=(0, -2, -0.8), rotation=rot)
        f = bpy.context.object.field
        f.strength = strength
        for k, v in kw.items():
            setattr(f, k, v)

    field("WIND", wind, (math.radians(-90), 0, math.radians(angle)), noise=1.5, seed=rng.randint(1, 99), flow=0.4)
    field("TURBULENCE", wind * 0.5, (0, 0, 0), size=0.7, noise=0.6, seed=rng.randint(1, 99))
    for f in range(1, frames + 1):
        sc.frame_set(f)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    co = np.empty(len(ev.vertices) * 3)
    ev.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    np.savez_compressed(os.path.join(out, f"sheet_{name}.npz"), co=co.astype(np.float32), uv=np.array(uvs, np.float32), faces=np.array(faces, np.int32), pegs=(peg_x * gather).astype(np.float32))
    print(f"SHEET {name}: {len(co)} verts, bounds {co.min(0).round(2)} {co.max(0).round(2)}, {time.time() - t0:.1f} s", flush=True)
