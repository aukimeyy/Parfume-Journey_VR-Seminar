# Phase 5.4 finished: plants, stones, density

Editor stills on a Mac; they say nothing about the look or frame rate on a Quest. `before_after.jpg` shows the version of the four fixes and now;
`all_views.jpg` every direction in each tone.

| Point from the last review | What changed |
|---|---|
| Too much bare ground, and Ughurlu wants it busier | A quarter more grass tufts on and around the floor, spread out instead of in tight clumps; low shrubs run on closer to the picture ring; two taller Joshua trees, ahead on the right and behind you |
| Grass tufts look copied | From flat mats to thin, upright ones; less green |
| Shrubs like a hedge | Clearings a few metres wide, a wider range of sizes, more growth along the wash |
| A step where the shrubs end | Smaller shrubs towards the ring |
| Boulders like plaster | Greyer granite with grain and stains |
| Near-black stones in the wash | One light value for each cobble; less dark basalt |
| Mirrored patch and rings on some trunks | The bark ran backwards at every ring of four models. It now runs on at its real scale (`Tools/Blender/retouch_mojave_flora.py`) |
| Straight-cut feet of the shrubs | Uneven feet in the picture, set 4 cm into the sand |

**Tuning:** three rounds. The first repair of the trunks made stripes, and the first thinning of the grass showed more bare ground than before; both were corrected.

| One eye, at most | Before | Now |
|---|---|---|
| Draw calls | 33 | 33 |
| Triangles, straight ahead | 348,149 | 343,784 |

**Reviewer (read-only agent):** reads as Mojave in all three tones, not as Sahara. Trunks and midday creosote fixed; most of the rest better. Still open:
fewer Joshua trees in the middle distance than before, boulders too bright at dawn and sunset, grass spread too evenly, a few black stones (basalt in the
shade), bare ground close by, and a visible step where the shrubs end and the ring begins. Corrections for all but the step come with the next build.

**Tests:** EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit.
