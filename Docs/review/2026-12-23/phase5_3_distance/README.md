# Phase 5.3: the distance, two prototypes to choose from

Midday only, as the brief asks. Editor stills on a Mac: they say nothing about the look or the frame rate on a Quest.
**Neither prototype is in the world yet.** The world still has the mountains of Phase 4; the choice is Ughurlu's.

- `from_the_middle.jpg`, `from_the_edge.jpg`: today, the improved mountain meshes, and the picture ring, in the same views.
- `today_ahead.jpg`, `meshes_ahead.jpg`, `ring_ahead.jpg`: straight ahead, full size. `ring_picture.jpg`: the whole 360° picture.

## The two versions

- **Improved mountain meshes:** new models with ridges and gullies and one 2K texture, in place of today's. Works in all three tones at once.
- **Picture ring:** everything beyond 120 m is one picture, rendered in Blender from the standing spot (shrubs, long pale slopes, eroded
  ranges), shown on a curved ring (`Perfume/DistanceRing`). Between 90 and 130 m it fades into the real ground. It takes the place of
  the mountains and of all plants beyond 135 m. Below the horizon the ring lies just above the plain, so it shifts like ground when the visitor walks.

| | Today | Improved meshes | Picture ring |
|---|---|---|---|
| Triangles, straight ahead | 230,257 | 249,428 | 217,877 |
| Triangles, 60° right (the most) | 243,323 | 262,494 | 228,123 |
| Draw calls, straight ahead | 32 | 32 | 32 |
| Textures for it (calculated, on a Quest) | 2.4 MB (2K) | 2.4 MB (2K) | 6.9 MB per tone, 20.6 MB for three; 4.8 and 14.3 MB in the coarser format of the skies |
| Still to do if chosen | build it in | build it in | render dawn and sunset (about 12 minutes each on this Mac), build it in with the cross-fade, tune |

The ring is one large see-through surface. That costs pixel time on a Quest, which these counts do not show.

## Fixed in the same round (`fixes_before_after.jpg`)

- **Naseberry** (`naseberry_before_after.jpg`): a fresh green instead of neon yellow-green; the "Look around" card has a darker board.
- **Joshua trees:** four new models (`new_joshua_trees.jpg`): tall and sparse, wide and many-armed, a young spear, an old crooked one with a dead arm.
  They stand among the five old ones. Not shown to Ughurlu before they were placed.
- **Rock face:** the open edges run into the ground, shrubs stand in front of two blunt ends, and the two trees behind it moved to its sides.
- **Gravel and sunset:** the pale flecks are calmer, and the shade at sunset is warmer.
- **Grass on the teleport floor:** in groups with bare sand between them instead of evenly spread.
- **Slab at sunset:** wide trees that would shade the slab are left out now; the first version of the new trees did shade it.

## Checks

EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose (one more: the new `Preview_Distance`); scan: all checks passed. A filmed visit
logged the same 22 events as before. World as committed: at most 33 draw calls, 230,285 triangles per eye in the four main directions, 43.9 MB of
textures (over the team's warning of 150k triangles, inside the 500k agreed for Phase 5). Near ground, distance to the look target:
dawn 17, midday 11, sunset 34 (last version 17, 12, 37). Nothing was checked on a Quest.

The prototypes were photographed one build before the last; after that only the grass tufts became slightly lower.
To repeat: `Tools/unity_batch.sh review Preview_Distance <folder>`.

## Still open

The `art-reviewer` agent looked at both versions and at the fixes. It ranks the ring first, the new meshes second, today's mountains last.

- **Ring:** the sand turns from orange to pale straw where the ring begins; the shrubs stop too early on the plain; the main range is
  brown and low in contrast, the look target wants blue-grey. No seam or doubled horizon in the stills, from the middle or the edge.
  Whether it looks flat with two eyes can only be seen in a headset.
- **Improved meshes:** the hills look like smooth red clay, with nearly black shade on the left, and rise from the plain without a slope.
- **Rock face:** square cuts still show on the small left and middle outcrops, and two square stubs on the skyline.
- **Magnolia at midday:** its glowing bud is burnt out to white, like a light bulb. Unchanged; it is part of the interaction.
- **Naseberry:** the dead leaves under the yuccas turn green too.
- **Slab at dawn:** its top lies in shade.
