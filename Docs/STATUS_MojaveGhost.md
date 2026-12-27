# Mojave Ghost tryout: status

Read this first in a new session. It holds the current state, what is open, the headset checklist and the settings. Details of
a step are in `Docs/TestingChecklist.md` (checks and results), `Docs/AI_Usage_Log.md` (what was done) and git. The long version
of this file, with every handoff in full: `git show 4aee04e:Docs/STATUS_MojaveGhost.md`.

## Where it stands (2026-12-27)

- **Code version:** `ughurlu/mojave-steps` holds the dry-run version of 21 Dec ("dry run version on 1221", from the team's branch
  `mojave-Interactions`, pulled on 22 Dec). Nothing is pushed without Ughurlu's OK.
- **In the app:** Core, boutique, the Mojave world (Phase 4 land, plants, stones, bottle, still life), and Kripa's ID and
  post-survey panels. The other three worlds are empty starter scenes with the same shared parts.
- **Phase 5, world quality** (branch `ughurlu/mojave-world-quality`, from `ughurlu/mojave-steps`): 5.0, the baseline, is done
  (`Docs/perf/phase5_baseline.md`; brief: `Docs/prompts/phase-5-world-quality.md`). 5.1, light, sky and colour: Klippad (dawn, sun 10°),
  Kloofendal with thin clouds from Rustig Koppie (midday, 42.9°) and Kloppenheim graded to amber (sunset, 8.5°); its five open points were
  fixed on 22 Dec (`c7c4efb`). 5.2, ground and slab, is done:
  `Docs/review/2026-12-22/phase5_2_ground/`. Part of 5.4 was brought forward (low shrubs, tall Joshua trees, grass tufts, branches,
  stonier ground): `Docs/review/2026-12-22/phase5_4_shrubs/`. **5.3, the distance, is done:**
  a picture ring beyond 130 m for each tone, low granite boulders behind the visitor, new Joshua crowns: `Docs/review/2026-12-23/ring_and_boulders/`.
  Four fixes after it (dawn mountains, granite, pebbles, middle distance): `Docs/review/2026-12-23/four_fixes/`.
  The rest of 5.4 (more grass, taller trees, clean trunks, clearings): `Docs/review/2026-12-23/phase5_4_finish/`. **5.5, the ghost flower, is done:** `Docs/review/2026-12-23/phase5_5_ghost_flower/`. **5.6, sound, is in, but nobody has listened to it:** one minute per tone in
  `Docs/review/2026-12-23/sound_preview/`. Back to the old sounds: set `s_OldMojaveSounds` in `PerfumeSetup.Profiles.cs` to `true`, then run menu 3c. **5.7, the final check, is done except for the Quest:**
  `Docs/review/2026-12-23/phase5_7_final/`. What was done overnight, step by step:
  `Docs/review/2026-12-23/OVERNIGHT.md`.
  The ring's pictures come from `Tools/Blender/build_mojave_ring.py` (20 to 40 minutes per tone); if a sun in the profile moves, render them again;
  if only a sky picture changes, run its `compose` stage (a minute). The six pictures and the dawn sky from before 6.4 are in `Art/Work/ring_before_6.4/` (not in git) and in commit `e8cf40e`. Frame rate on a Quest:
  `Docs/perf/phase5_quest_measuring.md`, still to be done.
- **Phase 6, fixes after the dry run** (branch `ughurlu/dry-run-fixes`, from `ughurlu/mojave-world-quality`; brief:
  `Docs/prompts/phase-6-dry-run-fixes.md`): **6.0, the five bugs found in the code, is done** (spray with the cap on, lost hand with an
  ingredient, tipped cap, cap flying to the hand, sudden end at 240 s). **6.1, spraying with
  one hand, is built, but no real hand has tried it:** see "Spray" and "Test readout" below. In the same step, on Ughurlu's wish: a more
  realistic mist (`Docs/review/2026-12-23/spray_new_*.jpg`) and collision boxes exactly as big as the items. **6.2, every
  ingredient can be picked up, is built, but no real hand has tried it:** see "Ingredients" below; video, pictures and box list:
  `Docs/review/2026-12-23/every_ingredient/`. **6.3, cards, panels and
  survey, is built, but no real hand has tried it:** see "Strip", "Cards", "Buttons", "Tray shadow" and "Cap" below; pictures:
  `Docs/review/2026-12-23/cards_and_survey/`. **6.4, light on the mountains, is done,** and in the same step
  the smell strip moved to place A, between bottle and tray: `Docs/review/2026-12-23/mountains_and_strip/`. Neither has been seen on a Quest.
  **6.5, other faults in the Mojave world, is done:** magnolia, naseberry green, slab, middle distance, bark, and a list of all sounds:
  `Docs/review/2026-12-23/mojave_faults/`, `Docs/review/2026-12-23/sound_preview/SOUND_LIST.md`. Not seen on a Quest.
  **6.6, the boutique, is done,** and before it two faults left from 6.5, the magnolia bud and the slab's right end: `Docs/review/2026-12-23/boutique/`,
  `bud_*.jpg` and `slab_end_*.jpg` in `Docs/review/2026-12-23/mojave_faults/`. Not seen on a Quest.
  **Before the Quest test (24 Dec), done:** the six small faults left from 6.0 to 6.6, a review of all code of the branch, and what it found; see
  "Buttons", "Cards" and "Start room" below, pictures in `Docs/review/2026-12-24/before_the_quest_test/`. 6.7 waits for the Quest results.
  **Items as in real life (24 Dec), done:** same models on the table and in the desert, one cut naseberry, real violets, the cap card only in the last tone:
  `Docs/review/2026-12-24/real_items/`. Not seen on a Quest.
  **Quest test of 24 to 26 Dec** (one person, mostly the right hand): `Docs/review/2026-12-26/quest_test/RESULTS.md`. Spraying with the holding hand
  works on a Quest with both hands (35 sprays from 35 recognised presses in one recording) once the finger lies right; the first posture failed.
  **6.7, first half, is done (27 Dec):** the faults of that test are fixed, see "Grip", "Spray", "Buttons", "Solid stone", "Headset speed" and "Cap" below. **Still to do in 6.7:** repeat the
  spray test with 3 people (`Docs/QuestChecklist.md`), then build APK 2 for participants, without the readout. No plants were cut.
