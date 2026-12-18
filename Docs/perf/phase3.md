# Phase 3: what hands, spray and the test paper cost to draw (2026-12-18)

Measured with **Measure_World** (`Assets/Tests/Performance/WorldReview.cs`) after commit `a41b23b` (3d). Earlier:
`phase2.md`.

## Summary

| | Finished Phase 2 | Phase 3 | Limit |
|---|---|---|---|
| Draw calls per view | 21–29 | **21–29** | 150 |
| SetPass calls | 13–16 | **13–16** | – |
| Triangles per view | 67k–79k | **67k–79k** | 150k |
| APK | 109.2 MB | **109.0 MB** | +50 MB per brief (from 78.2 MB) |

The measured views did not change, and that says little: they look 8° down from 1.6 m, and the test paper on its rest is
about 40° below eye height, so it is outside these views. What Phase 3 adds to a frame, by construction:

- The test paper and its stone rest: two small meshes (a 12-triangle strip, a 24-triangle block), about 2 draw calls when
  in view. The strip uses a material property block for its damp tint and glow, so it is drawn outside the SRP batcher.
- The hands: our own translucent material (`Perfume/Hand`, one pass, no shadows) instead of the sample's. The hands are
  not drawn in these Editor measurements, because there is no hand tracking here. Their cost, and the overdraw of the
  translucent hands over the bottle, needs a measurement on the Quest.
- The smell moment's swell changes the sun's intensity and the ambient colour for 4 s: no extra draw calls; 40 extra
  particles in the tone's existing system (each system stays at most 300).
- The press target and the test paper's grab add colliders and two interactables; their CPU cost was not measured.

Not measured here: frame time on a Quest, the hands' GPU cost, a view of the slab with the strip.

## Per view, as written by the test


Written by `Assets/Tests/Performance/WorldReview.cs` on 2026-12-18, Unity 6000.3.26f1, in the Editor on a Mac (Metal). The camera stands at the visitor's start point, 1.6 m high and 8° down, with the bottle in hand. Each number is the highest of 30 frames, for one eye. These are counts, not speed: **they say nothing about the Quest's frame rate.**

Team warning levels: 150 draw calls, 150,000 triangles. **Views over a level: 0.**

| Tone | Direction | Draw calls | Batches | SetPass | Triangles | Vertices | Level |
|---|---|---|---|---|---|---|---|
| dawn / TOP | 0° | 28 | 28 | 15 | 77,085 | 52,657 | ok |
| dawn / TOP | 90° | 21 | 21 | 13 | 78,078 | 54,900 | ok |
| dawn / TOP | 180° | 22 | 22 | 13 | 66,924 | 47,383 | ok |
| dawn / TOP | 270° | 23 | 23 | 13 | 78,445 | 55,439 | ok |
| midday / HEART | 0° | 29 | 29 | 16 | 77,357 | 53,201 | ok |
| midday / HEART | 90° | 22 | 22 | 14 | 78,386 | 55,516 | ok |
| midday / HEART | 180° | 23 | 23 | 14 | 67,266 | 48,067 | ok |
| midday / HEART | 270° | 24 | 24 | 14 | 78,807 | 56,163 | ok |
| sunset / BASE | 0° | 29 | 29 | 16 | 77,463 | 53,413 | ok |
| sunset / BASE | 90° | 22 | 22 | 14 | 78,406 | 55,556 | ok |
| sunset / BASE | 180° | 23 | 23 | 14 | 67,198 | 47,931 | ok |
| sunset / BASE | 270° | 24 | 24 | 14 | 78,667 | 55,883 | ok |

## Memory and size

- **Textures on everything loaded** (hands, panels, bottle and world; with mipmaps, in the format of the active build target): 16.9 MB in 60 textures.
- **APK:** 104.1 MB, development build of 2026-12-18.

| Largest textures | Size | Format | MB |
|---|---|---|---|
| MG_Label | 2048×1024 | RGBA_ASTC4X4_SRGB | 2.7 |
| DefaultMaterial_AO | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_Rocks_Diffuse | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_Rocks_Normal | 2048×2048 | RGBA_ASTC6X6_UNorm | 2.4 |
| T_Mojave_Plants | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_GroundLight | 1024×1024 | RGBA_ASTC5X5_UNorm | 0.9 |
| T_Sky_Mojave_Dawn | 2048×512 | RGBA_ASTC6X6_SRGB | 0.6 |
| T_Sky_Mojave_Midday | 2048×512 | RGBA_ASTC6X6_SRGB | 0.6 |
