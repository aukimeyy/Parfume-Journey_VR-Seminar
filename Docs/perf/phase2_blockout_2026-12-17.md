# World 2, Mojave Ghost: what each tone costs to draw

Written by `Assets/Tests/Performance/WorldReview.cs` on 2026-12-17, Unity 6000.3.26f1, in the Editor on a Mac (Metal). The camera stands at the visitor's start point, 1.6 m high and 8° down, with the bottle in hand. Each number is the highest of 30 frames, for one eye. These are counts, not speed: **they say nothing about the Quest's frame rate.**

Team warning levels: 150 draw calls, 150,000 triangles. **Views over a level: 0.**

| Tone | Direction | Draw calls | Batches | SetPass | Triangles | Vertices | Level |
|---|---|---|---|---|---|---|---|
| dawn / TOP | 0° | 23 | 23 | 11 | 73,620 | 50,135 | ok |
| dawn / TOP | 90° | 16 | 16 | 11 | 65,862 | 43,651 | ok |
| dawn / TOP | 180° | 16 | 16 | 11 | 62,378 | 42,210 | ok |
| dawn / TOP | 270° | 17 | 17 | 11 | 69,832 | 47,248 | ok |
| midday / HEART | 0° | 24 | 24 | 12 | 73,894 | 50,683 | ok |
| midday / HEART | 90° | 17 | 17 | 12 | 66,170 | 44,267 | ok |
| midday / HEART | 180° | 17 | 17 | 12 | 62,720 | 42,894 | ok |
| midday / HEART | 270° | 18 | 18 | 12 | 70,194 | 47,972 | ok |
| sunset / BASE | 0° | 24 | 24 | 12 | 73,996 | 50,887 | ok |
| sunset / BASE | 90° | 17 | 17 | 12 | 66,172 | 44,271 | ok |
| sunset / BASE | 180° | 17 | 17 | 12 | 62,614 | 42,682 | ok |
| sunset / BASE | 270° | 18 | 17 | 11 | 70,008 | 47,600 | ok |

## Memory and size

- **Textures on everything loaded** (hands, panels, bottle and world; with mipmaps, in the format of the active build target): 7.2 MB in 51 textures.
- **APK:** 78.3 MB, development build of 2026-12-17.

| Largest textures | Size | Format | MB |
|---|---|---|---|
| MG_Label | 2048×1024 | RGBA_ASTC4X4_SRGB | 2.7 |
| DefaultMaterial_AO | 2048×2048 | RGBA_ASTC6X6_SRGB | 2.4 |
| CombinedFingerIndexHighlight | 512×512 | R8G8B8_UNorm | 1.0 |
| T_Mojave_GroundLight | 1024×1024 | RGBA_ASTC5X5_UNorm | 0.9 |
| C_Studio | 64×64 | R8G8B8A8_UNorm | 0.1 |
| Font Texture | 256×256 | 54 | 0.1 |
| highlight_rect_vertical | 80×280 | RGBA_ASTC6X6_SRGB | 0.0 |
| T_Sand | 128×128 | RGBA_ASTC6X6_SRGB | 0.0 |