- **Tests:** EditMode 307 of 307; PlayMode 344 passed, 0 failed, 22 skipped on purpose; scan: all checks passed
  (27 Dec, batch mode in the Editor, not on a Quest).
- **APK for the Quest test:** `Builds/PerfumeTryout.apk`, built 27 Dec, with everything up to here and the **readout on, so not for
  participants**; not started on a Quest yet. Checklist for the friend: `Docs/QuestChecklist.md`. Older ones: `Builds/PerfumeTryout_2026-12-24_quest_tested.apk` (the one tested on 24 to 26 Dec), `Builds/PerfumeTryout_2026-12-24_before_real_items.apk`, `Builds/PerfumeTryout_2026-12-23_APK1.apk` (6.0 to 6.3).
- **Test film:** `Docs/review/2026-12-27/after_the_quest_test/film/interactions.mp4` (not in git; 2:10, with sound), a whole visit in the Editor from the start panel to the
  survey, with the spray in the last tone. Hands are invisible in it, and the finger is a plain stand-in.
- **Frame cost** in the Editor, one eye: at most 37 draw calls and 390,255 triangles in the Mojave (27 Dec); every scene, before 6.5: `Docs/perf/frame_cost_2026-12-23.md`.
- **Clean-up on 22 Dec:** the unused Phase 2 desert code and its generated files are deleted; the world is unchanged.

Byredo Mojave Ghost is reproduced as an academic study stimulus only. **Tools > Perfume Tryout > Build All (3-6)** rebuilds
everything, including shared files; teammates use **6 Build Entrance** instead (see `Docs/AddYourPerfume.md`).

### What the interactions do now

All cues, cards and rules below are shared code; only texts, colours and values are Mojave's (`MojaveResponses()` and
`MojaveTones()` in `PerfumeSetup.Profiles.cs`, menus 3e and 3c).

- **Grip:** a closed hand (fist) takes the bottle and the ingredients, a pinch does not. The strip takes a pinch, the cap either (6.7). Hands have no far ray (6.7): they take only what is within 10 cm of the fingers. A pinch closes at 0.85 and opens at 0.7 (`HandSettings`, menu 6d). Held things follow the palm (`GripAnchor`), so thumb and fingers do not move them. If the holding hand loses tracking, the
  bottle, the strip and the ingredients hang still for 2 s, then float to their place (one rule, `TrackedHand.WaitAfter`).
- **Holding the bottle or an ingredient:** picked up with a fist as before; then only middle, ring and little finger count, so the index is free (ingredients since 6.7). The
  bottle moves up to 40 mm within 0.12 s, so that the nozzle lies under the index finger, and keeps its rotation.
- **Spray:** only with the cap off; a press on the cap does nothing. The index finger of the **holding** hand rests above the nozzle for
  0.15 s, then presses: 10 mm down or 0.12 more bend, within 0.08 to 0.5 s, both measured against the palm. A fingertip the headset only
  guesses never sprays, nor does one that jumps. To get ready the tip must lie at least 70 mm above the base, or 60 mm if it is within 25 mm of the nozzle's axis (6.7, from the Quest recordings) (an index bent round the bottle lies
  lower, so squeezing does nothing), and a press counts only once the tip is down to 100 mm; the brief had only the box. The free hand's index still works. All values: `Assets/Perfume/HandSettings.asset` (menu 6h). The thumb press is
  off; its code and menus 6e/6f stay.
- **Mist:** a fine stream for 0.25 s, a soft cloud that slows down and fades, a few droplets (menu 4d). Away from the visitor, 10° up.
- **Test readout:** menu 6i switches it on or off; **off for participants**. While a bottle is held it shows whether the index is tracked,
  where it is, travel, bend, ready, pressed and why a press was refused, and writes 20 rows a second to `press_test_<date>.csv`.
  On each hand it also shows two dots, the point that presses buttons (sand) and the tracked index tip (blue), and how far apart they are (6.3).
