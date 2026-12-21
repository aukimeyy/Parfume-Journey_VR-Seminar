# Plants near the standing spot, Mojave Ghost world (2026-12-21)

Read-only check for choosing which plants the Naseberry response revives. Standing spot = world origin (0, 0); +Z is ahead.
Nothing in the project was changed; no tests run, no APK built.

## Within 3 m and within 5 m

| Kind | x | z | Distance | Inside |
|---|---|---|---|---|
| (none) | | | | |

**No plant stands within 5 m (so none within 3 m).** The scatter keeps a clear circle of **6.15 m** round the standing spot
(`k_FlatRadius` in `PerfumeSetup.Mojave.cs`; every scatter rule in `scatter_rules.json` starts at 6.15 m or further). The
nearest plant is a creosote at 6.39 m. In the scene, the merged plant meshes have no vertex within 5 m; the closest one is at
5.60 m (that creosote's leaves).

Inside 5 m there are only the visit's own props, not plants of the land: the still life with the cedar on the slab (about
1.0 m ahead), the return rock (0.85 m) and the test strip on its stone (0.72 m).

## Nearest plants, 6.15 to 10 m (for choosing)

| Kind | Model | x | z | Distance (m) | Height (m) | Width (m) |
|---|---|---|---|---|---|---|
| creosote | Creosote_D | -4.59 | -4.45 | 6.39 | 1.18 | 1.63 |
| galleta grass | Galleta_A | -3.47 | 5.84 | 6.79 | 0.51 | 0.74 |
| Mojave yucca | Yucca_B | -4.21 | 5.44 | 6.87 | 2.26 | 1.82 |
| galleta grass | Galleta_F | -3.40 | 6.50 | 7.34 | 0.40 | 0.84 |
| creosote | Creosote_B | -7.39 | 0.79 | 7.43 | 1.23 | 1.72 |
| galleta grass | Galleta_D | -3.24 | 7.01 | 7.72 | 0.42 | 0.98 |
| galleta grass | Galleta_F | -5.06 | 7.44 | 9.00 | 0.38 | 0.80 |
| creosote | Creosote_A | -8.40 | -3.24 | 9.00 | 1.43 | 1.78 |
| galleta grass | Galleta_C | -0.65 | 9.48 | 9.50 | 0.27 | 0.41 |
| galleta grass | Galleta_C | -4.83 | 8.45 | 9.74 | 0.26 | 0.39 |
| galleta grass | Galleta_A | -2.76 | 9.58 | 9.97 | 0.65 | 0.94 |

Count within 10 m: 7 galleta grass, 3 creosote, 1 Mojave yucca. All but one are on the visitor's left (x < 0); the creosote
at 6.39 m and the one at 9.0 m are behind-left (z < 0). Straight ahead, tall plants are kept out of a 15° corridor to 20 m (a
builder rule), so only low grass stands there.

## Where the positions come from, and the seed

- The `Put(...)` list and the `Scatter(Kind.Grass / Kind.Creosote ...)` calls in `MojaveLayout()` (`PerfumeSetup.Mojave.cs`)
  are older code. The builder now uses `MojaveLayout()` **only for the rock faces** behind the visitor. Those plants and
  bushes are not in the world.
- The plants in the world come from `ScatterFlora` (`PerfumeSetup.MojaveLand.cs`): `ScatterPlanner.Plan(..., seed 4242)` and
  `new System.Random(99)` for the model, scale and tilt, plus 6 fixed Joshua trees (25.6 to 61 m away) from
  `Assets/Perfume/Models/MojaveFlora/scatter_rules.json`. `MojaveLayout()` itself uses `new System.Random(1216)`. **All
  seeds are fixed**, so every build puts the plants in the same places, as long as the rules file, the wash path and the
  rock faces stay the same.
- The table was made by replaying that placement in memory (same seeds, same filters, nothing saved). It was checked against
  the scene: the merged plant meshes have geometry at each listed position, and none at two empty control points.

## Stills

- `plants_top_rings.png`: from above, standing spot in red, rings at 3 m (yellow), 5 m (blue), 6.15 m (white, the clear
  circle), nearest plants circled and labelled in green.
- `plants_visitor_ahead_rings.png`: from the eyes (0, 1.6, 0), looking ahead, 15° down.
- `plants_visitor_left_rings.png`: the same, turned 55° to the left, where the nearest plants stand.

The marks are drawn only in the Scene view (a temporary drawing callback); the scene has no marks and was not changed. The
Scene view has the Editor's 70° field of view, not the Quest's.

## Not verified

- Whether these plants are visible from the standing spot on a Quest (field of view, fog, light at each tone, the slab and
  the return rock in front).
