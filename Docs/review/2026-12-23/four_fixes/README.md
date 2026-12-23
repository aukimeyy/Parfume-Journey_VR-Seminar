# Four fixes after Phase 5.3

Ughurlu asked for these four on 23 Dec ("Fix all four"). Editor stills on a Mac; they say nothing about the look or frame rate on a Quest.
`before_after.jpg` shows the last version and now; `all_views.jpg` every view in each tone.

| Point | Cause | What changed |
|---|---|---|
| Dawn mountains too bright and pink | The ring picture opposite the low sun was lit from the front | Tinted darker and bluer when the picture is put together (`build_mojave_ring.py`, `away`). Distance from the target colour: 23 before, 11 now |
| Boulders too smooth | Few triangles and the slab's sandstone picture | Joints, flaked edges and pits in the model, and a granite picture of its own (Poly Haven `rock_boulder_dry`, CC0) |
| Pebbles almost black in the shade | Their buried corners baked dark, and grey and basalt stones stood on warm, bright sand | One light value per pebble, taken above it; a little sand colour on all stones; one fifth of the dark basalt |
| Flat plants in the middle distance | Each became a flat card at 12 to 30 m | Joshua trees never do; creosote from 34 m, yuccas from 40 m, low shrubs from 50 m |

| One eye, at most | Before | Now |
|---|---|---|
| Draw calls | 33 | 33 |
| Triangles, straight ahead | 272,587 | 348,149 |

Over the team's 150k warning, within Phase 5's 500k. If the Quest is too slow, the middle distance is the first thing to cut
(`lodEnds` at the end of `Tools/Art/convert_flora_rules.py`).