- **Strip:** stands between the bottle and the tray in all four worlds (x 0.15, z 0.62; `k_PaperRest`, menu 5d moves it in worlds built before) and stays on its stone. A puff hits it within 0.2 m of the nozzle and 25° of the mist. Cards: "Remove the cap." shows only
  in the last tone, BASE (`SprayHintCard.LastTone`, 24 Dec), never before 30 s in the world, while the cap is on, bottle held or on the rock, and never again once the
  strip was sprayed. A visitor who never chooses BASE never sees it. Taking the cap off and spraying work at any time. Bottle held, cap off, strip dry: the aim card. Strip damp: "Want to smell it? Pick it up." After 10 s without
  a spray the aim card adds: "You can also press with your other hand." Any hand whose fingers are within 5 x 5 x 16 cm round the strip and
  touch nothing else takes the strip (`TestPaper.InGrabZone`); the zone is not a collider and pushes nothing.
- **Cards** (6.3, `WorldCard`): only one shows at a time. The item picked up last goes first, an ingredient before a spray hint; the other
  comes back when that item is let go. A card finds a free place beside or above the strip, the bottle, the tone panel and every held item
  (`CardClearance`); in the pictures only the strip's card still touched the box round the tray (2.3 degrees) or the bottle (1.1), and a card a sliver of the held cedar (0.2). Hint text 10 mm, ingredient text 9 mm, board 88 % opaque.
- **Buttons** (6.3, `FingerButton`): only an index fingertip presses, once per touch, with a hover and a pressed look and a click; no button
  takes a second press for 0.25 s. The same finger counts again once it was 12 mm away, or 5 mm for 0.1 s (6.7: quick taps that came back only 8 mm were lost). A hand's pinch and far ray do nothing on buttons (controllers, development only, keep their ray). Survey answers are 14 mm apart, rows at least 12 mm.
  The start, ENTER and survey panels stand 50 cm from the eyes; the tone panel stays where it was. ENTER sits 3 cm below eye height, above the
  perfume card (6.6; menu 6k). During the survey the card's stand, the empty label plates and the riser are hidden.
  A copy of the perfume card stands beside ENTER, on the side of the free hand, because the bottle in the hand hides the one on the table.
  Three ways the toolkit (3.3.2) lost a touch are closed (`FingerPoke`, and "Finger Memory Reset" in Core): after a hand was lost and found it took no touch for 0.3 s; a tip exactly in the
  button's plane was forgotten; and while only one panel was on screen it took no button drawn after the last one until the finger was 10 cm away, so OK did not work after a digit (probably hidden while the readout is on, which brings panels of its own; so it would have hit the version for participants).
  A hand that holds something presses nothing, also not when it lets go.
- **Start room** (`StartRoom`): a plain floor and wall around the start panel, gone before the boutique shows.
- **Tray shadow** (6.3, `TrayShade`): each ingredient's baked shadow leaves the tray as the item is lifted and comes back with it.
- **Solid stone** (6.7, `StaysOnTop`, menu 5g): a held cap or ingredient never sinks into the table, the stone or the tray, and a cap let go lands on them. Before, the desert's stone was only a picture outside the bottle's rock. It never pushes the held bottle, which still goes through it.
- **Headset speed** (6.7, `QuestPerformance`, menu 6l): asks for SustainedHigh on CPU and GPU.
- **Cap:** physical once taken off; with the other hand's fingers within 15 mm of it, the hand takes the cap and not the glass (6.7); snaps on only within 2 cm and 25° of upright. Let go otherwise within 5 cm of the nozzle, or up to
  15 cm above the bottle, it slides off to the side in 0.25 s and falls there. It waits where it lies, however far the bottle goes;
  only a cap that fell (0.4 m below its surface) floats back, after 1.5 s. If its hand loses tracking it hangs still for 2 s, then falls. It never goes
  through the glass, also when it falls from high up or the bottle moves or turns under it. It counts as the bottle for gaze only while it is on.
