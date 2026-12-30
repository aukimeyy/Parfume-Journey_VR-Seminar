# Blanche world: status

Read this first before working on the Blanche world (study code **3**, table slot **Perfume 4**, scene
`Assets/Scenes/Worlds/Perfume4_World.unity`). Branch: `isilay_blanche`, made from `main` and then brought up to
`ughurlu/dry-run-fixes`.

## What it is

A pale wooden deck in a mountain meadow, washing lines with white linen in a light wind, a basket of washed linen, roses on the
left, peonies on the right, violets ahead, folded linen and sandalwood on a bench. Notes from Isilay's brief: Aldehyde, Rose
Centifolia · Peony, Violet · Musks, Sandalwood.

| Tone | Light | What appears (and stays) | To pick up on the table |
|---|---|---|---|
| Top | cool, fresh morning | rose bushes | soap (Aldehyde), Rose Centifolia |
| Heart | bright, open noon | peony bushes, violets | Peony, Violet |
| Base | warm, soft light | sandalwood on the bench | folded linen (Musk), Sandalwood |

Shared parts (rock, strip, cards, teleport floor, sounds' code) come from the same builder code as in every world and stand in the same
places; only their stone is paler. The ingredients' table stands where the Mojave has its tray.

**The sun stands still.** Sun and sky light are baked once and apart, without colour, so shadows are the same in the three tones
and only colour, strength, sky and air change. Don't move `sunPitch` / `sunYaw` in the profile without baking again.

## How it is made

1. `python Tools/Blender/Blanche/fetch_sources.py`: the five Poly Haven sources (CC0), not in git.
2. `simulate_linen.py`, `simulate_heap.py`: the cloth. `build_blanche_world.py`: the detailed look scene (pictures in `Docs/review/blanche/look/`).
3. `quest_kit.py`: `build`, then `items`, `verts`, `ground` and `map` (the last three for `sun` and `sky`), then `export`. About 7 minutes.
4. `build_blanche_sounds.py`: beds, steps, flaps of a sheet, the aldehyde's chime.
5. Unity: **Tools > Perfume Tryout > 5h Build Blanche World**. It writes profile, materials and scene again: change the builder
   (`Assets/Editor/PerfumeSetup.Blanche.cs`), not the scene by hand.

Shader: `Assets/Perfume/Shaders/PerfumeBlanche.shader` (baked light, wind in the vertices, soft shoulder for white cloth).

## Checked and not checked (2026-12-30)

- EditMode 314 of 314, PlayMode 328 passed, 16 failed, 23 skipped on purpose (none of the 16 comes from Blanche, see STATUS_Blanche.md), scan passed. at most 37 draw calls and 112,383 triangles per eye.
- The 16 failing PlayMode tests, run again on Isilay's Windows laptop in a copy of the project **without** Blanche: 4 `JourneyTests`
  (the XR device simulator finds no keyboard in batch mode), `SprayLogTests.AFreeFingertip...` and `CapLeftInTheAir...` fail there too.
  10 `FingerTouchTests` need a steady frame rate and change from run to run on this laptop. Passed of 10, in separate runs: with
  Blanche 0, 0, 10, 0, 1; without Blanche 10, 0, 4. On Ughurlu's Mac all passed on 27 Dec (his log); run them there once more with this branch.
- **Not checked:** anything on a Quest (frame rate, reach, how the wind feels), the sounds by ear, the ingredients with a real hand.
- `Measure_World` run for all four codes at once fails on Windows after the first (it deletes a log file that is still open); run one
  code: filter `Measure_World(3)`.

## To see it in the Editor

Open `Assets/Perfume/WorldRegistry.asset`, tick **In Build** for Blanche and untick Mojave Ghost, open `Assets/Scenes/Core.unity`,
press Play, enter an ID and press YES, START: it opens the one ticked world. Don't commit that tick.

## Open

- The bottle is still the shared empty shape; a Blanche bottle is a job of its own.
- Peony and rose heads look a little like paper from close up. A church and a small tower are in the sky photo.
- Slot Perfume 4 was planned for Kripa and Perfume 3 for Ya-chun: tell them.

## Headset checklist

1. All sheets move softly, none looks stiff or jumps; no flicker in the grass.
2. Change the tone three times: light and sky change, nothing stands in the wrong tone.
3. Pick up each of the six ingredients; the card appears; it goes back on the table.
4. Steps sound like boards on the deck and like grass beside it.
5. 72 frames per second, looking ahead and to the left (most linen).
