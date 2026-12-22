# Phase 5.1: light, sky and colour, before and after

Ughurlu chose Klippad (dawn), Kloofendal (midday) and Kloppenheim, for its clouds, graded to amber (sunset).
Editor stills on a Mac; they say nothing about the look or the frame rate on a Quest.

- `before_after.jpg`: ahead and left, dawn, midday, sunset. "Before" is `../phase5_0_before/`.
- `right_bottle_back.jpg`: the other views, after. `tone_*_1_front.jpg`: the view ahead, full size.
- `ingredient_responses.jpg`: left before, right during the response (naseberry, magnolia, cedar).

## What changed

| | Dawn | Midday | Sunset |
|---|---|---|---|
| Sky | Klippad Sunrise 2, painted peach band | Kloofendal 43d Clear, light haze at the horizon | Kloppenheim 06, amber clouds, purple above, rose away from the sun |
| Sun height | 6° → 10° | 47° → 42.9° | 8.5° (unchanged) |
| Shadow of a 2.1 m Joshua tree | 12 m | 2.3 m | 14 m |
| Sun strength | 1.7 → 1.9 | 1.45 → 1.9 | 2.0 → 3.2 |
| Fog | pinker, starts at 100 m | bluer | dusty red |

Ambient light is stronger in every tone, the ground is about 1.5 times lighter (linear light), and the shadows are baked again
for the new sun heights. The new test `SkySunTests` checks that each sky's sun is within 5° of the light's direction.

## Colours (view ahead)

dE is the distance to the look target; smaller is closer.

| Tone | Sky top | Horizon | Far mountains | Near ground |
|---|---|---|---|---|
| Dawn | 33 → 21 | 41 → 24 | 11 → **18** | 38 → 16 |
| Midday | 27 → 19 | 8 → **19** | 12 → 11 | 26 → 11 |
| Sunset | 59 → 36 | 67 → 41 | 14 → 13 | 54 → 36 |

Ten of twelve are closer. Two are further away: the dawn mountains (lighter than the target) and the midday horizon (still too
blue). The sunset "horizon" box lies partly on the ridge and between the clouds, so its number stays high.

## Cost

Counted in the Editor per eye, at most: 33 draw calls and 124k triangles, as before. The three skies are 4096 x 1024 (approved exception to
the 2K rule): 1.9 MB → 7.5 MB calculated. All loaded textures: 35.2 MB → 40.5 MB.

## Still open

> Later on 22 Dec (`c7c4efb`) the five points Ughurlu asked to fix were worked on: the dawn stone, the dawn label, a more morning-like dawn,
> clouds and paler air at midday, and the naseberry's violet ground. Those pictures are the "before" side of `../phase5_2_ground/`. The list
> below is the state before that.

The `art-reviewer` agent looked at rounds 2 and 3. Its verdict on the last one: good enough to show; dawn's teal shadows and the
all-round orange at sunset are fixed. It leaves open:

- Dawn: sunlit stone and dry leaves turned from peach to mustard yellow. Fix: move the dawn sun colour back towards peach.
- Dawn from the view ahead alone could still be taken for early evening; next to the sunset it is clearly different.
- Sunset: the far range on the right stays pale against the rose sky.
- Dawn: the last letters of "GHOST" on the label are faint in the sun, better than in the first round but not as clear as before 5.1.
- Midday has no clouds straight ahead (the photo has only a few, near the sun) and is still mid-blue at the ridge.
- The naseberry response turns the ground violet. It did so before 5.1 as well; its values are unchanged.
- The shapes of mountains, shrubs and ground belong to later phases.