- **Ingredients:** all nine in the world and all four on the boutique table can be picked up with a closed hand; let go, they wait 0.6 s and
  float back. In the world only while their tone shows, with a hint glow until the first pick-up and a card while held. Ambrette, sandalwood,
  violet, vetiver and musk do nothing else (the musk keeps its own warm glow). On the table: no card, no glow, and it never counts as
  the first pick-up in the world; ENTER puts a held one back before the room fades. Several close together: the hand takes the one whose
  surface is nearest (`HandReach`: XRI's own hand sees only 10 boxes at a time). They push nothing.
- **Cedar (sunset):** amber hint glow until the first pick-up; then one wooden note, and the whole view turns warmer and drier for
  the rest of the visit, in every tone. A card shows while it is held.
- **Prefabs:** menu 4 also rewrites the bottle prefabs and their materials without the later steps' settings (glass, mist): restore those files from git after running it.
- **Naseberry (dawn):** one fruit cut in two; the halves lie together in the same light, each with its own glow and card. After both were picked up: a chime, the plants
  turn a spring green, each a little differently, fully up to 8 m and fading out to 20 m (6.5), warmer light, gold motes; then once a "Look around" card. Only at dawn; it returns there without the chime.
- **Magnolia (midday):** a softly glowing bud with a halo that breathes behind it (6.5: petals never brighter than 91 % of white by the shader, haze and mist on top; 6.6: smooth, wrapped petals from `Tools/Blender/build_magnolia_closed_bud.py`, the bud covers the folded petals for 0.9 s and then fades over 1.1 s). The first pick-up opens it petal by petal in 4 s (PetalSplit; Crossfade
  is kept behind the Mode field of `IngredientBloom`), then clearer light, white mist and a soft pad until midday is left.
- **Time limit:** at 240 s a running smell (the 4 s swell, or the damp strip still at the nose) or an opening flower may finish, 5 s
  at most; otherwise the world ends at once.
- **Return:** Back or the time limit logs `world_end`, empties both hands (a held bottle then writes `release`), puts the cap on,
  and brings bottle and strip home. The survey hides the bottle.
- **Boxes:** the collision box of the bottle, cap, strip and every ingredient is exactly as big as the item (menu 5e), without extra room.
  An ingredient has 2 to 12 small boxes that follow its shape. Vetiver, musk and cedar nearly touch, so some of their boxes end up
  to 6.5 mm short of the item next to a neighbour. Teammates: menu 5f (world), 6j (table).
- **Data:** the file has a fifth column, `detail`: `one_hand` or `other_hand` for a `spray`, `boutique` or `world` for the `grab` of an ingredient, empty in all other rows. Each ingredient pick-up writes one `grab` row. See `Docs/DataDictionary.md`.
- **Air:** no floating motes in any tone; only a spray, the smell moment and the responses above make them.

### Kripa's panels

The ID panel asks only for the participant ID; consent is in the Qualtrics pre-survey. **A build must have exactly one world
ticked In Build**; with two, the start panel refuses to start. The post-survey (20 questions, 6 tables) opens in the boutique
after the visit, and its answers go into the one file of the visit. Kripa's newer survey (`journey/questionnaire-panels`,
23432a6) is **not** merged.

## Open

**Needs a decision or a fix**
- Merge Kripa's survey update? It changes H1's question codes.
- How a world is chosen once a second one is finished (the ID panel does not ask).
- Should the rock stand closer to the start spot? It is about 1.7 m away, so a small boundary shows the real room. A change
  would apply to all four worlds.
- The real lab bottle has not been measured; the model's size comes from a photo.

**Known, not fixed**
- **Frame rate on the Quest (26 Dec):** 72 fps most of the time, but 21 of 200 seconds below 72 and 13 below 70, lowest 59; the headset ran mostly at CPU level 2 and often at GPU level 2.
  The app now asks for more (`QuestPerformance`). If tones still drop below 72 after that: cut far shrubs first, then grass, then stones; never the ghost flowers.
- Everything lies 0.6 to 1.1 m from the start spot and hands have no far ray any more, so the visitor has to step up to the table and the stone (checklist 2f).
- In the first Quest posture the left index lay behind and left of the nozzle, at the glass's edge. The lower limit does not help there; only laying the finger on top does.
- Up to 389k triangles per eye with the bottle in hand (456k in one view from the edge of the floor), over the team's 150k warning (Phase 5 allows 500k).
- The ghost flower's leaves are shorter and broader than in the photos; single grass tufts have too wide blades, seen when crouching.
- The showroom light is simple. The round-2 art fixes of Phase 4 had no third review.
- At an eye height of 1.45 m, with the bottle 20 cm from the strip, the aim card stands beside the bottle and its outer corner is 34 degrees from the middle of the view.
- The first ENTER may stutter: the shader warm-up does not cover everything, and Unity advises against this kind on Vulkan. The right one
  (`GraphicsStateCollection`) has to be recorded on a Quest. First see whether anyone notices a stutter (checklist 7a).
- One-hand spraying needs the headset to call the index tip "tracked" (`onlyTrackedTip` in `Assets/Perfume/HandSettings.asset`) while it rests on the nozzle. If it
  does not (checklist 1b2), set it to 0 and repeat "10 pick-ups, no spray".
- Seen in the review, left alone until a Quest shows them: a fist whose fingers cannot be read stays closed; opening the hand over the cap while still pinching may take the cap.
- The file has no row for taking the headset off, and nothing warns when an ID was used before (the second file gets `_2`). Both would change the data; the team decides.
- An APK built over an older one can carry empty space (212 MB instead of 139 MB on 23 Dec); it works the same. For a clean file, move
  `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/incremental/packageDebug` away first. The step from 95 to 139 MB in Phase 5 was real content.
- On the Quest only the bee was reported as unpleasant (now 7 to 12 m away and quieter). Nobody has listened to all sounds one by one. The list to do it with: `Docs/review/2026-12-23/sound_preview/SOUND_LIST.md`.
- The builder keeps the closed magnolia bud's boxes apart from its neighbours; for the open flower only a test checks it.
- Not referenced by any scene, left in place: `Assets/Perfume/Models/World/*.fbx` with their material slots in
  `PerfumeSetup.Bottle.cs`, and the shaders
  `PerfumeMote` and `PerfumeVegetationStatic`.

