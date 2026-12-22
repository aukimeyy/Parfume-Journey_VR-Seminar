# Low shrubs, tall trees, stonier ground: before and after

Part of Phase 5.4, brought forward on 22 and 23 Dec because the world looked like the Sahara. Editor stills on a Mac; they say
nothing about the look or the frame rate on a Quest. "Before" is the end of Phase 5.2 (`dd93bea`).

- `before_after.jpg`: ahead and the slab. `left_and_right.jpg`, `back_and_bottle.jpg`: the other views. Dawn, midday, sunset.
- `first_version_and_now.jpg`: the first shrub version (`48c222f`, top row) and the busier one Ughurlu asked for (bottom row), midday.
- `tone_*.jpg`: full size. `plants_preview.jpg`: the shrubs and the Joshua trees at each detail level.

## What changed

- **Low shrubs:** four kinds (bare grey bursage, green-grey bursage, a golden dry shrub, straw grass), approved by Ughurlu on 22 Dec.
  They stand in groups up to the mountains, with bays between them instead of a ring round the floor.
- **Tall plants:** 19 Joshua trees placed by hand to frame the view, about 330 smaller ones on the plain, taller creosote and yucca.
  Three more hand-placed trees are left out by the builder, which skips trees that would shade the slab or stand in the rock face.
- **Joshua trees remodelled:** green crowns instead of single leaves thinner than a pixel, which made the trees look dead.
- **Grass tufts on the teleport floor:** ankle-high (under 20 cm), no collider, none within 2.6 m of the standing spot. New on 23 Dec.
  `floor_tufts` in `Tools/Art/convert_flora_rules.py` removes them again.
- **Ground:** gravelly soil in a warmer brown, more small stones, three kinds of dead branches (Poly Haven, CC0). No stone reaches onto the floor.
- **From 5.2, fixed:** the pale band at the slab's foot, the streaked rock under the bottle, the grey ground, the plain ground at the right.
- **Shader `Perfume/Vegetation`:** crossed cards fade while they are seen edge-on, where they were hard vertical lines; the foot of a
  plant no longer turns black.
- **Taken out:** the white desert lilies and small white ghost flowers. Their coarse blocks looked like litter. Phase 5.5 gives the ghost flower its own model.
- **Naseberry response:** it revives every plant within 7.8 m, so now the whole near ground turns green (`naseberry_response.jpg`). Its settings are unchanged.

Unchanged: interactions, cards, data, timings, the positions of slab, bottle, strip and ingredients.

## Numbers

| Per eye, at most (Editor count) | End of 5.2 | First version | Now |
|---|---|---|---|
| Draw calls | 33 | 33 | 33 |
| Triangles | 149k | 188k | 230k |
| All loaded textures | 43.9 MB | 43.9 MB | 43.9 MB |

Over the team's warning of 150k triangles, inside the 500k agreed for Phase 5. Near ground, distance to the look target (smaller is
closer): dawn 11 → 17, midday 5 → 12, sunset 32 → 37: further away, because grass and tree shadows now lie in the measured patch.

## Still open

The first dense build plus four tuning rounds, one more than the brief allows: a stone on the teleport floor forced the last rebuild, and it also
fixed trees that had become shorter. The `art-reviewer` agent saw rounds two and three, not the last one.

- The naseberry's yellow-green is strong on so many plants, and its "Look around" card is harder to read in front of them.
- Right in front of the visitor and behind them the ground is bare within 2.6 m, on purpose.
- All Joshua trees come from five models with the same round crowns; the likeness shows when several stand side by side.
- Some edges of the rock face curl like thin sheets where they meet the ground (`back_and_bottle.jpg`). Old, from Phase 4.
- Two trees behind the rock face look as if they grew out of it.
- The pale flecks in the gravel look a little like terrazzo from close by; at sunset the shaded ground stays far from the target.
