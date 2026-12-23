# Phase 5.5: the ghost flower

*Mohavea confertiflora*, the plant that gave the perfume its name. Editor stills on a Mac; they say nothing about the look or frame rate on a Quest.
`flowers.jpg`: from the standing spot and close by, in each tone. `views.jpg`: the whole world with the flowers. `before_after.jpg`: 5.4 and now.

- **Where:** 26 plants in 7 small clumps: two right of the slab, one left of the tone panel, four in the sand ahead. Up to half a metre high. None in front of
  bottle, test paper or panel, none at the visitor's feet.
- **States:** half closed at dawn, open at midday, open with the low sun shining through at sunset. All of it is one mesh and one draw call.
- **Only to look at:** no collider, no card, nothing is logged. The study's procedure is unchanged.
- **Made by** `Tools/Blender/build_ghost_flower.py` (petals painted, three leaves cut from CC0 photos), placed by `PerfumeSetup.GhostFlower.cs`, drawn by
  `PerfumeGhostFlower.shader`.

**With it, the reviewer's corrections to 5.4:** more Joshua trees in the middle distance, darker granite and stones, grass in clumps with gaps, broken twigs on the
floor (flat, at most 3.3 cm high, without collider), no black basalt, a wider gap over the wash.

**Review (read-only agent, on the first version):** placement natural and easy to see at midday, but petals like white paper, spots lost, and a lemon-coloured,
uneven glow. Changed since: cream petals that no longer burn out, stronger spots, apricot glow that does not go out in the shade, tighter and fuller clumps, the
left clump further from the panel. **The agent has not seen this second version.**

**Still open:** the leaves are shorter and broader than in the photos; single grass tufts have too few and too wide blades, which shows when you crouch.

**Checked:** EditMode 186 of 186; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit; at most 34 draw calls and 382,608 triangles per eye.
