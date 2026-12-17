# Mojave Ghost tryout: status

**Phase 2, in progress (2026-12-17).** Done and committed locally: the bottle glass fix, and the blockout of the new rocky
Mojave (simple shapes, baked light for dawn, midday and sunset). Pictures: `Docs/review/2026-12-18/phase2/blockout/`, numbers:
`Docs/perf/phase2_blockout_2026-12-17.md`. EditMode 49/49, PlayMode 37 passed and 10 skipped on purpose, scan passed. **Waiting for Ughurlu to approve the blockout before real
assets go in.** Still to do for this step: an APK with the new world (the one in `Builds/` is from Phase 1), the AI log, and the
rest of this file, which still describes the old desert.

**Handoff, 2026-12-17.** Branch `ughurlu/mojave-steps` (local, not pushed), on top of the group baseline on `main`. Phase 0
(baseline) and Phase 1 (one world at a time, start panel, session file) are done; everything below was checked in the Editor
only. **Nothing from Phase 1 has run on a Quest yet.** Next: the headset checklist below, then Phase 2 (environment, assets,
bottle look).

Byredo Mojave Ghost is reproduced as an academic study stimulus only. **Tools > Perfume Tryout > Build All (3-6)** rebuilds
everything, including shared files; teammates use **6 Build Entrance** instead (see `Docs/AddYourPerfume.md`).

## What a visit looks like

0. The app starts on the start panel in an empty grey space. The experimenter types the participant ID, chooses the world
   code, checks both, ticks that the consent form is signed and presses **YES, START**. Only Mojave Ghost (code 2) is in the
   build; the others answer "World 3 is not in this build yet".
1. The boutique fades in: warm off-white walls and a long white table 0.85 m ahead. Mojave Ghost is on the left, on a clear
   riser, with four ingredients on stone coasters and a spec card. Three empty bottles (Perfume 2–4) wait for the rest of
   the group. Only the bottle of the assigned world can be picked up; the others are for display.
2. Meanwhile the desert loads in the background and waits.
3. Picking the bottle up shows a card with the name and an **ENTER** button. Pressing it dissolves the room into a
   Mojave dry wash at dawn over 1.6 s (T1). You stay where you are, the bottle stays in your hand, and the boutique is
   unloaded.
4. A panel on your left picks the tone:
   - Top, dawn: the ghost flowers open, nesberries lie on a flat stone, ambrette pods stand nearby.
   - Heart, midday: violets, a magnolia branch and a sandalwood log appear.
   - Base, sunset into dusk: a cedar, cedar logs and musk veils appear, and the first stars come out.
5. The trigger sprays a mist with a hiss, plus a puff of the current tone's particles.
6. Putting the bottle on the sandstone rock in front of you, or letting go (it floats to the rock after
   1 s), only rests it there: the world stays. **Back to the boutique** on the panel is the only way out.
   It dissolves the desert back into the boutique (T2) and unloads it, and the bottle floats back to its riser.
   Picking it up again leads back to the same world.
