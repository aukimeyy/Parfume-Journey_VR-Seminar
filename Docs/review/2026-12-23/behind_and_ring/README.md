# What stands behind the visitor, and the second ring

Ughurlu does not like the stacked rocks behind the visitor and asked for solutions to choose from. Editor stills on a Mac, midday;
they say nothing about the look or the frame rate on a Quest. **Not in the world yet:** the ring and the three alternatives.

- `behind_you.jpg`: today's rocks and the three alternatives, looking left, straight back and right. `open.jpg`, `low.jpg`, `hill.jpg`: full size.
- `ring_before_after.jpg`, `ring_ahead.jpg`: the picture ring, first version and now.
- `ground_before_after.jpg`: dawn and sunset ground, last version and now (in the world).

## Behind the visitor

Why the old rocks look artificial: one cliff model, stacked eight times, 7 to 10 m away; it also hides the landscape.

| | Today | 1. Open desert | 2. Low boulders | 3. Boulder hill |
|---|---|---|---|---|
| What | Stacked wall | No rocks; shrubs and trees run on | Three groups half sunk in the sand, 9 to 16 m away, up to 1.6 m high | Granite outcrop 30 m away, 8 m high |
| Triangles straight back, one eye | 162,116 | 150,157 | 154,007 | 160,552 |
| Draw calls straight back | 12 | 10 | 11 | 11 |
| Textures | two of its own, 2K | none | the slab's own stone photo | the slab's own stone photo |

The granite is shaped by `Tools/Blender/build_mojave_granite.py` after a public-domain NPS photo. To build a version:
`PERFUME_BEHIND=open|low|hill Tools/unity_batch.sh method BuildWorlds` (without it: today's rocks). Once one is chosen it becomes the
only one, and the switch and the other models go.

## Ring, second version (midday)

The sand now runs on in the real ground's colour, shrubs thin out up the slopes, the main range is blue-grey, and there is a proper range behind.

## Fixed in the world

- **Sunset ground:** grains catch the low sun, and the shade is warmer. Distance to the look target 34 → 26; dawn 17 → 14; midday 11, as before.
- **Naseberry** (`naseberry.jpg`): bark and the dead leaves of yucca and Joshua tree stay brown.
- Every plant has its own random numbers now, so taking away the rocks does not change the plants elsewhere. Shrub and tree shapes shifted a little once.

## Checks

EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; a filmed visit logged the same 22 events.
At most 33 draw calls and 228,530 triangles per eye. These ran on the world as committed (today's rocks); the three alternatives were only
built and photographed. Nothing was checked on a Quest.

## Still open

The `art-reviewer` agent ranks the open desert first, the low boulders second and the hill third; if rocks are wanted, it would keep only the
right-hand pair of the low boulders.

- **Granite (2 and 3):** too yellow; lit stone should be about `#CDBFA9`, shade `#8E8478`. The left low boulder looks like a loaf of bread with a
  Joshua tree growing out of it. The hill's boulders are too smooth, and one stone sits on top like a hat.
- **Ring:** the main range could be bluer (towards `#7D8AA6`); behind the real shrubs the sand still turns a little paler; there is no middle size between
  the real shrubs and the ring's. No seam, line or floating tree from the middle or the edge.
- **World:** the Joshua crowns look like round lime pom-poms; the open sand near the visitor is still plain; from the edge the slab's shadow looks
  detached; a hard vertical light and dark split shows in one crown and one tall shrub; looped lines show on the bark of the nearest trunk.
