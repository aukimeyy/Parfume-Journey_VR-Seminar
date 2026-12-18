# Phase 2: what the finished Mojave costs to draw (2026-12-18)

Measured with **Measure_World** (`Assets/Tests/Performance/WorldReview.cs`) after the last Phase 2 commit (`6749a1a`).
Earlier steps: `phase2_blockout_2026-12-17.md` (blockout), `phase1_2026-12-17.md` (old desert).

## Summary

| | Old desert (Phase 1) | Blockout | Finished Phase 2 | Limit |
|---|---|---|---|---|
| Draw calls per view | 36–60 | 16–24 | **21–29** | 150 |
| SetPass calls | – | – | **13–16** | – |
| Triangles per view | 31k–40k | 62k–74k | **67k–79k** | 150k |
| Textures loaded | – | – | **17.9 MB** in 61 | – |
| APK | 78.2 MB | – | **109.2 MB** (+31 MB) | +50 MB per brief |

The APK grew by 31 MB, under the brief's 50 MB mark. The user assets in it grew from 23.1 MB to 37.5 MB uncompressed
(Unity's build report): textures 12.8 → 24.4 MB (rocks, rock normals, plant photos, skies, ground light, slab, ground
detail), meshes 3.5 → 6.4 MB (rocks with two levels of detail, plant cards, still life). The rest of the growth was not
traced; most of the APK is Unity's own code (`libil2cpp.so` 75 MB, `libunity.so` 39 MB, development build).

Not measured here: frame time on a Quest, GPU cost of the cut-out plant cards (alpha to coverage with MSAA 4x), memory
on the headset.

## Per view, as written by the test

Written by `Assets/Tests/Performance/WorldReview.cs` on 2026-12-18, Unity 6000.3.26f1, in the Editor on a Mac (Metal). The camera stands at the visitor's start point, 1.6 m high and 8° down, with the bottle in hand. Each number is the highest of 30 frames, for one eye. These are counts, not speed: **they say nothing about the Quest's frame rate.**

Team warning levels: 150 draw calls, 150,000 triangles. **Views over a level: 0.**

| Tone | Direction | Draw calls | Batches | SetPass | Triangles | Vertices | Level |
|---|---|---|---|---|---|---|---|
| dawn / TOP | 0° | 28 | 28 | 15 | 77,087 | 52,661 | ok |
| dawn / TOP | 90° | 21 | 21 | 13 | 78,080 | 54,904 | ok |
| dawn / TOP | 180° | 22 | 22 | 13 | 66,926 | 47,387 | ok |
| dawn / TOP | 270° | 23 | 23 | 13 | 78,447 | 55,443 | ok |
| midday / HEART | 0° | 29 | 29 | 16 | 77,357 | 53,201 | ok |
| midday / HEART | 90° | 22 | 22 | 14 | 78,386 | 55,516 | ok |
| midday / HEART | 180° | 23 | 23 | 14 | 67,264 | 48,063 | ok |
| midday / HEART | 270° | 24 | 24 | 14 | 78,807 | 56,163 | ok |
| sunset / BASE | 0° | 29 | 29 | 16 | 77,463 | 53,413 | ok |
| sunset / BASE | 90° | 22 | 22 | 14 | 78,404 | 55,552 | ok |
| sunset / BASE | 180° | 23 | 23 | 14 | 67,198 | 47,931 | ok |
| sunset / BASE | 270° | 24 | 24 | 14 | 78,667 | 55,883 | ok |

## Memory and size

- **Textures on everything loaded** (hands, panels, bottle and world; with mipmaps, in the format of the active build target): 17.9 MB in 61 textures.
- **APK:** see below (this line of the test reads the file in `Builds/`, which was still the build of 2026-12-17 when it ran).

| Largest textures | Size | Format | MB |
|---|---|---|---|
| MG_Label | 2048×1024 | RGBA_ASTC4X4_SRGB | 2.7 |
| DefaultMaterial_AO | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_Plants | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_Rocks_Diffuse | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| T_Mojave_Rocks_Normal | 2048×2048 | RGBA_ASTC6X6_UNorm | 2.4 |
| CombinedFingerIndexHighlight | 512×512 | R8G8B8_UNorm | 1.0 |
| T_Mojave_GroundLight | 1024×1024 | RGBA_ASTC5X5_UNorm | 0.9 |
| T_Sky_Mojave_Dawn | 2048×512 | RGBA_ASTC6X6_SRGB | 0.6 |
