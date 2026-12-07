# Session 7: performance phases 2–5

These phases follow the slides of "07 Performance, Optimization and Deployment" (slides 5–8) and apply to the perfume
tryout, which is the group baseline. All numbers come from the Editor (see [baseline_editor.md](baseline_editor.md)).
Headset numbers are still open (Phase 7).

## Phase 2: CPU suspects (slide 5)

| Suspect | Finding | Action |
|---|---|---|
| Find, GetComponent, LINQ or strings in Update | None. Every `Update`/`LateUpdate` in `Assets/Scripts` and `Assets/_Project` was checked, including the methods they call. References are cached in `Awake`. | none |
| Mesh colliders on moving objects | Every bottle (4) and cap (4) used a convex mesh collider. | **Changed to box colliders** fitted to the mesh. Cap and glass ignore each other (`PerfumeCap.IgnoreBottleColliders`). |
| Hundreds of rigidbodies, tiny fixed timestep | 8 rigidbodies; fixed timestep 0.02 s | none |
| Draw calls | Static scenery is static-batched, materials are instanced | none |
| Canvases rebuilding every frame | The spec cards never change. The menu only rebuilds while it fades (0.25 s) or when a tone changes. | none |
| Garbage every frame | No `new` of reference types per frame. Material copies are made once in `Awake` (the scan checks this). The Editor shows 0.4 KB/frame in every space, empty scene included, so that is Editor overhead. | none |
| Audio | Loops crossfade between 2 sources. One-shots use `PlayOneShot`. | Real voices 32 → 16 (Phase 5) |

## Phase 3: GPU suspects (slide 6)

| Suspect | Finding | Action |
|---|---|---|
| Triangles | Worst view: 33k (world), 8.5k (boutique with 4 slots). Budget: 1M. | none |
| Real-time lights and shadows | Boutique 2 lights, world 1, no shadows anywhere | see Phase 4 |
| Transparency and overdraw | Mojave world: 64 transparent renderers. 46 are small blob shadows on the ground (static-batched); the rest are petals and 3 musk veils. | none; the scan keeps particle counts within limits |
| Post-processing | Off on cameras and renderers (scan) | none |
| Texture memory | All perfume textures: ASTC on Android, mipmaps, at most 2K | **The scan now checks every texture a world uses**, so a teammate's 4K PNG gets flagged |
| Render scale, foveation | 1.0; OpenXR foveated rendering on | none |

Teammates' worlds are the real GPU risk. `7 Scan for Silent Bugs` opens every world on the shelf. It reports draw calls
(limit 150), triangles (limit 150k), particles, lights, Perfume materials and now textures.

## Phase 4: baked lighting (slide 7)

**Not baked, on purpose. Open for the group to decide.**

- The perfume scenes use the project's own Perfume shaders, which drive the dissolve between boutique and world.
  These shaders don't read lightmaps, so a bake would change nothing on screen until lightmap support is added to
  them. Their meshes would also need lightmap UVs.
- The lighting changes at runtime by design: each tone has its own sun, sky, fog and ambient. A baked world could only
  show one tone.
- The cost being saved is small. The boutique has 2 real-time lights and the world has 1, all without shadows. The
  slide says to keep one real-time light for the key moment.
- If a pilot needs "lighting is baked" to be ticked, the boutique is the place to do it. Its lighting is fixed, because
  every bottle now has a world. That needs lightmap sampling in `Perfume/Dissolve Lit` plus lightmap UVs for the room,
  the table and the risers, which is a change to shared shaders.

The ESSENCE atelier (5 real-time lights) is outside the baseline and was not touched.

## Phase 5: project settings checklist (slide 8)

Apply with **Tools > Perfume Tryout > 9 Apply Session 7 Project Settings**. The scan checks every row.

| Item | Before | Now |
|---|---|---|
| Quality levels | Mobile and PC | **Mobile only** (the Editor now previews what the headset gets) |
| Shadow distance | 40 m (quality), 50 m (URP) | **10 m** both |
| Shadow resolution | Medium, 1024 | Medium, 1024 |
| Pixel light count | 2 | 2 |
| Real audio voices | 32 | **16** |
| DSP buffer | 1024 (best performance) | 1024 |
| Layer collision matrix | everything collides | **only Default and Ignore Raycast collide** |
| Fixed timestep | 0.02 s | 0.02 s |
| URP: render scale, MSAA, HDR, depth/opaque textures | 1.0, 4x, off, off | unchanged (Tools > Quest Setup) |
| Player: IL2CPP, ARM64, Vulkan, API 32, ASTC | set | unchanged (Tools > Quest Setup) |
| XR: OpenXR, Multiview, foveation | set | unchanged |

## Numbers after phases 2–5 (Editor, average of four directions, worst in brackets)

| Space | Batches | Triangles in view |
|---|---|---|
| Boutique, 4 slots | 17 (40) | 3,846 (8,546) |
| Holding a bottle, Enter prompt | 17 | 5,780 |
| Dissolve, half way | 55 | 33,200 |
| Mojave Ghost world, any tone | 33 (45) | about 30k (33k) |
| Starter world (empty slot) | about 8 | 7,368 in the scene |

All are well under the slides' budgets (about 150 draw calls, 1M triangles). Still open: frame time on the headset
(no frame over 13.9 ms), measured with the profiling APK or Meta VR Developer Hub's Performance Analyzer.
