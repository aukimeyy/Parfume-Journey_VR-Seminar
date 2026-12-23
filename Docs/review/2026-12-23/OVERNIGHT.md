# Overnight record, 23 December

Ughurlu went to sleep and asked for all remaining phases to be done without questions, each time with the recommended option.
Nothing is pushed. Nothing here was checked on a Quest.

## Step by step

### 1. The four fixes
- **Done:** dawn mountains, granite boulders, pebbles, plants in the middle distance. Pictures and causes: `four_fixes/`.
- **Decided:** a granite picture from Poly Haven that was already on this Mac (CC0), and up to 348k triangles per eye for real plants
  instead of flat cards.

### 2. Rest of 5.4 (plants, stones, density): done
- **Done:** see `phase5_4_finish/`. More grass, two taller trees, clean trunks, greyer granite, clearings between the shrubs.
- **Decided:** the reviewer disliked the copied grass, but a first thinning showed more bare ground, so there is now more grass than before, in varied shapes.
- **Checked:** stills in three tones, cost (33 draw calls, 343,784 triangles per eye), independent review; EditMode 185 of 185, PlayMode 125 passed,
  0 failed, 13 skipped on purpose, scan passed, a filmed visit with the same logged events.

### 3. 5.5, the ghost flower, and the reviewer's corrections to 5.4: done
- **Done:** 26 plants in 7 clumps, half closed at dawn, open at midday, glowing at sunset; more Joshua trees in the middle distance, darker granite, grass in clumps,
  twigs on the floor. Pictures: `phase5_5_ghost_flower/`.
- **Decided:** no card and no logging for the flowers, so the study's procedure stays the same.
- **Found and fixed:** a new test failed because the builder heaped sand round the twigs on the teleport floor; the petals were white paper at first; the scan stopped at 501,260 triangles in the world (limit 500k), so the flowers use the lighter model and half the far Joshua trees are gone.
- **Checked:** EditMode 186 of 186; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit; at most 34 draw calls and 382,608 triangles per eye.

### 4. 5.6, sound: done, but nobody has listened to it
- **Done:** a wind bed for each tone (faint birds at dawn, crickets at sunset), footsteps on sand and gravel that follow the visitor's own steps, a far raven and a
  bee at midday. The player for steps and calls is shared code, in all five world scenes; the other worlds stay silent until they get clips.
- **Decided:** wren, quail, sparrow and dove are left out, because their licence pages could not be opened. The old sounds stay in the project as a way back.
- **Checked:** EditMode 198 of 198; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit. Loudness, loops and clipping were measured, not heard.

### 5. 5.7, final check: done, except for the Quest
- **Done:** before and after sheets, a filmed visit, cost, a new APK, the reviewer's last fixes, the "World quality bar" in `Docs/AddYourPerfume.md`, and a menu that
  puts a teammate's world together from a folder (**Assemble World From Folder**), tried with an example. Pictures and numbers: `phase5_7_final/`.
- **Decided:** the magnolia's glow stays as it is, because it belongs to the interactions. The old APK is kept as `Builds/PerfumeTryout_2026-12-22.apk`.
- **Checked:** EditMode 200 of 200; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit. Building the world twice: same scene (apart from random ids), same ground picture, same changed files; the contents of the mesh files were not compared.

## Needs Ughurlu
- Listen to `sound_preview/`; nobody has heard it yet.
- Wren, quail, sparrow and dove recordings are left out: their licence pages on iNaturalist could not be opened.
- A Quest test with the new APK (`Docs/perf/phase5_quest_measuring.md`, `Docs/TestingChecklist.md`).
- A decision on the magnolia: should its glow be weaker, so the petals can be seen?
- Git LFS is not set up in this repository, although `CLAUDE.md` asks for it; the 32 MB of new sounds are stored in git itself, like all files before them.
