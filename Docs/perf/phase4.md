# Phase 4: what the polished Mojave costs to draw (2026-12-19)

| | Phase 3 | Phase 4, wave 2 | Limit |
|---|---|---|---|
| Draw calls per view | 21–29 | **19–27** | 150 |
| Triangles per view | 67k–79k | **86,000–124,000** | 150k |
| APK | 109.0 MB | **126.0 MB** | – |

Counted by `Measure_World` in the Editor on a Mac, for one eye, camera at the standing spot, 8° down. These are counts, not speed:
**nothing here says how fast it runs on a Quest.** Likely costs to look at first on the headset: the plants (cut-out with alpha to
coverage), the stone shader that lays its photo by world position (4 texture reads instead of 2, slab and two stones only) and the
ground (5 texture reads).

Tests for this build: EditMode 67 of 67 passed; PlayMode 60 passed, 0 failed, 11 skipped on purpose; the project scan passed.

## Per view

| Tone | Direction | Draw calls | Batches | SetPass | Triangles | Vertices | Level |
|---|---|---|---|---|---|---|---|
| dawn / TOP | 0° | 26 | 26 | 18 | 123,688 | 115,096 | ok |
| dawn / TOP | 90° | 19 | 19 | 12 | 85,622 | 80,732 | ok |
| dawn / TOP | 180° | 20 | 20 | 12 | 92,976 | 80,623 | ok |
| dawn / TOP | 270° | 22 | 22 | 15 | 109,426 | 104,858 | ok |
| midday / HEART | 0° | 27 | 27 | 19 | 123,844 | 115,408 | ok |
| midday / HEART | 90° | 20 | 20 | 13 | 85,800 | 81,088 | ok |
| midday / HEART | 180° | 21 | 21 | 13 | 93,172 | 81,015 | ok |
| midday / HEART | 270° | 23 | 23 | 16 | 109,632 | 105,270 | ok |
| sunset / BASE | 0° | 27 | 27 | 19 | 123,910 | 115,540 | ok |
| sunset / BASE | 90° | 20 | 20 | 13 | 85,814 | 81,116 | ok |
| sunset / BASE | 180° | 21 | 21 | 13 | 93,138 | 80,947 | ok |
| sunset / BASE | 270° | 23 | 23 | 16 | 109,554 | 105,114 | ok |