7. After 4 minutes inside the world (time in the boutique doesn't count) a panel says the visit has ended. The post-survey
   will take its place. **FINISH (RESEARCHER)** closes the data file and opens the start panel for the next participant.

Everything in a visit is the same code for all four worlds. What goes into the data file: `Docs/DataDictionary.md`.

## Headset checklist for the friend with the Quest

Install `Builds/PerfumeTryout.apk` (built 2026-12-17, 78.2 MB) and use your bare hands, no controllers. Use the ID `T01`, so
the files are recognisable as tests.

1. **Start panel.** Does it stand in front of you at a good distance? Type `T01` with your finger, press OK. Press **3**: it
   should say "World 3 is not in this build yet". Press **2**. **YES, START** should only work after the consent tick.
2. **Boutique.** Does it fade in without a black flash? Try to pick up the other three bottles: they must not move or glow.
3. **Pick up Mojave Ghost** with a pinch or fist. Turn it, pass it to the other hand. Does the ENTER card appear?
4. **ENTER.** Is the dissolve comfortable? Does it stutter, especially in the first second of the desert? Does the bottle
   stay in your hand?
5. **Fog.** Do the far mountains fade softly into the sky? (This was missing in earlier versions.)
6. **Tones.** Press TOP, HEART, BASE on the left panel. Can you read it? Let go of the bottle: it should float to the rock.
7. **Back to the boutique.** How long does it take until something happens after the press? Pick the bottle up, ENTER again.
8. **Wait until the end** (4 minutes in the desert). The end panel should appear in front of you. Press FINISH: the start
   panel should come back. Run `T01` with world 2 again.
9. **Take the headset off** for 20 seconds during a visit and put it on again. Does it go on?
10. **Copy the files** off the headset: `/sdcard/Android/data/com.tum.mgthn0183.perfumetryout/files/`. There should be
    `T01_W2.csv` and `T01_W2_2.csv`. Send both, and write down anything that looked or felt odd.

## Stills (editor, 1.6 m eye height, 60° camera; the headset sees wider)

| | |
|---|---|
| ![Entrance](stills/1_entrance.jpg) Entrance overview | ![Table](stills/2_table.jpg) Table close-up: coasters, card |
| ![Bottle](stills/2b_bottle.jpg) Bottle on its riser (30° camera) | ![Overlay](validation/bottle_overlay.png) Model over the photo, 50 % |
| ![Dissolve](stills/3_dissolve.jpg) Mid-dissolve (T1 at 45 %) | ![Top](stills/4_top_dawn.jpg) Top: dawn |
| ![Top flowers](stills/4b_top_flowers.jpg) Top: ghost flowers, return rock | ![Heart](stills/5_heart_midday.jpg) Heart: midday |
| ![Heart side](stills/5b_heart_side.jpg) Heart: nesberry stone, creosote | ![Base](stills/6_base_sunset.jpg) Base: sunset, cedar, first stars |
| ![Base west](stills/6b_base_west.jpg) Base: towards the low sun | |

The stills come from the `CaptureStills` PlayMode test, which drives the real grab. It rewrites `Docs/stills`, so it
only runs when asked for by name (`-testFilter Perfume.Tests.MojaveGhostTests.CaptureStills`). The bottle in
the world shots is held by a stand-in hand to the right.

## Adjustable settings (codes for your updates)

### R: entrance

| Code | What | Now |
|---|---|---|
| R1 | Room | Round room kept; walls `#E9E4DC`, floor `#CFC8BD`, no dust motes |
| R2 | Table | 1.2 × 0.55 m, top at 0.92 m, 0.85 m ahead; matte white top, light-oak edge, recessed plinth. Grows by 0.9 m per perfume beyond one. |
| R3 | Bottle place | Real-size bottle on a 4 cm clear acrylic riser; the socket sits on the riser top |
| R4 | Ingredients | Four 9 cm stone coasters in an arc in front of the bottle (top → base, left → right), models fitted to 8.5 cm |
| R4b | Coaster labels | One angled label plate per coaster on the table's front edge: name 9–17 mm, layer, 3–4 word description |
| R5 | Lights | Mood light plus a soft table light; no shadows |
| R6 | Neutral state | As R1, light 0.7, exponential fog 0.004, room tone at 0.18 |
| R7 | Start point | Centre of the room facing the table; walk or teleport |

### I: interaction

| Code | Action | Controller | Hands |
|---|---|---|---|
| I1 | Pick up the bottle (the Enter card appears) | Grip | Pinch or fist |
| I2 | Spray | Trigger while holding | Not available |
| I3 | Take the cap off | Grip with the other hand, while the bottle is held | Pinch with the other hand |
| I4 | Move, turn | Thumbstick teleport, 45° snap turn | Point and pinch |
| I5 | Put down (stays in the world) | Put the bottle on the rock, or let go (floats there after 1 s) | Same |
| I6 | Enter, choose a tone, go back | Point at ENTER, TOP/HEART/BASE or Back with the other hand, trigger | Touch it with a finger |

### M: layers

| Code | Setting | Now |
|---|---|---|
| M1 | Blend between times of day | 2.5 s |
| M3 | Heart / base | Chosen on the tone panel (no timer since the group baseline) |
| M5 | Mist burst | 110 particles, about 1.2 s |
| M8 | Foveation | Fixed, high |

### T: transitions

| Code | Setting | Now |
|---|---|---|
| T1 | Entrance → world dissolve | 1.6 s; starts on ENTER, the assigned world is preloaded during the showroom |
| T2 | World → entrance dissolve | 1.6 s; starts on **Back to the boutique**, once the boutique has loaded again |
| T7 | Time in the world | 240 s, then the end panel (`World Seconds` on `SessionManager` in `Core.unity`) |
| T3 | Haze peak | 0.55 of the haze colour `#CCC9C2` (limit 0.8), at mid-dissolve |
| T4 | Spawn group fade-in | 1.5 s per group; groups stay once shown |
| T5 | Ghost flower bloom | 2.2 s from 18 % to full size, when the top layer starts |
| T6 | Dissolve pattern | Noise on the view direction from the head; the room and the desert are exact complements, so nothing shows through |

### W: world

| Code | What | Now |
|---|---|---|
| W1 | Sand floor | Flat 6 m walkable disc with teleport, dunes beyond, a dry wash curving about 9 m ahead |
| W2 | Mountains | Silhouette ring at 180 m, softened by linear fog |
| W3 | Wash stones | 26 smooth stones along the wash and near you |
| W4 | Creosote | 14 low bushes |
| W5 | Joshua trees | 4 at 8–25 m, with LOD0/LOD1 and blob shadows |
| W6 | Ghost flowers | 32 plants, half within 3.2 m, 0.8–1.5× of real size. Translucent two-sided petals, combined into 2 meshes, bloom in the shader. |
| W7 | Return rock | Sandstone `#CDB49A`, flat top at 0.96 m exactly under the table socket, soft glowing ring |
| W8 | Top / dawn | Sky `#F6D7C3` → `#F3B9A0`; sun pitch 8°, 0.75; pink low haze 9/s; wind and birds. Group: nesberries on a flat stone, 4 ambrette pods |
| W9 | Heart / midday | Sky `#CFE0F0`; sun pitch 55°, 1.0; lilac powder motes 26/s; breeze and bees. Group: 6 violet clusters, magnolia branch on a stone, sandalwood log |
| W10 | Base / dusk | Sky `#7A5A8C` → `#F2A35E`; sun pitch 3°, 0.7; stars 0.75; amber embers 18/s; crickets. Group: cedar at 6.5 m, cedar logs, 3 musk veils |
| W11 | Fog | Linear: 12–150 m (dawn), 30–220 m (midday), 10–140 m (dusk) |
| W12 | Shadows | No realtime shadows; blob shadows under trees, rocks, groups and you |

### B: bottle

| Code | What | Now |
|---|---|---|
| B1 | Model | Blender script from the trace: 90.2 mm tall, body 60.7 × 56.0 mm, 2,752 triangles |
| B2 | Glass | Custom glass shader: clear tint, olive edge `#87905F` stronger at the 5 mm base slab, fresnel, baked studio cubemap |
| B3 | Liquid | Pale straw `#F3EFD6` at alpha 0.25, separate mesh, drawn before the glass |
| B4 | Cap | Piano black, removable while the bottle is held; snaps on within 2 cm; otherwise floats back after 1.5 s |
| B5 | `sprayRequiresCapOff` | false (spray works with the cap on) |
| B6 | Label | Jost Regular on a 2048 × 1225 texture, `#F2F1EE` paper, `#1A1A1A` ink |
| B7 | `showBox` | false (the white box is optional) |

### C: spec card

| Code | What | Now |
|---|---|---|
| C1 | Board | 40 × 30 cm on an oak stand, 70° to the table, right of the bottle |
| C2 | Title | BYREDO 12 pt spaced over MOJAVE GHOST 30 pt, then *Eau de Parfum · 100 ml* |
| C3 | Rows | 7 bulleted rows with bold labels, 8.5–10.5 pt (shrinks if a row wraps) |
| C4 | Pyramid | Three tiers (top narrow → base wide) with the note lists |
| C5 | Ingredients, footer | Small print 7 pt; footer *Pick up the bottle and press Enter to step into its world.* |

All card text lives in the profile's `specCard` data. The card is generated from it, so new perfumes
reuse the layout.

## Checks

| Check | Result |
|---|---|
| Automated tests (`Perfume.Tests`) | See `Docs/TestingChecklist.md` for the latest run and counts |
| Silent-bug scan (**7 Scan for Silent Bugs**) | No `SCAN FAIL` on 2026-12-17; it now also checks Core, the registry, the build's scene list and the fog settings of the worlds |
| Project Validation (Android, OpenXR) | 0 errors, 2 warnings (2026-12-07): the same SSAO notice, reported by OpenXR and by Meta Quest Support, for a renderer the tryout does not use |
| Development APK | `Builds/PerfumeTryout.apk`, 78.2 MB, 0 errors (2026-12-17). **Not installed on a Quest yet** |
| Draw calls, measured (Mojave Ghost) | 36–60 draw calls and 31k–40k triangles per view, the same before and after Phase 1 (`Docs/perf/phase1_2026-12-17.md`) |
| World budget estimate (Mojave Ghost) | About 121 draw calls after static batching (limit 150), 67,812 triangles at the nearest LOD (limit 150k), 500 particles at most in the world systems (limit 800); peak 650 on screen in the test with mist |
| World meshes in memory | About 2.4 MB of meshes (editor count). Textures are small (≤ 1024, ASTC); the 250 MB limit needs a device memory capture. |

## Verified, and not yet

| Area | State | How |
|---|---|---|
| Hold → Enter prompt, no world until ENTER | Verified | PlayMode test |
| Full visit from start to end for all four codes: one world at a time, boutique unloaded, data file complete | Verified in the Editor | PlayMode test |
| ENTER → world loads additively, entrance unloaded after T1, bottle stays held | Verified | PlayMode test |
| Put on the rock → the world stays, tones still switch; Back → world unloaded, bottle floats to its riser | Verified | PlayMode test |
| Drop → floats to the rock after 1 s → the world stays; picking it up again keeps the world | Verified | PlayMode test |
| Back button → boutique with the bottle still in hand, prompt again | Verified | PlayMode test |
| Tone buttons → spawn groups (no timer) | Verified | PlayMode test (reveal globals) |
| Four slots: three empty Mojave-shaped bottles, each with its own starter world | Verified | PlayMode test |
| Never two worlds at once (two dummy profiles, preload + switch) | Verified | PlayMode test |
| Cap off and snap back; spray with the flag false and true | Verified | PlayMode test |
| Particles ≤ 800 through every layer while spraying | Verified | PlayMode test (peak 650) |
| Card text and layout | Verified | Test checks the text; stills checked by eye |
| Phase 1 on the headset: start panel by hand, loading time, stutter, data file | Not yet | See the checklist above |
| Looks right in the headset | Not yet | Editor stills only |
| 72 fps holding and spraying, per layer | Not yet | The headset was not connected during this run |
| Comfort of the dissolve and haze | Not yet | Needs you in the headset |
| Sounds | Not yet | Generated by script; nobody has listened to them yet |
| Hand tracking: grab bottle, take the cap off | Not yet | Not tried by a person |

## Estimated values and how they were found

| Value | Estimate | Source |
|---|---|---|
| Image scale | 0.1083 mm/px | Own trace of the front photo, scaled by the brief's volume method (108 ml brim + 40–60 cm³ glass) |
| Bottle outline | Total 90.7, body 60.7 × 56.0, cap 32.6 × 38.0 mm | Own trace; see the table below for differences from the brief above 3 % |
| Label | Arc 66.7 × 39.9 mm, 8.4 mm above the glass bottom | Own trace (the brief said 6.2 mm; the photo shows 8.4) |
| Text | Cap heights 2.9 / 4.4 / 1.5 mm, widths 18.7 / 50.6 / 17.7 mm | Own trace; letter spacing fitted per line in Blender |
| Glass thicknesses, radii, sprayer, liquid fill | Base 5, walls 2.5, shoulder 3.5 mm; ferrule 20, actuator 14 × 10 mm; 95 % full | Brief (hidden in the photo) |
| Colours | Glass edge `#87905F`, paper `#F2F1EE`, ink `#1A1A1A`, liquid `#F3EFD6` | Brief |
| Ingredient sizes | Nesberry 7 × 6 cm, violet flowers 2 cm, magnolia 12 cm, cedar block 8 × 5 × 4 cm | Brief; shapes modelled by eye |
| Ghost flower | 10–40 cm plants, 3.5 cm cup flowers with dots | Brief; botanical descriptions |
| Ingredient descriptions on the coasters | e.g. "ripe, honeyed, caramel fruit" | Written for this tryout |
| Return rock height 0.96 m | Table top 0.92 m + 4 cm riser | So the bottle returns to the same spot in both places |

## Choices that differ from the brief

- **Coaster labels.** Text of 12 mm cap height does not fit a 9 cm coaster's edge, so each coaster has
  an angled label plate on the table's front edge, with text auto-sized from 9 to 17 mm.
- **Card sizes.** "Title 30 mm, rows 16 mm" is read as line pitch. The title is 30 pt and the rows are
  10.5 pt with 12 % extra line spacing, which gives about 16 mm per line on the 40 × 30 cm board.
- **Bottle materials.** The bottle uses 4 materials plus the label (glass, liquid, cap, metal) instead
  of 3 plus the label, because the liquid needs its own draw order.
- **Cap.** It can only be taken off while the bottle is held. A dropped cap floats back. The cap is on
  an interaction layer the sockets ignore; otherwise the riser's socket took the cap when you lifted
  the bottle.
- **Hands.** Hands cannot spray: there is no trigger on a hand. Same as before.
- **Trace tools.** The trace uses Blender's Python with numpy, because Pillow and OpenCV are not installed.

## Adding another perfume

**Tools > Perfume Tryout > New Perfume…** asks for a name, a brand and an optional bottle prefab. It:

- copies the world template into `Assets/Scenes/Worlds/<Name>_World.unity`;
- writes a profile with a neutral starter world (morning, day, evening; no sounds or particles);
- adds the perfume to the shelf and, with the next free code, to the world registry, and rebuilds the table, which grows by
  one slot.

Fill the new world's Top, Heart and Base groups in its scene. Only one world is ever loaded.

## Bottle trace: differences above 3 % from the brief

`Tools/Blender/trace_reference.py` repeats the brief's trace on the front photo
(`Docs/validation/trace.json`). The script uses Blender's bundled Python and numpy because Pillow and
OpenCV are not installed. Scale: 0.1083 mm per pixel (brief: 0.110, −1.5 %, inside the brief's ±4 %).
One pixel is 0.11 mm, so small parts move by several percent with a single pixel.

| Measurement (mm) | Brief | Trace | Difference | Used in the model |
|---|---|---|---|---|
| Label bottom above the glass bottom | 6.2 | 8.4 | +35 % | trace (8.4) |
| Label height | 41.5 | 39.9 | −3.9 % | trace (39.9) |
| Collar visible gap | 1.8 | 1.7 | −5.6 % (1 px) | trace |
| `BYREDO` top from label top | 6.3 | 5.7 | −9.5 % | trace |
| `MOJAVE GHOST` top from label top | 19.5 | 18.8 | −3.6 % | trace |
| `EAU DE PARFUM` cap height | 1.4 | 1.5 | +7 % (1 px) | trace |

All other values agree within 3 %:

| Measurement | Brief | Trace |
|---|---|---|
| Total height | 90.8 | 90.7 |
| Body | 61.4 × 55.5 | 60.7 × 56.0 |
| Cap | 33.4 × 38.6 | 32.6 × 38.0 |
| Cap straight part, dome | 15.8, 17.6 | 15.5, 17.1 |
| Collar width | 30.4 | 31.2 |
| Label arc width | 67.7 | 66.7 |
| Line widths | — | match to 0.7 mm |

The model follows the trace, so the overlay
(`Docs/validation/bottle_overlay.png`) lines up with the photo: height error −0.48 %.

In `bottle_validation.json`, `cap_height_mm` is the full ink height of each line. That includes the J's
descender and the round letters' overshoot, so it reads 6.0 for `MOJAVE GHOST`, whose letters are
set at 4.4 mm cap height.
