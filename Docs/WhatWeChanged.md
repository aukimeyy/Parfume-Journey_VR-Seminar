# What we changed, and how it works

In simple words, for the whole team. State: 20 December 2026, branch `ughurlu/mojave-steps`. Nothing described here has been
tried on a Quest headset yet; it was tested in Unity on a Mac.

**Short version.** The app now runs a complete study visit: start panel, boutique, one fragrance world, survey, and a data
file. Mojave Ghost has a new desert, a new bottle with moving perfume, a test paper for the smell moment, and three times of day
that look clearly different. The other three worlds have the same rules and the same shared objects, but no content yet.

## 1. A visit, step by step

| Step | What the participant sees | What happens behind it |
|---|---|---|
| Start | The participant types the ID from the pre-survey (Kripa's panel) | The app opens one data file, for example `P07_W2.csv` |
| Boutique | A table with the one bottle that belongs to the world in this build | That world loads quietly in the background |
| Enter | Pick up the bottle, press ENTER; the room fades into a warm white glow and the desert appears from it | The boutique is removed from memory. There are never two worlds at once |
| World | Desert, stone slab, bottle, test paper, and a small panel with TOP, HEART, BASE | Each tone changes sun, sky, haze, sounds, drifting motes and the still life |
| Spray and smell | Press the bottle's top, spray the paper strip, bring it to the nose | `spray` and `key_moment` are written to the data file |
| Survey | "Back to the boutique", or 4 minutes are up: the boutique returns and Kripa's post-survey opens there, 20 questions in 6 tables | The visit is over, so there is no second trip into the desert. Every answer becomes a line in the same data file |
| End | A thank-you screen | FINISH (for the researcher) closes the file and opens the start panel for the next person |

## 2. The app's structure
- **Before:** everything was in one scene. **Now:** a small scene called Core always stays loaded (hands, panels, data file), and the
  boutique and the worlds are loaded and removed around it. This saves memory and lets each of us work in our own world scene.
- **World list:** one list says which code opens which world and whether it is "in the build". **Exactly one world may
  be ticked**, because nobody picks a world in the headset any more. A world that is not ticked cannot be started, and its empty bottle place no longer shows on the table. If only one bottle is left, it moves to the middle.
- **Scenes are made by code.** Menu **Tools > Perfume Tryout** rebuilds them. So change the builder, not the scene by hand, or the
  next rebuild will undo your change.

## 3. Hands, bottle and spray
- **Grip:** the bottle stays where your fingers touch the glass. Before, it jumped so that the fingers were inside it. It also follows
  the hand without lagging. Your hand turns more see-through while it holds something.
- **Letting go:** the bottle floats to the stone by itself after about a second. If the headset loses sight of your hand, the bottle
  waits in the air for 2 seconds first.
- **Spray:** take the cap off, lay the index finger of the hand that holds the bottle on the top and press. A finger of the other hand works
  too. It does not spray when you only move the hand, when you brush the top from the side, in the first half second after grabbing or letting go, twice
  within 0.6 seconds, or with the cap on.
- **Moving perfume (new):** the liquid's surface stays level when you tilt the bottle. When you move it, the surface leans, swings a
  little and settles. The computer only measures how the bottle moves and tilts the surface like a spring, so it costs almost
  nothing.

## 4. The bottle's look
- New model at real 100 ml size: about 6 cm wide and 9 cm tall, with a thick glass base, a glossy black cap and a white label. The
  sizes come from a photo, because the brand's pages give none. **Please measure the real lab bottle.**
- **Glass:** clear in the middle and brighter at the edges, as real glass is. It reflects the sky of the current tone.
- **Label:** stays white in every tone. Light may make it brighter or darker, never pink or blue.
- A soft shadow appears under the bottle only while it stands somewhere.

## 5. The test paper and the smell moment
- A white strip stands in a small stone to the right of the bottle.
- A spray counts as a hit if the strip is within 20 cm of the nozzle and roughly in front of it. It then looks damp.
- The **smell moment** is recorded when the sprayed strip is held within 15 cm of the head. The world becomes a little warmer for
  4 seconds and the strip glows softly, so the person watching the cast can see it.
- It is counted once. It can count again only after the strip was more than 40 cm away for 3 seconds.
- Let go, and the strip floats back to its stone.
- The thin engraved circle under the bottle glows only when the bottle or the strip is held near it.

## 6. The Mojave world
- **Land:** round, dark volcanic mountains instead of spiky grey ones, a gravel plain, and a dry wash with banks and pebbles that leads
  the eye to the horizon. The ground is exactly flat where people can walk.
- **Plants and stones:** creosote bushes, Joshua trees, yucca, cholla and barrel cactus, grass, and stones in three colours. A small
  program places them by rules: more near the wash, natural groups, nothing in front of the view to the bottle.
- **Why it can still run on a Quest:** near plants are detailed and far ones are flat pictures. Everything in one direction is joined
  into a few big objects. One view needs only 19–27 draw calls and 86,000–124,000 triangles; our limits are 150 and 150,000.
- **Shadows** are calculated once in Unity and stored in the models and one picture, for all three times of day. The headset
  only blends between them.
- **Three tones:** dawn has a low peach sun and blue shadows, midday a strong sun from behind right, and sunset amber light with violet
  shadows. The sky photos are turned so that their sun matches the light.
- **Still life:** real-size ingredients on a light stone tray, three per tone. Dawn: ambrette and naseberry. Midday: magnolia,
  sandalwood and violet. Sunset: cedarwood, vetiver and a small dish with softly glowing musk.
- **Motes:** smaller, warmer and fewer, and none between the eyes and the bottle.

## 7. Panels and the transition
- The tone panel is smaller, stands low on the left and always stays there. Before, it followed the head and covered the view. Its
  text is upright, because slanted text is hard to read in VR.
- The old blotchy transition is gone. The view fades through a warm white glow, and no signs show through it.

## 8. The data file
- One line per event: `time,event,object,value,detail`. The complete list is in `Docs/DataDictionary.md`.
- New: `spray` now comes from a real press, and `key_moment,test_paper` marks the smell moment. Since step 6.1 a fifth column, `detail`, says for a `spray` whether it was made with `one_hand` or the `other_hand`.
- No names, voice or pictures are stored.

## 9. What is the same in all four worlds
Standing place, bottle place, test paper and its stone, engraved circle, tone panel, spray and grip rules, transition, time limit and
data file. This matters because the world should be the only difference. A test checks the positions. If a world lacks a shared
object, menu **5d** adds it and changes nothing else. How to build your own world: `Docs/AddYourPerfume.md`.

## 10. How we check it
- Automatic tests: EditMode 67 of 67 passed; PlayMode 60 passed, 0 failed, 11 skipped on purpose; the project scan passed.
- A scan looks for silent mistakes, such as a missing sound or too many triangles.
- A camera tool takes six fixed pictures per tone and puts them next to real photos of the Mojave.
- Two checks were changed on purpose. The glass test now allows clear glass, but still fails if the glass disappears. The bottle may
  have 8,000 triangles instead of 3,000.

## 11. Where things come from
Mountains, plants, stones, still life and bottle were made in Blender by AI agents with fixed rules. Ground, rock and sky photos are
from Poly Haven (free to use). Plant colours and shapes follow public-domain photos of the US National Park Service. Sources:
`Assets/Perfume/CREDITS.md`, `Docs/art/reference/SOURCES.md` and `Docs/art/manifests/`. No brand pictures are in the project.

## 12. What is not finished or not known
- **Not tested on a Quest:** smoothness, colours, comfort, and whether grabbing and pressing feel right with real hands.
- The start panel still floats in a plain grey space, and the boutique's light is still simple.
- The sounds are generated, and nobody has reviewed them yet.
- How the right world is chosen once a second world is finished. The ID panel asks only for the ID.
- The other three worlds are empty starter scenes.

## 13. Where to change what

| I want to change | Where | Then run |
|---|---|---|
| Sun, haze, motes, sounds of a Mojave tone | `PerfumeSetup.Profiles.cs`, `MojaveTones()` | 3c, then 5 |
| Plants and stones | `Assets/Perfume/Models/MojaveFlora/scatter_rules.json` | 5 |
| Where the still life lies | `Assets/Perfume/Models/MojaveStillLife/stilllife_layout.json` | 5 |
| Bottle, glass, perfume | `PerfumeSetup.Bottle.cs` | 4 |
| How strongly the perfume moves | `LiquidWobble` on the bottle | nothing; 4 sets it back to the default |
| Tone panel | `BuildMenu` in `PerfumeSetup.Entrance.cs` | 6a |
| Boutique | `PerfumeSetup.Entrance.cs` | 6 |
| Which worlds are in the app | `Assets/Perfume/WorldRegistry.asset` | 6c |
| The app file for the headset | – | 8 |

The numbers are menu entries under **Tools > Perfume Tryout**.
