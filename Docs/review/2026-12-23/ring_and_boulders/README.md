# The picture ring and the low boulders, in the world

Ughurlu chose the picture ring for the distance and the low boulders, without the left one, behind the visitor (23 Dec). Both are in the
Mojave world now, for all three tones. Editor stills on a Mac; they say nothing about the look or the frame rate on a Quest.

- `before_after_ahead.jpg`, `before_after_behind.jpg`: the last version (old mountains, stacked rocks) and now, in dawn, midday, sunset.
- `ahead_midday.jpg`, `behind_midday.jpg`, `from_the_edge_midday.jpg`: full size. `ahead_dawn.jpg`, `ahead_sunset.jpg`; `all_round.jpg`: four views in each tone.
- `new_crowns.jpg`: the nine Joshua trees, old above new. `responses.jpg`: the ingredient responses in a filmed visit.

## What changed

- **Distance:** beyond 130 m everything is a picture on a ring, one per tone (2 x 4096 x 1024, ASTC 6x6, 2.4 MB each half, 14.3 MB for three tones;
  an approved exception to the 2K rule). It fades in between 90 and 130 m, cross-fades with the tones, dissolves with the world and follows the
  sun, fog and sky tint of the ingredient responses. The old mountain meshes and all ground and plants beyond 135 m are gone.
- **Behind the visitor:** two groups of granite boulders, 9 and 16 m away, at most 1.6 m high, paler and with a finer grain. The old wall is gone.
- **Joshua trees:** new crowns on all nine: spiky, longer than wide, grey-green, over a skirt of dead leaves; the loops on the bark are gone.
- **Ground:** stonier, less orange soil, and about 3,700 real pebbles, 1 to 5 cm wide, partly on the teleport floor: at most 3.5 cm high, no collider,
  none within 1.4 m of the standing spot.
- **Shadow:** the patch that seemed to be the slab's belonged to the small rock under the bottle and lay at the standing spot by mistake. Fixed in the
  shared template, so in all four worlds. The slab's foot has no loose flap any more, and shadows on the ground have softer edges.

| One eye, at most | Before | Now |
|---|---|---|
| Draw calls | 33 | 33 |
| Triangles, straight ahead | 228,530 | 272,587 |
| Textures, everything loaded | 43.9 MB (end of 5.2) | 51.1 MB |

The extra triangles are the pebbles and the Joshua trees' fuller models, which now reach to 30 m instead of 17 to 22 m.

## Checks

- EditMode 185 of 185, project scan: all checks passed, both on the final version.
- PlayMode 125 passed, 0 failed, 13 skipped on purpose. After that run only the two sunset ring pictures changed (first the real render, then darker
  ranges opposite the sun); it was not repeated for that.
- A filmed visit on the final version logged the same 22 events as before.
- The cost in the table was measured before the final sunset pictures came in; they have the same size and format.
- The independent reviewer saw an earlier round, with the midday ring only. Nobody but the author has reviewed the dawn and sunset rings.
- Distance of the far mountains from the target colour (smaller is better), before Phase 5 and now: dawn 11 and 23, midday 12 and 7, sunset 14 and 12.

## Still open

- **Magnolia bud** (midday): its hint glow is so bright that it looks like a light bulb. It belongs to the interactions, so it was left alone.
- **Middle distance:** some shrubs and trees 40 to 120 m away are flat pictures, paler and softer than their neighbours.
- **Boulders:** still smooth for granite, and their base line is hard. They need a stone picture of their own.
- **Slab:** its side has soft folds; crisper layers need a new model.
- **Pebbles** look nearly black when you see their shaded side.
- **Dawn mountains** are brighter and pinker than the target, further away from it than before Phase 5.
- Only a Quest can show whether the ring looks flat with two eyes, slides when you walk to the edge, or costs frame rate: it is one large see-through surface.