**Only a headset can tell** (values are first guesses; tune after the test)
- 72 fps per tone, stutter, comfort of the white fade, wind sway, how it all looks. Likely costs: plants (alpha to coverage), the
  `_WORLDTILE` stone shader, the ground's texture reads.
- Fist detection (curl: close 0.6, index 0.5; `HandGripInput` on each hand's Near-Far Interactor): a loose wrap may not count.
- Spray: reaching within 20 cm of the strip, comfort of the index press, whether hit range and angle must grow.
- Whether hints, halo, cards, sounds and responses are noticed, readable and pleasant; whether the bloom reads as petals opening;
  whether the reset on return is complete. Items 3b to 3s below.
- What is recorded from Ughurlu's Quest tests on 21 Dec: the cedar's glow, sound and grab worked; its colour change was too weak
  (since made stronger); the thumb press never sprayed (since switched off). No results of the dry run itself are written down here.

## What a visit looks like

0. The app starts on the start panel in a plain, warm room. The participant (or the experimenter) types the ID from the
   pre-survey, presses OK, checks it and presses **YES, START**. The visit leads to the one world that is in the build, Mojave
   Ghost (code 2).
1. The boutique fades in: warm off-white walls and a long white table 0.85 m ahead. Mojave Ghost stands on a clear riser with four
   ingredients on stone coasters and a spec card. Empty slots of worlds that are not in the build are hidden.
2. Meanwhile the desert loads in the background and waits.
3. Picking the bottle up shows a card with the name and an **ENTER** button. Pressing it fades the room through a warm white glow
   into the Mojave at dawn (T1): a flat ledge at the edge of a dry wash, a granite rock pile behind, dark mountains ahead. You stay
   where you are, the bottle stays in your hand, and the boutique is unloaded.
4. A panel low on your left picks the tone:
   - Top, dawn (ambrette, naseberry): cold light; on the slab ambrette pods and one naseberry cut in two.
   - Heart, midday (magnolia, sandalwood, violet): high sun; the magnolia bud, sandalwood and violets.
   - Base, sunset (cedarwood, musk, vetiver): gold light, long shadows; cedar, vetiver roots, a dish with a warm glow for musk.
5. To spray, take the cap off (in the last tone a card says so), lay the index finger of the hand that **holds** the bottle on the nozzle and press; a
   fingertip of the other hand works too. Hold the nozzle 10 to 20 cm from the white test paper on its stone, between bottle and tray. The paper turns damp. Pick it up with a pinch and bring it to your
   nose: that is the smell moment (`key_moment`); the tone swells warmer for about 4 s and the strip glows. Let go, and it floats
   back to its stone.
6. Putting the bottle on the rock, or letting go (it floats there after 1 s), only rests it: the world stays.
7. **Back to the boutique** ends the time in the desert; after 4 minutes the app goes back by itself (up to 5 s later if a smell or an opening flower is running). The desert is unloaded and the
   post-survey opens in the boutique: no answer chosen beforehand, NEXT locked until a table is complete, BACK to correct. There is
   no way back into the desert. On the thank-you screen **FINISH (RESEARCHER)** closes the data file and opens the start panel for
   the next participant.

Everything in a visit is the same code for all four worlds. What goes into the data file: `Docs/DataDictionary.md`.

## Headset checklist for the friend with the Quest

Install the newest `Builds/PerfumeTryout.apk` (the one built on 22 Dec or later;
`PerfumeTryout_2026-12-20.apk` is the old one) and use your bare hands, no controllers. Use the ID `T01`, so the files are recognisable as tests. Turn on the
OVR Metrics Tool overlay (frame rate) before starting. The codes stay the same when items are dropped, because other files name
them; 3a, 3g, 3i, 3j, 3k and 3m are gone (replaced by later versions).

0. **Boundary.** Before every test: a room-scale boundary of at least 2.5 × 2.5 m, start spot in the middle. With a stationary
   or small boundary, walking to the rock (about 1.7 m) shows the real room.
1. **Start panel.** Type `T01` with your finger, press OK, then **YES, START**.
2. **Grip, each hand.** First try to pick up Mojave Ghost with a pinch: it should **not** come up. Then close your hand around it
   like a fist: it should come up; open the hand and it should drop. Try a loose, natural wrap around the glass too and note whether
   it picks up. Do your fingers stay on the glass (not sunk into it)? Does the bottle follow without lagging? Does your hand fade
   while holding and come back when you let go? Press ENTER.
3. **Press to spray with one hand: 3 people, each hand, 10 presses** (needs an APK with step 6.1 and the readout on). Take the cap off, hold the
   bottle, lay the index finger of the **same** hand on the nozzle, wait a moment and press. Does the bottle stay in the hand when the index
   straightens? At least 9 of 10 must spray, and none during 10 pick-ups and put-downs. Below 8 of 10 after one round of tuning, the other
   hand becomes the main instruction again. Send the file `press_test_<date>.csv`. Then 3 presses with the other hand's index:
   it must never take the bottle over. Write down: how many presses sprayed, how many did nothing, and any puff
   you did **not** mean (while picking up, letting go or passing the bottle between hands). Put the bottle on the rock and press its top 3 times. First of all, with the cap on, press the cap 3 times: nothing
   should happen (needs an APK newer than 23 Dec).
   - **3b. Cap.** Hold the bottle, pinch the cap off, let go above the table: does it fall and stay (not jump back, not sink in)?
     Pinch it from the table without holding the bottle and let go again. Tipped at the nozzle: it should **not** go on, but slide off and fall beside the bottle. Upright on
     the nozzle: it should click on (audible?) and move with the bottle. Drop it off the table edge: back at the bottle after 2 s?
     Put the cap on the table and carry the bottle 2 m away: does the cap stay there?
   - **3c. Air.** In each tone look around: is the air clear, with no floating dots? Spray once: does a small cloud of dots appear
     and drift away? At sunset too.
   - **3d. Cedar.** At sunset close your hand around the cedar branch on the tray right of the bottle: does it come up? A pinch
     should **not** take it. Open the hand: does it wait a moment and float back? Is it easy to reach and hold (it is flat)? At dawn
     and midday reaching there should take nothing.
   - **3e. Cedar response.** Before touching it: a soft, slow amber pulse at sunset, none at dawn? Noticed, too strong, too weak? On
     the first pick-up: one soft wooden note (pleasant? too loud?), the whole view with the sky turning warmer and drier over 2 s,
     a few amber dots? Does it feel "dry, warm, woody"? Second pick-up: no sound, nothing more. Change tones: the warmth stays, the
     glow does not come back. Do the smell moment after it.
   - **3f. Cedar card.** Does the card appear beside the held branch, readable without leaning in, not covering too much? Does it
     stay upright and follow without shaking, and fade when you let go?
   - **3h. Bottle still under the thumb.** Turn and move the hand, bend the thumb over the top: does the bottle stay still in the
     hand? Pick up the strip and the cap with a pinch: as before?
   - **3l. Spray flow.** Lift the bottle and pinch the cap off: the aim card appears while you hold the bottle. Bring the nozzle to 10 to 20 cm in
     front of the strip, label towards you, and press. Does the strip turn damp? How many tries? Does the next card ("Want to
     smell it? Pick it up.") appear above the strip and go when you pick it up? Cap back on:
     no card "Remove the cap." any more. Could you get close without stretching, did the mist seem to reach the strip, could you read both cards, did the
     first hide the strip? Wait 10 s without spraying: does the card add the line about the other hand?
   - **3n. Naseberry, two halves.** At dawn, right of the bottle: do both halves glow warm gold? A pinch should not take one, a
     closed hand should: card, its glow stops, nothing else. Let it go: do you find the other, still glowing half? Take it: a rising
     chime; over 2 s the nearest bushes, grass and yucca on the left and behind-left turn green, plants farther away stay; warmer
     light, gold motes. Midday: normal within 1 s. Back to dawn: green and light return, no chime, no glow. Noticed at once? Too
     strong or unnatural? Chime loud enough over the wind?
   - **3o. Look-around card** (same visit as 3n). Let the second half go: after about 2.5 s, does "Look around. The whole desert ..."
     appear above the bottle, readable, not covering bottle or tray, and hide after about 7 s? Midday and back: no card again.
     Another visit: keep holding the half: does the card come after about 10 s anyway?
   - **3p. Magnolia.** At midday: a closed white bud on the tray, noticed from the standing spot? A pinch should not take it, a closed
     hand should: a breath and a rising tone, card once it is open. Let it go: slightly clearer light, a faint white mist, a soft
     pad. Another visit: let go while it opens: it finishes on the tray. Dusk and back: flower still open, no mist, pad or light.
     Pick up again: card, no bloom, no sound. Sounds pleasant and loud enough, mist visible?
   - **3q. Petals.** During the opening: does the bud's glow fade within two seconds while three outer petals fold out, then the middle
     three, then the inner three with stamens and gold centre, done after 4 s? Does it look like petals opening? Petals passing
     through each other, a flicker at the start, a jump at the end? Then a second APK with Mode = Crossfade on the magnolia's
     `IngredientBloom`: which reads better?
   - **3r. Return, cues, cap card.** Do the naseberry halves, the cedar and the bud (milky halo) glow clearly, never fully dark? Leave
     the cap on in TOP and HEART: no card about the cap? In BASE: "Remove the cap." above the bottle, in your hand and on the rock, readable?
     Pick up an ingredient: its card instead? Hold the bottle, cap off: the aim card instead? Cap on again before you have sprayed the strip: the cap card again? Then hold
     the bottle (cap off) and the strip and press "Back to the boutique": both hands empty at once? After the survey (or ask the
     researcher to look): bottle on its spot, cap on? Note anything left behind.
   - **3s. Every ingredient** (needs an APK with step 6.2). On the boutique table, before ENTER: take each of the four things with a closed
     hand, each hand once. Do they come up easily (they are small and flat) and float back? Hold one and press ENTER with the other
     hand: is it gone from your hand before the room fades? In the world, in each tone: take all three things on the tray. Does the
     hand take the one you mean, above all at sunset, where cedar, vetiver and musk lie close together? Card readable? Do the soft
     glows show that they can be taken, without hiding their colours? Does the
     item's shadow leave the tray with it?
   - **3t. Boutique** (needs an APK with step 6.6). Are the table's edge, the coasters and the labels clear, and nothing too bright? Rings of
     colour or fine grain on the wall around the light? With the bottle in the hand: can you read both ENTER and the card, and is ENTER easy to
     reach? During the survey: is the table behind the panel free of the card's stand, the plates and the riser?
4. **Test paper.** Pick up the damp strip with a pinch and bring it to your nose. Does the world turn a little warmer and the strip
   glow? Let go: does it float back to its stone? Once more after holding it away from your face for a few seconds.
5. **Lost hand.** While holding the strip or the bottle, hide that hand behind your back for a moment. The object should
   hang still for about 2 s and then float home, not fly off. The same with the cap: it should hang still for about 2 s and then fall.
6. **Tones.** Press TOP, HEART, BASE on the left panel. In each tone, turn slowly all the way round and note the frame rate
   from the overlay (it should stay at 72) and any stutter. Do the plants or the ground shimmer? Is the panel readable without
   bending down? Are dawn and sunset clearly different? **Perfume:** tilt the bottle: does the liquid swing and settle naturally? Is
   the glass clear? **Transition:** is the warm white fade comfortable?
7. **Back to the boutique.** The survey should open there by itself. In a second visit, don't press Back: after 4 minutes the app
   should go back on its own. Answer the survey by touching the buttons with your index finger. Then point at a button from afar and pinch: nothing should happen. Can you read
   everything? Do you hit the answer you mean? Correct one answer with BACK. Then press FINISH.
8. **Take the headset off** for 20 seconds during a visit and put it on again. Does it go on?
9. **Copy the files** off the headset: `/sdcard/Android/data/com.tum.mgthn0183.perfumetryout/files/`. `T01_W2.csv` should
   contain `spray` lines, 20 `answer` lines (plus corrections) and at least one `key_moment,test_paper` line. Send the files with
   your counts from step 3 and anything that looked or felt odd.

## Adjustable settings (codes for your updates)

| Code | What | Now |
|---|---|---|
| R1 | Room | Round; walls `#E9E4DC`, floor `#CFC8BD`, no dust motes |
| R2 | Table | 1.2 × 0.55 m, top at 0.92 m, 0.85 m ahead; grows by 0.9 m per perfume beyond one |
| R3 | Bottle place | Real-size bottle on a 4 cm clear riser; the socket sits on the riser top |
| R4 | Ingredients | Four 9 cm stone coasters in an arc (top → base, left → right), the same models as in the desert (24 Dec), fitted to 11.5 cm |
| R4b | Coaster labels | Angled plate per coaster on the table's front edge: name 9–17 mm, layer, 3–4 words |
| R5 | Lights | Mood light plus a soft table light; no shadows |
| R6 | Neutral state | As R1, light 0.7, exponential fog 0.004, room tone at 0.18 |
| R7 | Start point | Centre of the room facing the table; walk or teleport |
| I1 | Pick up the bottle (Enter card appears) | Fist. Controller (development only, all rows): grip |
| I2 | Spray | Cap off, then press the top with the index finger of the holding hand, or of the other hand (held or on the rock). Controller: trigger |
| I3 | Cap off, down, up, on | Pinch with the other hand while the bottle is held; see the cap rules above |
| I4 | Move, turn | Point and pinch. Controller: thumbstick teleport, 45° snap turn |
| I5 | Put the bottle down | On the rock, or let go (floats there after 1 s) |
| I6 | Enter, tone, back, survey | Touch with the tip of the index finger. Controller: point, trigger |
| I7 | Test paper | Pinch the strip, bring it within 15 cm of the face |
| I8 | Hand while holding | Fades to 35 %; back to 85 % after letting go |
| M1 | Blend between tones | 2.5 s |
| M3 | Heart / base | Chosen on the tone panel (no timer) |
| M5 | Mist burst | 110 particles, about 1.2 s |
| M8 | Foveation | Fixed, high |
| T1 | Entrance → world | 1.6 s, starts on ENTER; the world is preloaded during the showroom |
| T2 | World → entrance | 1.6 s, starts on Back, once the boutique has loaded again |
| T3 | White glow in between | Peak 0.55 (limit 0.8) at the middle; `Haze Peak` on the world manager |
| T4 | Spawn group fade-in | 1.5 s per group; groups stay once shown |
| T7 | Time in the world | 240 s, up to 5 s more for a running smell or an opening flower (`World Seconds` on `SessionManager` in `Core.unity`) |
| W1 | Land, plants, stones | `PerfumeSetup.MojaveLand.cs`; plant and stone rules in `Models/MojaveFlora/scatter_rules.json`; flat within 6.15 m |
| W3 | Rock face behind | Eight Poly Haven cliff pieces 7–10 m away, `MojaveLayout()` in `PerfumeSetup.Mojave.cs` |
| W7 | Return rock | Flat top at 0.96 m exactly under the table socket, glowing ring, in a stone slab 1.7 × 0.75 m (top 0.935 m) |
| W8 | Top / dawn | Photo sky Klippad Sunrise 2; sun 10° high, yaw 122°; fog 60–2,400 m |
| W9 | Heart / midday | Photo sky Kloofendal 43d Clear with thin clouds from Rustig Koppie; sun 42.9°, yaw 242°; fog 400–5,000 m |
| W10 | Base / sunset | Photo sky Kloppenheim 06, graded to amber; sun 8.5°, yaw −70°; fog 200–2,800 m |
| W12 | Shadows | None in real time: the sun of all three tones is baked into vertices and one ground texture (menu 5a) |
| B4 | Cap | Snap 2 cm and 25°; slides off within 5 cm of the nozzle or 15 cm above it, or when it falls onto the bottle from higher up; hangs 2 s when its hand is lost; floats back only from 0.4 m below its surface, after 1.5 s |
| B5 | `sprayRequiresCapOff` | true for every bottle (menu 4c): a press on the cap does nothing |
| B6 | Label | Jost Regular on a 2048 × 1225 texture, `#F2F1EE` paper, `#1A1A1A` ink |
| B7 | `showBox` | false (the white box is optional) |
| C1 | Spec card | 40 × 30 cm on an oak stand, 70° to the table, right of the bottle; all text in the profile's `specCard` |

The bottle's measurements, estimates and differences from the brief: `Docs/validation/BottleTrace.md`. Editor stills:
`Docs/stills/` (7 Dec; only the `CaptureStills` test rewrites them, by name) and `Docs/review/<date>/`.

## Checks

| Check | Result |
|---|---|
| Automated tests and scan | See the top of this file; history in `Docs/TestingChecklist.md` |
| Project Validation (Android, OpenXR) | 0 errors, 2 warnings (7 Dec): an SSAO notice for a renderer the tryout does not use |
| Draw calls (Editor, standing spot) | Phase 4: 19–27 draw calls, 86k–124k triangles per view (`Docs/perf/phase4.md`). With the ingredients (21 Dec, other counting): dawn 63, midday 55, up to 64 with a card; 138k–141k triangles at midday, close to the 150k limit |
| Particles | At most 680 in the world (limit 800), each system ≤ 300 |

Covered by PlayMode tests with stand-in hands (never real ones): the full visit for all four codes, one world at a time, boutique
unloaded, rest on the rock, tones, return, cap, press to spray, test paper, lost tracking, grip. The same shared parts in all four
worlds: EditMode test `WorldTemplateTests`.

## Adding another perfume

**Tools > Perfume Tryout > New Perfume…** asks for a name, a brand and an optional bottle prefab. It copies the world template into
`Assets/Scenes/Worlds/<Name>_World.unity`, writes a profile with a neutral starter world, adds the perfume to the shelf and the
world registry (next free code), and rebuilds the table. Fill the new world's Top, Heart and Base groups in its scene.

## History

| Date | Step |
|---|---|
| 17 Dec | Phases 0 and 1: baseline, Core scene, one world at a time, start panel, session file |
| 18 Dec | Phase 2: first rocky Mojave with baked light and photo skies (replaced in Phase 4). `Docs/perf/phase2.md` |
| 18 Dec | Phase 3: grip at the glass, press to spray, test paper, same shared parts everywhere (menu 5d). `Docs/perf/phase3.md` |
| 19 Dec | Phase 4, waves 1 and 2: new land, plants, stones, bottle, still life, transition. `Docs/WhatWeChanged.md`, `Docs/perf/phase4.md` |
| 20 Dec | Kripa's panels merged; closed-hand grab; cap as a physical object; no floating motes; cedar can be picked up and answers |
| 21 Dec | Cedar warm instead of cool, with a card; three thumb-press versions, then off; spray flow with the strip on its stone; naseberry; magnolia; return reset, brighter cues, cap card; dry run |
| 22 Dec | Dry-run version pulled; Phase 2 desert code and files removed; this file shortened |
| 22 Dec | Phase 5.0: baseline stills, colours and cost of the world, asset kit checked |
| 22 Dec | Phase 5.1 (skies and light) and 5.2 (ground and slab) |
| 23 Dec | Part of 5.4 brought forward: low shrubs, tall trees, grass tufts, branches, stonier ground |
| 23 Dec | Phase 6.0: the five bugs found in the code before 6.1 |
| 23 Dec | Phase 6.1: spraying with one hand, new mist, boxes as big as the items |
| 23 Dec | Phase 6.2: every ingredient can be picked up |
| 23 Dec | Phase 6.3: one readable card at a time, cap card after 30 s, fingertip buttons, wider survey gaps, cap and tray shadow fixes |
| 24 Dec | Items as in real life: the table shows the desert's models, one naseberry cut in two, violets with petals; cap card only in BASE |
