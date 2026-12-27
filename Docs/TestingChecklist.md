# Testing checklist

This file covers all three tracks. The ESSENCE and showroom results below are from 2026-11-23; the latest whole-project
run is from 2026-12-18 (Unity 6000.3.26f1, macOS, batch mode). Everything a person still has to approve
or check on a Quest 3 is collected in the **Human sign-off and headset checklist** at the end.

Legend: **PASS (auto)** = automated test or check passed in the Editor. **PASS (build)** = verified by a headless build.
**DEVICE** = Requires Real Quest 3 Verification; not tested.

"Grab" in the PlayMode tests means a select through the scene's `XR Interaction Manager` with an XRI interactor,
which raises the same events as a controller grab. It does not exercise controller input, ray aiming or physics feel.

## After the Quest test, 2026-12-27 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 307 of 307; PlayMode 344 passed, 0 failed, 22 skipped on purpose; scan: all checks passed. `Measure_World`: at most 37 draw calls and
390,255 triangles per eye. Film and pictures: `Docs/review/2026-12-27/after_the_quest_test/`. Results of the Quest test itself: `Docs/review/2026-12-26/quest_test/RESULTS.md`.

| Found on the Quest | What was wrong | Checked by (each seen failing first, unless noted) |
|---|---|---|
| Spray failed in the first posture | The finger had to lie 70 mm up; many lay a little lower over the nozzle. Now 60 mm is enough within 25 mm of the nozzle's axis | `LowFinger_CloseToTheNozzle_Sprays`; squeezing and 10 pick-ups still never spray |
| The second quick tap was lost | A tap that comes back less than 12 mm was still the same touch: 0 of 6 later taps counted at 8 mm | `QuickTaps_ThatComeBackOnlyALittle_AllCount` |
| Things flew to the hand | Far ray on | `Core_HandsSelectThroughHandGripInput_…`, `Everything_IsWithinAnArmsReach` |
| An item dropped when pointing | It needed a bent index | `PointingWithTheIndex_KeepsTheCedar_…` |
| The cap hardly came with a pinch | The glass was as near and wants a closed hand, so the pinch did nothing | `CapTakenByAPinch_…`, `Fist_TakesTheCap_…`, `CapInAClosedHand_…` |
| Cap and items went into the stone | Outside the bottle's rock the desert's stone had no collider at all; a held thing went through the table too | `Cap_LandsOnTheStone_…`, `HeldCap_StaysOnTopOfTheTable_…`, `HeldIngredient_StaysOnTop…` |
| The insect too close | The bee flew 2 to 3.5 m away | `SingleCalls_ComeFromAFewMetresAway` |
| ENTER did not react to the holding hand | On purpose; the panel now says so | `EnterPrompt_SaysWhichHand` |
| Frames lost, headset at a low speed | It was never asked for more | `Core_AsksForTheHeadsetsHigherSpeed` (whether the headset agrees: only on a Quest) |

**DEVICE:** `Docs/QuestChecklist.md`, second round.

## Items as in real life, 2026-12-24 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 304 of 304; PlayMode 323 passed, 0 failed, 22 skipped on purpose; scan: all checks passed. `Measure_World`: at most 37 draw calls and
390,255 triangles per eye. Pictures: `Docs/review/2026-12-24/real_items/`.

| Part | What was checked |
|---|---|
| Right note in the right tone | Every note of the perfume lies in its own tone on the tray, none missing, none in two tones; the table's labels name the right tone (`RealItemsTests`) |
| Table | The same models as in the desert (`RealItemsTests`); each can be picked up with either hand and goes back (`BoutiqueIngredientsTests`) |
| Naseberry | The halves lie less than 6 mm apart (`RealItemsTests`); same light on both and colours: by eye, in pictures |
| Cap card | Only in the last tone (`SprayCardTests`, `SprayFixTests`, seen failing first) |

**DEVICE:** does the cut naseberry read as one fruit, are the violets clear, does "Remove the cap." come in BASE only?

## Before the Quest test, 2026-12-24 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 301 of 301; PlayMode 323 passed, 0 failed, 22 skipped on purpose; scan: all checks passed.
`Measure_World`: at most 37 draw calls and 388,575 triangles per eye. Pictures and film: `Docs/review/2026-12-24/before_the_quest_test/`.

| Part | What was checked |
|---|---|
| Start panel | Every key, OK and YES touched with a fingertip, both hands, 72 and 30 frames a second, IDs T10, T11, T12 (`StartPanelTouchTests`). Before the fix OK failed every time: a toolkit fault, there since before this phase; tests had only called the button |
| Missed press | Touches right after the hand jumped and exactly in the button's plane count (`FingerTouchTests`, now all at 72 frames a second; up to 15 of 20 failed before) |
| Hand that holds something | Presses nothing, also not when it lets go (`AHandThatHoldsSomething_…`; it did before); something near an empty hand does not stop the finger |
| Leaving the world | The naseberry's dawn effect does not come back (`LeavingTheWorld_…`), the magnolia's pad fades out |
| Spray | One long frame is no resting finger (`AStall_IsNoRest`) |
| ENTER | Copy of the perfume card beside it, on the side of the free hand (`PromptCardTests`) |
| Start room | There at the start panel, gone before the boutique shows (`StartRoomTests`) |
| Magnolia, strip, cards | By eye and by `cards.csv`; the strip's light in the shade: `TheStrip_StaysLightInTheShade` |

**DEVICE:** `Docs/QuestChecklist.md`.

## Boutique (6.6), and the magnolia bud and slab end, 2026-12-24 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 299 of 299; PlayMode 290 passed, 0 failed, 22 skipped on purpose; scan: all checks passed.
`Measure_World`: at most 37 draw calls and 388,575 triangles per eye (before: 387,523). Pictures: `Docs/review/2026-12-23/boutique/`
(`Capture_Boutique`), `bud_*.jpg` and `slab_end_*.jpg` in `Docs/review/2026-12-23/mojave_faults/` (`Capture_Faults`).

| Part | What was checked |
|---|---|
| Magnolia bud | Smooth normals and the old folded petals hidden inside (`MagnoliaBudTests`). Brightest 0.5 % of the picture's middle: 0.80 at its faintest, 0.84 at its brightest, open flower 0.86 to 0.88. Grab box and data rows: the existing tests |
| Slab, right end | Ledges step back by less than 4.5 cm between neighbouring points (`TheSlab_StepsBackGently_SoNoLedgeTears`, 16.5 cm before) and are still at least 5 cm deep on average; top unchanged; light baked again |
| Table, coasters, labels | Below white, no yellow cast, coasters and plates differ in brightness from the table (`BoutiqueLightTests`, calculated from light and colour); how clear it looks was judged by eye in the pictures |
| Wall | Dither of less than one screen step in the room's shader; the `_steps` pictures show the colour steps much stronger than they are |
| Survey | No stand, plates or riser behind it (`TheSurvey_HasNoEmptyStandRiserOrLabelPlateBehindIt`) |
| ENTER | Above the card for eyes at 1.45, 1.60 and 1.80 m (`Prompt_LeavesThePerfumeCardFree`). The bottle in the hand can still cover part of the card |

**DEVICE (needs a new APK):** table and labels clear, not too bright? Any bands or grain on the wall? ENTER and card both readable with the bottle in the
hand, ENTER easy to reach? Does the bud read as a magnolia, and does its opening look natural in the second when the petals inside are still folded?

## Other faults in the Mojave world (6.5), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 294 of 294; PlayMode 286 passed, 0 failed, 21 skipped on purpose; scan: all checks passed.
`Measure_World`: at most 37 draw calls and 387,523 triangles per eye (before: 380,932). Pictures: `Docs/review/2026-12-23/mojave_faults/`, made by `Capture_Faults`.

| Part | What was checked |
|---|---|
| Magnolia at midday | Brightest 0.5 % of the picture's middle, as a share of white: bud at its faintest 0.78 (before 0.97), at its brightest 0.83 (1.00), open flower 0.86 (1.00); in other runs up to 0.93, when a mote of mist drifts past. Nothing over 0.95 (before up to 16 % of the picture's middle). The halo lies behind the bud |
| Naseberry | Tint and saturation within limits (`Mojave_NaseberryGreen_…`); full up to 8 m, fading to 20 m, each plant its own strength and hue; the gold motes stay among the nearest plants |
| Slab | Ledges at least 5 cm deep on average behind and at both ends, up to the edge (`TheSlab_IsBrokenIntoLedges_…`); the top keeps its height, 1.60 m width and 0.70 m depth; still no collider |
| Middle distance | Plants thin out from 102 to 134 m (`ThePlants_ThinOut_…`), take on the colour of the scrub in the distance picture and, where they are only a card or two, stand 6 % deeper in the ground |
| Joshua trees | New bark on the trunks, same models. By eye only |
| Sounds | None changed. List with seconds: `Docs/review/2026-12-23/sound_preview/SOUND_LIST.md` |

**DEVICE (needs a new APK):** does the bud's breathing catch the eye from the standing spot? Is the green noticed at once and does it look natural? Does the slab look like rock from
behind? Do the bark or the far plants shimmer?

## Mountains and the strip's place (6.4), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only. **PASS (auto):** EditMode 290 of 290; PlayMode 285 passed, 1 failed, 20 skipped on purpose; scan: all checks passed.
`Measure_World`: at most 37 draw calls and 380,932 triangles per eye, as before.
The failed one, `ASecondTouch_WithinAQuarterSecond` (left hand), missed its very first press once in the long run; it passed in three repeats. Cause not found; this step did not touch the buttons. Pictures: `Docs/review/2026-12-23/mountains_and_strip/`.

| Part | What was checked |
|---|---|
| Slopes and ground | Brightness of the brightest slopes / of the sunlit sand in the review pictures (linear light, sky left out). Dawn: ahead 0.24 / 0.24, left 0.25 / 0.25, behind 0.12 / 0.21. Midday: ahead 0.38 / 0.45, left 0.37 / 0.42, behind 0.24 / 0.37. Sunset: ahead 0.16 / 0.22, left 0.17 / 0.20, behind 0.18 / 0.19. To the right no slope could be measured without sky or trees; judged by eye |
| Sunny and shaded slopes ahead | 2.2 times as bright at dawn, 1.9 at midday, 3.0 at sunset (the brief's start value: 1.5 to 2) |
| Cost | Draw calls and triangles of all 27 review views are the same as before (`Capture_Distance`) |
| Ingredients | Naseberry, magnolia and cedar still tint the mountains (`Capture_RingResponses`, `ring_tint.csv`) |
| Strip's place | The strip, its stone and its rest stand between bottle and tray and face the visitor, in the template and all four worlds (`WorldTemplateTests`, `TestPaperTests`). Free of the tray by 1.0 to 4.6 degrees at eye heights 1.45 to 1.8 m (before: up to 2.2 degrees in front of it), and of the vetiver |
| Baked light | The strip's old shadow on the slab is gone |
| Spray and grab | Hit range, aim, grab zone beside bottle and tray (`SprayCardTests`, `SprayFixTests`, `TestPaperTests`). Two tests changed: `BesideTheStrip` holds the bottle 3 cm higher, because the return rock is now near enough to push it; the aim card's limit from the middle of the view is 35 degrees instead of 30 |
| Cards | `Capture_Cards`: strip, bottle and tone panel never covered; the tray in 4 cases (before 16), by 4.4 degrees at most; the held cedar in 2 cases, by 0.2 degrees |

**DEVICE (needs a new APK):** do the mountains look lit by the sun you see, in all three tones? Any shimmer on their slopes? Is the strip easy to
reach and to hit without knocking the bottle against the rock?

## Cards, panels and survey (6.3), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only, with stand-in hands, left and right. **PASS (auto):** EditMode 290 of 290; PlayMode 286 passed, 0 failed, 18 skipped on purpose; scan: all checks passed.
`Measure_World`: at most 37 draw calls and 380,932 triangles per eye.

| Part | What the tests check |
|---|---|
| One card | Never two at once: the item picked up last goes first, an ingredient goes before a spray hint, the other card comes back when that item is let go (`OneCardTests`, `CardClearanceTests`) |
| Card place | Finds a place free of the strip and other things, does not jump when the hand trembles, also with the strip at the face (`CardClearanceTests`, `SprayCardTests`). `Capture_Cards`, 139 cases (three tones, eye heights 1.45, 1.6 and 1.8 m, each hand): strip, bottle and tone panel never covered; the tray in 16 cases, by 4.5 degrees at most; the held cedar in 2 cases, by 0.2 degrees. Before: two cards in 24 cases. Tables: `Docs/review/2026-12-23/cards_and_survey/` |
| Readable | Hints at least 10 mm, ingredient cards at least 9 mm, board 88 % opaque, all words fit (`IngredientCardTests`, `SprayFixTests`) |
| Words | "Want to smell it? Pick it up." above the damp strip, until it is picked up (`SprayCardTests`, `SprayFixTests`) |
| Cap card | "Remove the cap." only in the last tone and not before 30 s in the world, while the cap is on, bottle held or on the rock; never again once the strip was sprayed; an ingredient's card goes before it; cap and spray work before that too (`SprayCardTests`; changed 24 Dec, before: in every tone) |
| Buttons | Only the index fingertip, once per touch; a second touch within 0.25 s does not count; a near finger and the press can be seen; a click plays; no far ray or pinch (`FingerTouchTests`) |
| Survey | On all 6 tables: buttons at least 22 x 22 mm, 14 mm between columns, 12 mm between rows, no heading breaks inside a word (`FingerTouchTests`) |
| Cap | Hangs still for 2 s when its hand is lost, then falls; can be taken again while it hangs; does not go through the glass when it falls from 25 or 60 cm, or when the bottle moves or turns (`CapPhysicsTests`) |
| Strip | A grab zone of 5 x 5 x 16 cm round it: the hand takes the strip even when the bottle is a little nearer; a hand that touches the bottle takes the bottle; the tray's items keep their grabs; the zone pushes nothing (`TestPaperTests`) |
| Tray shadow | Each ingredient of the Mojave's trays takes its shadow with it, and the tray looks as before when it is back (`TrayShadeTests`, `TrayShadeRuleTests`) |

The strip has moved since (6.4, above); the numbers here are for its old place.

**DEVICE (needs a new APK):** `Docs/QuestChecklist.md`, and 3b, 3l, 3r, 3s, 5 and 7 in `Docs/STATUS_MojaveGhost.md`. Above all: is the point that presses the buttons
really at the fingertip (menu 6i shows both points)? Can the cards be read? Do people hit the answer they mean? Does the click sound right?

## Every ingredient can be picked up (6.2), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only, with stand-in hands, left and right. **PASS (auto):** EditMode 294 of 294; PlayMode 219 passed, 0 failed, 15 skipped on purpose; scan: all checks passed. One practice visit wrote a correct session file.
`Measure_World`: at most 39 draw calls (34 before; limit for this step: 10 more) and 380,962 triangles per eye.

| Part | What the tests check |
|---|---|
| World | All nine with each hand: come up, card, `world` row, back home; hidden tones give nothing; tone change and lost tracking while held; musk glow; nothing pushes the bottle or the cap (`WorldIngredientsTests`) |
| Boutique | All four with each hand: come up, `boutique` row, no card, back on the coaster; still glow and respond in the world; ENTER while holding; second visit (`BoutiqueIngredientsTests`) |
| Choosing | The rig's own hand at every one of the 63 boxes takes that item; nearest surface, not nearest middle (fails with the rule switched off) |
| Boxes | Follow the shape, never reach into a neighbour, the bottle or the strip (`ItemBoxTests`, both test files above). List: `Docs/review/2026-12-23/every_ingredient/boxes.md` |
| Teammates' step | By name, once, brought up to date on a second run, stretched and mirrored models (`WorldIngredientStepTests`) |

**DEVICE (needs a new APK):** checklist 3s in `Docs/STATUS_MojaveGhost.md`.

## Spraying with one hand (6.1), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only, with stand-in hands, left and right. **PASS (auto):** EditMode 282 of 282; PlayMode 198 passed, 0 failed, 14 skipped on purpose; scan: all checks passed. One practice visit wrote a correct session file.

| Part | What the tests check |
|---|---|
| Hold | A straight index keeps the bottle; opening the other fingers drops it; picking up and the ingredients as before (`FistDetectorTests`, `OneHandPressTests`) |
| Settle | The nozzle comes under the index, 40 mm at most, the bottle does not turn (`GripAnchorTests`, `GripAnchorPlayTests`) |
| Press | Sprays once per press at any frame rate; moving, tilting or shaking the hand, squeezing the bottle, a finger in the air above it, a lost or jumping index and a cap do not; the other hand still sprays and never takes the bottle (`IndexPressDetectorTests`, `OneHandPressTests`, `PressToSprayTests`). 13 of 41 failed with code broken on purpose |
| Card | Words, the extra line after 10 s, never over the strip at eye heights 1.45, 1.6 and 1.8 m (`SprayFixTests`, `CardClearanceTests`, `SprayCardTests`) |
| Data | Every row has five columns; `one_hand` or `other_hand` only for a spray (`StudyLogicTests`, `SprayLogTests`, `SessionFlowTests`) |
| Mist | Parts, limits, fades to nothing (`SprayMistSetupTests`, `SprayMistTests`); pictures before and after in `Docs/review/2026-12-23/spray_*.jpg` |
| Boxes | As big as the item, open flower included; 5 of 7 failed before (`ItemBoxTests`) |

**DEVICE (needs a new APK):** checklist 3 and 3l in `Docs/STATUS_MojaveGhost.md`. Also: does the mist look right in both eyes, is it smooth while spraying,
and are the thin items (strip, violet) still easy to take?

## Bugs found in the code (6.0), 2026-12-23 (branch `ughurlu/dry-run-fixes`)

Editor only, with stand-in hands on the rig's left and right hand. **PASS (auto):** EditMode 209 of 209; PlayMode 159 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Every bug had a test that failed before its fix.

| Bug | What the tests check |
|---|---|
| Spray with the cap on | A press on the cap: no puff, the strip stays dry, the cap card stays. Cap off: the same press sprays. Every bottle prefab has the rule (`PressToSprayTests`, `SprayCardTests`, `SprayFixTests`) |
| Ingredient whose hand lost tracking | Cedar, naseberry and magnolia hang still for 2 s, then float home. Let go by an open hand: as before (`LostHandTests`) |
| Cap let go at the nozzle | Tipped, or upright but too high: it ends beside the bottle, never goes through the glass and does not push the bottle (`CapPhysicsTests`) |
| Cap flying to the hand | It stays on the table when the bottle is carried 2 m away; on the floor it still comes back (`CapPhysicsTests`, `CapRulesTests`) |
| Sudden end after 4 minutes | Ends at once when nothing runs; a smell or an opening flower may finish, 5 s at most; the file has the real time (`TimeLimitTests`) |

**DEVICE (needs a new APK):** press the cap 3 times: nothing should happen. Let the cap go tipped at the nozzle: does it fall beside the bottle? Put the cap
on the rock and walk away with the bottle: does it stay there? Hold an ingredient and hide that hand behind your back: does the ingredient wait where it was?

## Final check of Phase 5 (5.7), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 200 of 200; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit. At most 34 draw calls and 380,962 triangles per eye. Building the world twice: same scene (apart from random ids), same ground picture, same changed files; the contents of the mesh files were not compared.
**DEVICE, about 10 minutes, `Builds/PerfumeTryout.apk` of 23 Dec:**
1. Frame rate in each tone: `Docs/perf/phase5_quest_measuring.md`.
2. Do ground, grass or far trees shimmer or flicker when you move your head?
3. Can you see where the shrubs end and the picture of the distance begins? Do the mountains look flat, or slide when you walk to the edge of the floor?
4. Is any tone too bright or too dark? Can you read the label and the cards?
5. Are wind, steps and the ingredients' sounds balanced? Do the steps match your own?
6. Do the grass and pebbles on the floor bother you? Any dizziness?

## Sound (5.6), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 198 of 198; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. New tests: `StepRulesTests`, `WorldSoundsTests`. Same logged events in a filmed visit.
**NOT CHECKED:** nobody has listened to any of it. **DEVICE (needs a new APK):** does the wind sound like wind? Do the steps come with your own steps, from below, and
none when you only lean or turn? Is the raven far away? Is anything too loud next to the spray and the ingredients?

## The ghost flower (5.5), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 186 of 186; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. New test: the flowers stand in sight, clear of slab, panel and paper, without a collider.
Also run: `Capture_Distance` (with two flower views), `Record_MojaveInteractions` (same logged events), `Measure_World` (at most 34 draw calls, 382,608 triangles per eye).
**VISUAL:** `Docs/review/2026-12-23/phase5_5_ghost_flower/`. **DEVICE (needs a new APK):** do you notice the flowers within 10 seconds without being told? Do their edges
flicker? Do you want to pick one, and does it bother you that you can't?

## Rest of 5.4: plants, stones, density, 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Also run: `Capture_Distance`,
`Record_MojaveInteractions` (same logged events), `Measure_World` (at most 33 draw calls, 343,784 triangles per eye).
**VISUAL:** `Docs/review/2026-12-23/phase5_4_finish/`. **DEVICE (needs a new APK):** frame rate all round; does the grass on the floor bother you when you teleport?

## Four fixes after 5.3, 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Also run: `Capture_Bookmarks`, `Capture_Distance`,
`Record_MojaveInteractions` (same logged events), `Measure_World` (at most 33 draw calls, 348,149 triangles per eye).
**VISUAL:** `Docs/review/2026-12-23/four_fixes/`. **DEVICE (needs a new APK):** frame rate looking straight ahead (more triangles than before); do the
boulders look like stone up close?

## The picture ring and the low boulders, in the world (5.3), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 185 of 185 (new: `DistanceRingTests`, 3; pebbles in `GroundAndSlabTests`); PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed.
Also run: `Capture_Bookmarks`, `Capture_Distance` (replaces `Preview_Distance`), `Record_MojaveInteractions` (same logged events), `Measure_World` (at most
33 draw calls, 273k triangles per eye).
**VISUAL:** `Docs/review/2026-12-23/ring_and_boulders/`. **DEVICE (needs a new APK):** frame rate looking straight ahead; do the mountains look flat, or slide
when you walk to the edge of the floor? Is there a line where the real desert ends? Do far trees flicker? Do the pebbles on the floor bother you?

## Alternatives behind the visitor, second ring, sunset ground, 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Also run: `Capture_Bookmarks`, `Record_MojaveInteractions` (same logged events),
`Measure_World` (at most 33 draw calls, 228,530 triangles per eye). The three alternatives were only built and photographed.
**VISUAL:** `Docs/review/2026-12-23/behind_and_ring/`. **DEVICE (needs a new APK):** is the sunset ground warm but still clearly darker than midday?

## Four fixes and the distance prototypes (5.3), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose (one more: the new `Preview_Distance`); scan: all checks passed.
Also run: `Capture_Bookmarks`, `Preview_Distance`, `Record_MojaveInteractions` (same logged events) and `Measure_World` (at most 33 draw calls, 230k triangles per eye).
**VISUAL:** `Docs/review/2026-12-23/phase5_3_distance/`. The two distance prototypes are midday only and not in the world; `Preview_Distance` takes their pictures.
**DEVICE (needs a new APK):** frame rate looking straight ahead; can you read the "Look around" card? Is the naseberry's green natural? Do the
far trees flicker? Once a distance version is built in: does the ring look flat with two eyes, or slide when you walk to the edge?

## Low shrubs, tall trees, stonier ground (part of 5.4), 2026-12-23 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 182 of 182 (new in `GroundAndSlabTests`: plant cover, tufts on the floor); PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan: all
checks passed. Also run: `Capture_Bookmarks`, `Record_MojaveInteractions` (same logged events as before) and `Measure_World` (at most 33 draw calls, 230k
triangles per eye).
**VISUAL:** before and after in `Docs/review/2026-12-22/phase5_4_shrubs/`. **DEVICE (needs a new APK):** frame rate in each tone, above all
looking straight ahead; do plants shimmer or pop when you move your head? Does the grass on the floor bother you when you teleport or
walk? Are bottle and strip still the first thing you look at? Does the naseberry's green look right with so many plants?

## Phase 5.1 fixes and 5.2, ground and slab, 2026-12-22 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 180 of 180 (new: `GroundAndSlabTests`, 4); PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan: all checks passed. Also run: `Capture_Bookmarks`, `Record_MojaveInteractions` and
`Measure_World` (at most 33 draw calls, 149k triangles per eye).
**VISUAL:** before and after in `Docs/review/2026-12-22/phase5_2_ground/`. **DEVICE (needs a new APK):** does the floor feel like sand
when you look down? Do you see a pattern that repeats, or a line between two grounds? Does the ground shimmer when you move
your head? Does the slab stand firmly in the sand? (Hands and bottle pass through the slab, as before.)

## Phase 5.1, light, sky and colour, 2026-12-22 (branch `ughurlu/mojave-world-quality`)

**PASS (auto):** EditMode 176 of 176 (new: `SkySunTests`, 3); PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan: all checks passed; `Capture_Bookmarks`,
`Record_MojaveInteractions` (same logged events as before) and `Measure_World` (at most 33 draw calls, 124k triangles per eye).
**VISUAL:** before and after in `Docs/review/2026-12-22/phase5_1_after/`. **DEVICE (needs a new APK):** in each tone, name the time of day
without thinking; look for stripes or blocks in the sky; does the light come from the sun you see? Is the label readable at dawn?
Frame rate per tone with `Docs/perf/phase5_quest_measuring.md`.

## Phase 5.1, seven skies to choose from, 2026-12-22 (branch `ughurlu/mojave-world-quality`, app unchanged)

**PASS (auto):** EditMode 173 of 173; PlayMode 125 passed, 0 failed, 12 skipped on purpose (one more: `Preview_Skies`, run by name);
`Preview_Skies`; `Capture_Bookmarks` gives the same colours as the baseline. **VISUAL:** Ughurlu chooses one sky per tone from
`Docs/review/2026-12-22/phase5_1_skies/`. **DEVICE:** nothing new to test yet.

## Phase 5.0 baseline, 2026-12-22 (branch `ughurlu/mojave-world-quality`, app code `f34ce27`)

**PASS (auto):** `ClosedHandGripSetupTests` 8 of 8; `HandVisualTests` passes, and fails on the Core scene from before the hand fix
("MaterialPropertyBlock index 1 is out of range"); `Capture_Bookmarks`; `Measure_World`: Mojave at most 33 draw calls and 123,656
triangles per eye. The full suites were not run again: no app code changed. **DEVICE:** `Docs/perf/phase5_quest_measuring.md`.

## Hand errors gone, 2026-12-22 (branch `ughurlu/mojave-steps`, code `f34ce27`)

EditMode 173 of 173 passed; PlayMode 125 passed, 0 failed, 11 skipped on purpose; scan: all checks passed. New: `HandVisualTests` (both real hands
on, no error logged, they still fade while holding) and one case in `ClosedHandGripSetupTests`; both failed before the fix. New APK, 95.4 MB.
**DEVICE:** both hands and the small pinch pointer look as before and fade while holding; note the frame rate per tone.

## APK and a full visit, 2026-12-22 (branch `ughurlu/mojave-steps`, code `501e946`)

**PASS (build):** development APK, 95.4 MB, 0 errors, 2 warnings; app id, hand tracking, arm64, signature and the three scenes checked in the file.
**PASS (auto):** `WorldReview.Record_MojaveInteractions` (new, run by name) plays and films the whole visit in the Editor with a
stand-in hand: cap, aim, spray, strip, both naseberry halves, magnolia, cedar, return with the cap in hand, survey. No errors in the
log, all events in the session file. `Measure_World`: Mojave at most 33 draw calls and 123,656 triangles per eye, no view over a level.
**Found:** the hand objects throw 4 errors per frame each (the stand-in hand does not show this); the aim card hides the strip.
**DEVICE:** everything; this APK has not been started on a Quest.

## Motes end with their tone, 2026-12-22 (branch `ughurlu/mojave-steps`)

EditMode 172 of 172 passed; PlayMode 124 passed, 0 failed, 10 skipped on purpose; scan: all checks passed. **DEVICE:** pick up both naseberry halves at dawn, wait until gold motes rise among the plants, then press the next tone:
they are gone after about 1 s. The same for the magnolia's white mist when midday is left.

## Tests for the features of 21 Dec, 2026-12-22 (branch `ughurlu/mojave-steps`)

EditMode 170 of 170 passed; PlayMode 124 passed, 0 failed, 10 skipped on purpose; scan: all checks passed. New: `NaseberryTests`, `MagnoliaTests`, `SprayCardTests`, `ReturnResetTests`, one test in `PostSurveyTests` and EditMode
cases for the rules. No app code changed. **DEVICE:** nothing new to check; looks, sound and feel still need the headset.

## Outdated tests brought up to date, 2026-12-22 (branch `ughurlu/mojave-steps`)

EditMode 154 of 154 passed; PlayMode 109 passed, 0 failed, 10 skipped on purpose; scan: all checks passed. The 19 failures from the dry-run commits were outdated tests, not app faults: cards, cedar glow, which ingredient
the cedar tests pick up, and the return that now empties the hands. No app code changed. **DEVICE:** nothing new to check.

## Clean-up of the Phase 2 desert, 2026-12-22 (branch `ughurlu/mojave-steps`)

EditMode 147 of 154 passed (7 failed); PlayMode 97 passed, 12 failed, 10 skipped on purpose; scan passed. The failures are the same number as before the clean-up; they came with the dry-run commits. Menu 5a rebuilt the
Mojave world with identical meshes, materials, light and scene objects. **DEVICE:** nothing new to check.

## Return reset, brighter cues, cap card, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the bottle,
cap, strip and ingredients depend on real hand input, so Ughurlu tests on the Quest with real hands (an exception to the "tests
after every sub-step" rule). No test was added or changed (`IngredientResponses.Pulse` is unchanged; the hint uses the new
`HintPulse`). Checked: compile 0 errors; menu 3e twice, 5a twice and 5 (template, Mojave Ghost, Perfume2-4) twice: second runs
unchanged; "7 Scan for Silent Bugs" all checks passed. In Play mode (from Core, scripted stand-in hands, not a test): return
pressed with the bottle (cap off), the cap and the strip held: at once no hand holds anything, cap on, strip at rest, bottle
still; after the showroom came in: bottle home at (-0.14, 0.96, 0.85), cap on, scenes Core + PerfumeRoom, ended. Cap card:
held with cap on [RemoveCap], cap off [Aim], let go none. Glow: naseberry emission 0.35 at peak; bud 0.34 with halo on. Stills
in `Docs/review/2026-12-21/`: `cues_1_showroom_before_visit.png`, `cues_2_world_dawn_hint_glow.png`,
`cues_3_magnolia_bud_glowing.png`, `cues_4_cap_card_bottle_held.png`, `cues_5a_showroom_after_return_as_seen.png` (survey
open, bottle hidden by the survey as before), `cues_5b_showroom_after_return_bottle_shown_for_still.png` (the bottle shown
only for this still, to see it on its spot with the cap on). **DEVICE:** STATUS check 3r.

## Magnolia petal split, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the magnolia's
pick-up depends on real hand input, so Ughurlu tests on the Quest with real hands (an exception to the "tests after every
sub-step" rule). No test was added or changed. Checked: compile 0 errors; `build_magnolia_petals.py` run twice (second run:
all 11 pieces "unchanged", md5 of the 12 files equal); menu 3e twice and 5a twice (second runs unchanged, 387 objects); "7 Scan
for Silent Bugs" all checks passed (scene triangles now count a bloom's pieces once with its open flower). Builder: 11 pieces
cover all 2166 vertices of the open flower, closed fit within 0.000 mm. In Play mode (from Core, a scripted stand-in closed hand,
not a test): glow 0.084 before, 0.003 at 0.84 s, bud gone by 1 s; let go mid-bloom: finished on the tray; then open model, card
while held, effects and pad; second pick-up: card, no bloom; Crossfade (field switched in Play) still crossfades. Bloom stages
via Tools > Perfume Tryout > Debug > Bloom Scrub. Stills in `Docs/review/2026-12-21/`: `petals_0_bud_glowing.png`,
`petals_25_percent.png`, `petals_50_percent.png`, `petals_75_percent.png`, `petals_100_percent.png`,
`petals_50_percent_from_standing_spot.png`. Editor frame stats from the standing spot: closed 54 draw calls, at 50% 64 (SetPass
24), open 54; 138.3k triangles. **DEVICE:** STATUS check 3q.

## Magnolia, midday, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the magnolia's
pick-up depends on real hand input, so Ughurlu tests on the Quest with real hands (an exception to the "tests after every
sub-step" rule). No test was added or changed. Checked: compile 0 errors; Perfume/Desert shader 0 errors; menu 3e twice and 5a
twice (second runs unchanged); "7 Scan for Silent Bugs" all checks passed; the other wavs byte-identical after regenerating. In
Play mode (from Core, a scripted stand-in closed hand, not a test), state read out: bud glowing before; first pick-up: glow off,
2 sounds, bloom 4 s, no card until open; open: card while held, effects after the bloom (sun x1.57 from x1.45, 25 motes, pad
0.12); released: card hidden; Base: all off; back at midday: open, no effects, pad 0; second pick-up: card, no bloom, no sound;
CSV: one `grab,Magnolia,` row per pick-up. Bloom stages compared on frozen frames at 15/35/55/75%. Stills in
`Docs/review/2026-12-21/`: `magnolia_1_midday_bud_glowing.png`, `magnolia_1b_midday_bud_from_standing_spot.png`,
`magnolia_2_bloom_middle.png`, `magnolia_3_open_effects_card.png`, `magnolia_4_open_on_tray_effects.png`,
`magnolia_5_back_at_midday_open_no_effects.png`. Editor frame stats from the standing spot: 54-55 draw calls, 138.3k triangles;
61 / 140.8k with the flower held and the card. **DEVICE:** STATUS check 3p.

## Naseberry look-around card, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the halves and
the card's timing depend on real hand input, so Ughurlu tests on the Quest with real hands (an exception to the "tests after
every sub-step" rule). No test was added or changed. Checked: compile 0 errors; menu 3e twice and 5a twice (second runs
unchanged); "7 Scan for Silent Bugs" all checks passed, including the new follow-up card check. In Play mode (from Core, a
scripted stand-in closed hand, not a test), state read out with times: one half picked: no response, card hidden; second half
held, let go after 6.8 s: card shown at once, hidden 7 s later, flag set; second run, held on: card shown at about 10 s while
held; midday: no response, no card; back at dawn: response, no card. Stills in `Docs/review/2026-12-21/`:
`look_1_dawn_both_glowing.png`, `look_2_one_half_B_still_glowing.png`, `look_3_one_half_no_response_no_card.png`,
`look_4_both_response_card_still_holding.png`, `look_5_both_response_plants.png`, `look_6_midday_no_response_no_card.png`,
`look_7_midday_plants.png`, `look_8_back_at_dawn_no_card.png`. Editor frame stats, ahead view at dawn: 46 draw calls with the
card and the half's card, 41 without; 134-136k triangles. **DEVICE:** STATUS checks 3n and 3o.

## Naseberry, two halves, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the halves'
pick-up depends on real hand input, so Ughurlu tests on the Quest with real hands (an exception to the "tests after every
sub-step" rule). No test was added or changed (the existing cedar tests call `OnIngredientPicked` with one argument, which
still works). Checked: compile 0 errors; shader check 0 errors; menu 3e twice and 5a twice (second runs unchanged); "7 Scan
for Silent Bugs" all checks passed. In Play mode (from Core, a scripted stand-in closed hand, not a test) the state was read
out at each step: both halves glowing at dawn; A held: A's card, A not glowing, B glowing, record empty, no response; A let
go and taken again: nothing added; B taken: record [Naseberry], plants revive (amount 1, saturation 1.8), sun and ambient
change, 24 motes, sound once from B; midday: no response, no card, 0 motes; back at dawn: response again, sound count still 1.
Stills in `Docs/review/2026-12-21/`: `halves_1_dawn_both_glowing.png`, `halves_2_dawn_before_eye.png`,
`halves_3_half_A_held_card.png`, `halves_4_A_picked_B_still_glowing.png`, `halves_5_A_picked_no_response_eye.png`,
`halves_6_B_held_card.png`, `halves_7_both_picked_response_eye.png`, `halves_8_both_picked_response_above.png`,
`halves_9_midday_no_response.png`, `halves_10_back_at_dawn.png`. **DEVICE:** STATUS check 3n.

## Naseberry, top tone only, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but the naseberry
pick-up depends on real hand input, so Ughurlu tests it on the Quest with real hands (an exception to the "tests after every
sub-step" rule). No test was added or changed. Checked: compile 0 errors; "7b Check Perfume Shaders" 0 with errors; menu 3e
twice (profile unchanged on the second run); menu 5a twice (meshes and materials byte-identical, scene equal object by
object); "7 Scan for Silent Bugs" all checks passed (both halves: closed hand, Default layer only, no socket, solid collider,
kinematic, in Spawn Top, one hidden card); the plant meshes' UV3 feet: exactly six within 7.8 m. Editor stills (Play mode,
stand-in closed hand placed by a script, not a test) in `Docs/review/2026-12-21/`: `naseberry_1_dawn_glow.png`,
`naseberry_2_dawn_before_eye.png`, `naseberry_3_dawn_before_above.png`, `naseberry_4_dawn_after_eye.png`,
`naseberry_5_dawn_after_above.png`, `naseberry_6_card.png`, `naseberry_7_midday_eye.png`, `naseberry_8_back_at_dawn_eye.png`.
Editor frame stats at dawn (one eye, Editor, not the Quest): tray view 31 draw calls, 124k triangles; eye view turned left 22
draw calls, 89k triangles. **DEVICE:** STATUS check 3m.

## Spray flow, revised, 2026-12-21 (branch `mojave-Interactions`)

**No EditMode or PlayMode tests were run, as Ughurlu asked**: the automated tests use simulated interactors, but this flow
depends on real hand input, so Ughurlu tests it on the Quest with real hands (an exception to the "tests after every sub-step"
rule). Tests that described the removed flight (`SprayFlowTests`) were deleted; `SprayFixTests` was edited (hit from the
nozzle, card 1 and card 2 rules) and only compiled, never run. Checked: project compiles in the Editor, 0 errors; menu 5 twice
(Perfume2-4 byte-identical, template and Mojave equal object by object) and 6e twice (Core byte-identical, both thumb presses
off). Editor stills (Play mode, stand-in hand placed by a script, not a test): `Docs/review/2026-12-21/aim_1_card1.png`
(nozzle 15 cm from the strip, 13.8° off the mist, card 1 on), `aim_2_mist_side.png` (press, strip damp), `aim_3_card2_damp.png`
(card 2 above the damp strip). **DEVICE:** STATUS check 3l.

## Spray flow, new order, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor, no headset. EditMode `SprayFixTests`: aim point 12 cm out, away, 2 cm lower (both bottles); the 10° mist
19.5° from the aim (inside 25°); hit at the aim, not along the mist 45 cm out, not on the visitor's side, not 40° sideways or
low under the nozzle, judged along the mist direction; card rule; strip flight rules; thumb press present but off in Core;
new card words in all five world scenes. PlayMode `SprayFlowTests` (7, replaces `SprayCardTests`): cap off flies a resting
strip to the aim and shows the card, the strip follows the bottle; held strip does not fly; grab mid-flight stops it; cap on
and bottle down send it home; free hand's index sprays, bottle hand's index does not, card hides; strip outside the cone not
hit, at the aim hit. EditMode 139 of 139; PlayMode 111 of 112, the one failure the older
`SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`. Builders: menu 4, 5 and 6e twice each, second run unchanged.
Stills: `Docs/review/2026-12-21/flow_1_before_cap_off.png`, `flow_2_flying.png`, `flow_3_parked_card.png`,
`flow_4_mist_side.png` (bottle in a stand-in hand; in 1 to 3 it stays at its spot). **DEVICE:** STATUS check 3k.

## Thumb press third version and readout, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor, no headset. `SprayFixTests` (EditMode: zone within 8 cm of the top and not below half its height, incl.
the Quest screenshot's thumb position; readout line format; readout off in Core with both hands). `ThumbPressTests`
(PlayMode, 11: new case "thumb standing up beside the bottle sprays", outside case moved to 10 cm). EditMode 136 of 136; PlayMode 106 of
107, the one failure the older `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`. Scan: no FAIL (after giving the
readout canvas back its raycaster). Still: `Docs/review/2026-12-21/thumb_readout.png` (a push at the screenshot's thumb
position, 5.7 cm from the top: in, 6.0 mm, 1 push, 1 puff). **DEVICE:** STATUS check 3j with the readout APK.

## Thumb press second version and nozzle hole, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor, no headset. `SprayFixTests` (EditMode, now 22: hole on the far side, mist starts at it, 10° up; strip 45 cm
out along the mist not hit; thumb rule (bottle, no pinch); zone in and out cases incl. over the shoulder; push detector: 6 mm in
0.4 s once, 4 mm or slow not, a second push needs a lift; Core thumb press has no poke). `ThumbPressTests` (PlayMode, 10: push
on top and over the shoulder spray; outside, slow, pinching, no bottle, right after the grab do not; two pushes two puffs;
holding hand's index no; other hand's index on the resting bottle yes). With the zone check or the pinch check removed, the
matching tests fail. EditMode 134 of 134; PlayMode 105 of 106, the one failure the older `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`. Stills: `Docs/review/2026-12-21/spray_hole_close.png` (cap hidden, from the far side: the hole faces away from the visitor), `spray_hole_and_mist_side.png`. **DEVICE:** STATUS check 3i.

## Held bottle no longer moves with the thumb, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor, no headset. New: `GripAnchorTests` (EditMode, 3: palm-offset maths; each hand in Core holds by a Grip
Anchor that copies the Pinch Grab Pose) and `GripAnchorPlayTests` (PlayMode, 4, stand-in hand, bottle lifted off the table:
thumb push of 12 mm moves the bottle less than 1 mm, the palm moves it; held the old way by the pinch pose it moves more than
8 mm, the reported bug; after letting go the anchor follows the pinch pose; a pinch hold of the cap follows the pinch pose).
EditMode 131 of 131, PlayMode 103 of 103 (the older gaze test passed this run). **DEVICE:** check 3h in the STATUS headset list.

## Minimal spray fix, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. New: `SprayFixTests` (EditMode, 19: mist 35° up
and away in both bottle prefabs, aim point 12 cm out and below, strip at the aim hit, far along the mist or on the face side or
40° off not, thumb rule (bottle, straight thumb, no pinch), curl threshold, guard unchanged (holding index blocked, 0.5 s, 0.6 s),
card rule in every case, different hands, one thumb press per hand in Core off at start, one spray card per world hidden and not
touchable with the final text). `ThumbPressTests` (PlayMode, 7, real XRI poke moved down onto the top: straight thumb while
holding sprays once; bent thumb, pinch, bottle not held, right after the grab, the holding hand's index: no spray; other hand's
index on the resting bottle: sprays). `SprayCardTests` (PlayMode, 2, Mojave world: strip at the aim point hit, 32 cm along the
mist not; card shows with both held, above the bottle, hides on spray and stays hidden, hides on letting go, shows again,
hides when the bottle is let go). With the pinch check, the card's spray check or the thumb pass-through removed, the matching
test fails. EditMode 128 of 128; PlayMode 98 of 99, the one failure the older `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`. **DEVICE:** thumb press with real hands, mist direction feel, card legibility.

## Cedar card, 2026-12-21 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. EditMode 109 of 109; PlayMode 89 of 90. The one
failure, `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`, is older (showroom; the tracked pose driver resets the
head). New: `IngredientCardTests` (EditMode, 9: final text, show rule in every case, place and facing, one card in Spawn Base,
hidden, not touchable, Jost) and `CedarCardTests` (PlayMode, 4, real fist pick-up: shows, hides, shows again; pinch never;
follows the branch facing the head; response, sound and glow unchanged). With the 'held' condition removed, three of them fail.
Scan: 0 failures (after moving the glow's material copy into Awake). 5a twice: same scene. **DEVICE:** legibility, size,
height, following, fade, and whether it helps.

## Cedar response made stronger, 2026-12-21 (branch `mojave-Interactions`)

After a Quest test (change too faint): the sky photo is tinted too, values two to three times stronger. In the open Editor,
no headset: EditMode 100 of 100, PlayMode 86 of 86 (the gaze test passed this time). New: `SkyTint_IsWhiteWithoutAResponse_AndBlendsIn`;
the cedar data and PlayMode tests check the sky tint. **DEVICE:** whether it is now clear enough, or too strong. Also found:
near the rock the Quest showed the real room, which is its boundary passthrough; use a room-scale boundary of at least 2.5 × 2.5 m.

## Base notes step 3 (the cedar's response and hint glow), 2026-12-20 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. EditMode 99 of 99; PlayMode 85 of 86. The one
failure, `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`, is older and unrelated: in the showroom the head's tracked
pose driver resets the head to (0, 1.36, 0) before the gaze sample, so the ray hits the wall (seen with a temporary log line).
New: `IngredientResponseTests` (EditMode, 16: the Mojave cedar data; once per visit; blend and hold; stacking; mote rate; the
glow rule in every case; the pulse; every world has the 30-mote system and one light) and `CedarResponseTests` (PlayMode, 5,
real fist pick-up: light and fog over about 2 s, motes, one sound, nothing on a second pick-up; glow at sunset, off at the
pick-up and after; off when leaving sunset before a pick-up and back on return; the response holds over all three tones; the
swell still lifts the sun on top of it). With the response removed from the rig's light, the three light-and-fog tests fail.
Menu 5 twice: same five scenes. Audio regenerated: only `Cedar_Tone.wav` new, others byte-identical. Draw calls in the wide
sunset view: 32 before the pick-up (also with the old material), 33 after (the motes); triangles +48; one light.
**DEVICE:** look, glow strength and whether it is noticed, the tone's sound and level, the "cool, clear" feel.

## Base notes step 2 (the cedar), 2026-12-20 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. EditMode 83 of 83; PlayMode 80 of 81. The one
failure, `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`, is older and comes and goes. New: two EditMode tests in
`ClosedHandGripSetupTests` (Cedar exists with ClosedHandGrip, XRGrabInteractable on a layer no socket takes, BaseIngredient,
in Spawn Base only; it sits at the layout's place with the sunset still-life material and is no longer in the still-life mesh);
`CedarGrabTests` (PlayMode, stand-in hand with HandGripInput, at sunset: pinch takes nothing; fist picks it up, it follows the
hand, let go it floats home; one record for two pick-ups, two `grab,Cedar` lines; not takeable outside the base tone; a tone
change while held sends it home). Scan: 0 failures, with five new cedar checks. 5a run twice: same scene (object by object) and
byte-identical meshes. A close still of the sunset still life before and after the split differs in 2 of 921,600 pixels.

## No floating motes in the Mojave air, 2026-12-20 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. EditMode 81 of 81; PlayMode 77 of 78. The one
failure, `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`, is older and comes and goes (it passed in the full run
before this step). Replaced: `QuickWinTests.Motes_StayOffTheLineFromTheEyesToTheBottle` by
`PuffAndSmellMotes_LeaveTheLineFromTheEyesToTheBottle_After4s` (puff and smell moment). New: `AmbientMotesTests` in EditMode
(no Mojave tone has a rate above 0; each keeps a visible preset) and PlayMode (each tone: no emission and no motes in the air,
a spray puffs 40 motes with the tone's colour, opacity, size and life; the smell moment adds 40 rising motes at the paper).
With the old rates, the EditMode test and both PlayMode tests fail (checked by putting the old profile back for one run).
Menu 5a run twice: both scenes equal the committed one object by object. Fixed: the cap test in `MojaveGhostTests` let go
before XRI had moved the cap to the hand (failed once in a full run). Stills in `Docs/review/2026-12-20/motes_*`.

## Detachable cap, 2026-12-20 (branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package, no headset. EditMode 79 of 79; PlayMode 73 of 75. The 2
failures (`QuickWinTests.Motes_StayOffTheLineFromTheEyesToTheBottle`, `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`)
are older than this work; the gaze one is caused by the camera's tracked pose driver resetting the head every frame in the Editor.
Scan: 0 failures (new cap checks: seated kinematic without gravity or interpolation; light with continuous collision; sensible
snap and safety values; collides with every solid layer). New: `CapRulesTests` (9, EditMode), `CapPhysicsTests` (6, PlayMode,
showroom with real physics: lands on the table top and stays; picked up again from the table with the bottle not held; stays
put when the bottle moves; the other hand's fingertip still sprays with the cap off; dropped beside the table it falls to the
floor and floats back on; looking at the loose cap logs gaze 0, which fails without the gaze change). Changed: the cap test in
`MojaveGhostTests` (falls instead of floating back; upright-but-turned snaps on, tipped does not), the two cap tests in
`HandlingStressTests` (fall, then safety return). Play-mode stills in `Docs/review/2026-12-20/`. APK built with the Perfume
Tryout Quest profile; not installed (the user installs it).

## Base notes step 1, 2026-12-20 (closed-hand grab, branch `mojave-Interactions`)

In the open Editor on a Mac through the Unity Pipeline package (not batch mode), no headset. EditMode 70 of 70 passed;
PlayMode 67 of 69 passed. The 2 failures (`QuickWinTests.Motes_StayOffTheLineFromTheEyesToTheBottle`,
`SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`) failed before these commits too and with the new files taken out.
New: `FistDetectorTests` (12, including the XRI simulator's six hand poses as measured), `ClosedHandGripSetupTests` (5: bottle
prefabs, test paper in the template and Mojave worlds, both hands in Core), `ClosedHandGripTests` (10, PlayMode, stand-in hand
with a `HandGripInput`: pinch and poke do not pick up the bottle, fist does, pinch-then-fist does, a slightly looser fist keeps
it, an open hand lets go, other objects still take a pinch, a controller still grabs). Play-mode check with the XR
Interaction Simulator in hand mode, the real Core and showroom: simulated joint curl → `HandGripInput` → Near-Far
interactor → bottle held by the right hand; stills in `Docs/review/2026-12-20/`. Menu 6d run twice: the second run changes
nothing. No APK built.

## Whole project, 2026-12-19 (Phase 4, waves 1 and 2)

Batch mode on a Mac, no headset. EditMode 67 of 67 passed; PlayMode 60 passed, 0 failed, 11 skipped on purpose; the project scan passed. APK: 126.0 MB, **not installed on a Quest yet**. New test classes:
`SlotVisibilityTests`, `QuickWinTests` (panel, ring, contact shadow, moving perfume, label, motes), `ScatterPlannerTests`.
Changed on purpose: `BottleVisibilityTests` allows clear glass but fails if the glass vanishes or, from the side, loses its
outline; the scan allows 8,000 triangles per bottle (was 3,000).

## Whole project, 2026-12-18 (Phase 3: hands, spray, test paper)

Local branch `ughurlu/mojave-steps` after `a41b23b`, batch mode, no headset, no simulator. "Press" in these tests is a real
XRI poke interactor moved through the scene by code, a little every frame; it is not a tracked finger.

| Suite | Before (Phase 2) | After |
|---|---|---|
| EditMode, all assemblies | 49 of 49 passed | 62 of 62 passed (new: `SprayGuardTests` 4, `SmellMomentTests` 8, `WorldTemplateTests` 1) |
| PlayMode, all assemblies | 37 passed, 0 failed, 10 skipped on purpose | 52 passed, 0 failed, 10 skipped on purpose (new: `GripTests` 4, `PressToSprayTests` 5, `TestPaperTests` 6) |
| **7 Scan for Silent Bugs** | All checks passed | All checks passed |
| Review runs (by name) | – | `Measure_World` 4/4, `Photograph_MojaveGhost`, `Sample_SessionFile` (writes `key_moment,test_paper`), `Record_MojaveGhostVisit`: all passed; output in `Docs/review/2026-12-18/phase3/` |
| **8 Build Quest APK (development)** | 109.2 MB | 109.0 MB, 0 errors, 2 warnings. **Not installed on a Quest yet** |
| **DEVICE** | – | Grip with real hands, press to spray (hit and miss counts), the test paper, 72 fps per tone: see the headset checklist in `Docs/STATUS_MojaveGhost.md` |

## Whole project, 2026-12-17 (one world at a time)

Local branch `ughurlu/mojave-steps`, batch mode. Nothing here used a headset or the Meta XR Simulator (not installed).

| Suite | Before (`b93cbab`) | After |
|---|---|---|
| EditMode, all assemblies | 19 of 19 passed | 34 of 34 passed (new: `StudyLogicTests`) |
| PlayMode, all assemblies | 27 passed, 0 failed, 4 skipped on purpose | 37 passed, 0 failed, 9 skipped on purpose (new: `SessionFlowTests`, a whole visit for each of the four codes) |
| **7 Scan for Silent Bugs** | All checks passed | All checks passed |
| **8 Build Quest APK (development)** | 78.2 MB | 78.2 MB; `com.tum.mgthn0183.perfumetryout`, "Perfume Tryout"; scenes: Core, showroom, Mojave Ghost |

The skipped tests measure, record or write files and run only by name. Changed on purpose, because the visit changed:
`TwoBottlesHeld` is gone (only one bottle can be picked up now; `DisplayBottles_NoHandCanTakeThem` replaces it), and
`OtherBottles_CannotBeTaken` became part of the check that the other bottles are unloaded in a world.

## Whole project, 2026-12-10

Run before the push to the new repository, with **no build profile active** (the state of a fresh clone), batch mode:

| Suite | Result |
|---|---|
| EditMode, all assemblies | 19 of 19 passed |
| PlayMode, all assemblies | 27 of 27 passed, 2 skipped on purpose (ESSENCE `JourneyTests` 4; Perfume `MojaveGhostTests` 11, `BaselineTableTests` 3, `HandlingStressTests` 9). Skipped: `CaptureStills` and `PerformanceBaseline.Measure_EverySpace`, which rewrite files in `Docs/` and now run only when asked for by name (`-testFilter <full test name>`) |
| Compiler warnings | None |
| **Tools > Perfume Tryout > 7 Scan for Silent Bugs** | All 224 checks passed |
| **Tools > ESSENCE > Validate Scene** | 1391 of 1391 passed |
| **8 Build Quest APK (development)** | Succeeded, `Builds/PerfumeTryout.apk` 72.4 MB, checked with `aapt2`: `com.tum.mgthn0183.perfumetryout`, label "Perfume Tryout". The build report lists all six scenes (room, four worlds, template). Two earlier builds that day were wrong and are fixed: the first carried the ESSENCE app id, and the 61.3 MB build packed only the room scene, with no perfume worlds (found on the Quest 3, see below) |
| Quest 3 start (remote, nobody wearing the headset) | Installed on 2026-12-10 for the Ughurlu profile and started over `adb`. First try: paused at once, no 6DoF tracking. Second try (61.3 MB build): ran with focus, then the Quest boundary dialog took over (no boundary set in that room); a controller ray hovering bottle 3 logged that `Perfume3_World` was not in the build, which uncovered the room-only build. Third try (72.4 MB build): ran with focus for 40 s with no Unity errors, 72 of 72 fps, app GPU time about 3.1 ms per frame, GPU about 30 %, CPU about 23 %; an in-headset screenshot shows the room, the counter and bottles 3 and 4. Picking up bottles, ENTER, the worlds and Back were **not** checked, because nobody was wearing the headset |

`HandlingStressTests` tries to break the bottle handling: a bottle set on another slot's riser, a bottle that ends up
below the floor, 40 alternating Enter/Back presses during the transitions, Back while the bottle floats to the rock, a
drop during the dissolve, a hand-to-hand pass, two bottles in two hands, the cap left in the air, and touching hidden
bottles inside a world. Three of these found bugs, which are fixed (see `Docs/AI_Usage_Log.md`, Session 8).

## Whole project, 2026-12-08

Run after the clean-up on branch `cleanup-docs` (batch mode, `-buildTarget Android`):

| Suite | Result |
|---|---|
| EditMode, all assemblies | 19 of 19 passed (ESSENCE 18: `PerfumeLogicTests` 11, `StudyDataTests` 7; Perfume 1: `PrepareWorldMaterialsTests`) |
| PlayMode, all assemblies | 20 of 20 passed (ESSENCE `JourneyTests` 4; Perfume 15: `MojaveGhostTests`, `BaselineTableTests`; `PerformanceBaseline` 1) |
| **Tools > Perfume Tryout > 7 Scan for Silent Bugs** | All checks passed |
| **Tools > ESSENCE > Validate Scene** | 1391 of 1391 passed with no build profile active. With the perfume build profile active it reports 1 failure ("the ESSENCE scene is in the build list"), because the profile's own scene list replaces Build Settings; run **Tools > Perfume Tryout > Use Course Build** first |

Nothing in this run used a headset.

## ESSENCE and showroom automated suites (2026-11-23)

| Suite | Result |
|---|---|
| EditMode: `PerfumeLogicTests` (11) | 11 passed |
| EditMode: `StudyDataTests` (7) | 7 passed |
| PlayMode: `JourneyTests` (4) | 4 passed |
| `Tools/ESSENCE/Validate Scene` | 1391 of 1391 checks passed (includes the hand-tracking checks) |
| `Tools/Quest Setup/4 Verify Scene` on `Showroom.unity` (Stage 2 and 3, Session 3 decks) | 52 of 52 checks passed (rig has hands; showroom is the first ticked build scene) |
| OpenXR Project Validation, Android | 0 errors; 1 warning (SSAO on the desktop `PC_Renderer`, which Android's Mobile quality level does not use) |
| Headless Android build of the course showroom, `Builds/Showroom.apk` | Succeeded (55 MB, arm64-v8a, OpenXR loader, declares hand tracking) |
| Headless Android build of ESSENCE, `Builds/Essence.apk` | Succeeded (57 MB, `com.tum.mgthn0183.essence`, arm64-v8a, OpenXR loader, 0 errors); manifest declares `oculus.software.handtracking` (not required) and `com.oculus.permission.HAND_TRACKING` |

## Required test cases

| # | Test case | Status | Evidence |
|---|---|---|---|
| 1 | Project opens without new compile errors | PASS (auto) | All batch runs compile with 0 errors |
| 2 | Existing XR rig preserved | PASS (auto) | Validator: exactly one XR Origin, one Interaction Manager, one EventSystem; `DemoJourney` |
| 3 | User can teleport | DEVICE | Teleportation Areas with colliders on the Teleport layer are checked; the transition uses the rig's Teleportation Provider in `DemoJourney`. Thumbstick teleport itself is untested |
| 4 | Snap turning works | DEVICE | Snap Turn Provider present at 45 degrees (Stage 3 scan). Untested on device |
| 5 | Existing product grabbing still works | PASS (auto) / DEVICE | `Onboarding` test grabs a Stage 3 product; controller grab untested |
| 6 | Ingredient displays respond to interaction | PASS (auto) / DEVICE | Vial select events drive selection in all PlayMode tests; hover highlight unseen |
| 7 | Each ingredient can be selected | PASS (auto) | Validator: one vial per note; the PlayMode tests select all nine notes through their vials; logic tests cover all 27 recipes |
| 8 | Selected ingredients are visibly indicated | DEVICE | Ring, section sign and formula panel are wired (validator); appearance not viewed at runtime |
| 9 | A selection can be changed | PASS (auto) | `DemoJourney`: bergamot replaced by pink pepper |
| 10 | Incomplete recipes cannot be confirmed | PASS (auto) | `Validator_RejectsIncompleteRecipes`, `DemoJourney` |
| 11 | Complete recipes can be confirmed | PASS (auto) | `DemoJourney`, `DifferentRecipes` |
| 12 | Bottle updates based on the recipe | PASS (auto) / DEVICE | Bottle holds the created perfume; colours and label not viewed at runtime |
| 13 | Description matches the chosen notes | PASS (auto) | `Story_IsBuiltFromTheChosenNotes` (all 27 recipes) |
| 14 | Environment selection is deterministic | PASS (auto) | `World_IsDeterministic_AndNeverNeutral`, `World_FollowsTheDominantNotes`, `World_EveryFragranceWorldIsReachable` |
| 15 | Transition is user initiated and comfortable | PASS (auto) / DEVICE | Rig does not move until `EnterPresentation` is called; fade + teleport only. Comfort needs a headset |
| 16 | Bottle can be inspected in its environment | PASS (auto) / DEVICE | Bottle is on the display socket and can be selected there |
| 17 | User can return or finish | PASS (auto) | `DemoJourney` |
| 18 | Restart leaves no stale state | PASS (auto) | `DemoJourney` end: no perfume, no selections, bottle reset, rig back in the atelier |
| 19 | Demo Mode works independently of Research Mode | PASS (auto) | Demo creates no study folder; after research sessions Demo writes nothing more |
| 20 | Research Mode assigns and records a condition | PASS (auto) | `Research` test: A then B, written to `sessions.csv` |
| 21 | Conditions share product information and interactions | PASS (auto) | Same recipe, same card title, same three stands, same controls in both conditions; one shared stage object |
| 22 | Consent gating prevents unauthorised logging | PASS (auto) | `Logger_WritesNothingBeforeConsent`; declining leaves no folder |
| 23 | Research sessions produce correctly formatted data | PASS (auto) | CSV column count and values, JSONL line format checked |
| 24 | Logs contain no unwanted identifying information | PASS (auto) | `Summary_HasNoIdentifyingColumns`; only ids listed in `DataDictionary.md` are written. Human review of a real file recommended |
| 25 | Missing references do not crash | PARTIAL | All components null-check their references and the validator finds unassigned fields; not fuzz-tested |
| 26 | Project can be built for Android | PASS (build) | See the suite table |
| 27 | Device performance | DEVICE | Not measured. Target 72 fps; procedure in `QuestBuildGuide.md` |

## Course showroom on a Quest 3 (2026-11-23)

Session 3 finish line, measured with the headset connected over USB:

| Check | Result |
|---|---|
| Build in the open Editor (`Showroom.unity` only) | Succeeded, 0 errors |
| Install and launch on Quest 3 (Horizon OS, Android 14) | Installed; app process started; OpenXR runtime loaded |
| Frame rate, standing in the showroom, 20 s of VrApi log | 72-73 / 72 fps, 0 stale frames, app time about 3.9 ms, GPU about 36 % |
| Frame rate while the tester interacted (20 s) | 72-73 / 72 fps, 2 stale frames, app time 4.9-6.7 ms, GPU about 50 %. Whether a product was held the whole time is not confirmed |
| A teammate (Kripa) grabs, teleports, presses the button, sockets a product | Reported working by the tester in the headset on 2026-11-23 (grab, teleport, button, socket). The recording shows the ray hover highlight; the other actions are not visible in it |
| 20 s cast recording for the report | `Builds/Recordings/Stage3_cast_2026-11-23.mp4` (git-ignored), recorded with `adb screenrecord`: raw two-eye lens view, and the image stops changing after about 7 s. Remote recording through MetaCam is refused on this headset. For the report, record a cast in MQDH or with the headset's Camera app |

## Device-only checks still open

- [ ] Install `Builds/Essence.apk`, launch from Unknown Sources
- [ ] Ray press, grip grab (near and far), teleport, snap turn with real controllers
- [ ] Text is readable on every panel from where the user stands; the vial labels can be read without bending
- [ ] Vial and bottle heights are comfortable; the bottle label is readable when held
- [ ] Hover highlight, selection ring, creation light and doorway glow look as intended
- [ ] Fade transition feels comfortable; arrival position and facing are right
- [ ] Each of the five worlds and the neutral studio: appearance, ambience level, 72 fps
- [ ] Haptics on hover and select
- [ ] Research session end to end; pull `EssenceStudy` with adb and open the files
- [ ] Taking the headset off mid-session: `interruptions` increases and the session continues

## Known issues and limits

- Visual quality was judged from editor stills only. Scenery is stylised geometry generated from code; there are no
  textures beyond subtle grain and stone tiles.
- All audio is synthesised and has not been listened to. Levels may need adjusting; replace with licensed recordings for a final version.
- The only font is LiberationSans.
- The Starter Assets rig still has its Jump, Gravity and Climb providers. Continuous move is disabled.
- Hands: pinch-to-select, pinch-grab, poke and teleporting to the three floor rings are configured but untested on a headset; hands cannot snap turn.
- A bottle left anywhere but its display returns there after 3 seconds, so it cannot be set down elsewhere.
- In Research Mode an app kill while paused leaves an event file without a summary row.
- `Create Demo Data` overwrites Inspector edits to notes, worlds and naming rules (not the study configuration).
- OpenXR Project Validation shows one warning: an SSAO renderer feature on the desktop `PC_Renderer`, which Android does not use.
- The consent text is a draft and must be approved by the team.

## Perfume tryout (group baseline)

| Check | Result |
|---|---|
| PlayMode `Perfume.Tests` (`MojaveGhostTests`, `BaselineTableTests`) | See the 2026-12-08 run above |
| EditMode `PrepareWorldMaterialsTests` | See the 2026-12-08 run above |
| **7 Scan for Silent Bugs** | See the 2026-12-08 run above |
| Development APK, `Builds/PerfumeTryout.apk` | Built 2026-12-07, 94.8 MB, 0 errors |
| Installed on a Quest 3 with `adb` and started (2026-12-07) | The app process ran and the log showed no exceptions. Assigned to: All four (Isilay, Ya-chun, Kripa, Ughurlu). log who tested and what was checked in the headset |
| Editor performance numbers (Session 7) | `Docs/perf/baseline_editor.md`; headset frame times not measured |

# Human sign-off and headset checklist

Nothing in this section has been signed off. Mojave Ghost items are Ughurlu's; every other item is shared by all four members (**Isilay**, **Ya-chun**, **Kripa**, **Ughurlu**). A tick still needs a sign-off date; the AI must not tick these boxes.

## Consent and study protocol (ESSENCE)

- [ ] Consent text in `Assets/_Project/ESSENCE/ScriptableObjects/StudyConfiguration.asset` (marked **DRAFT**; default in
  `StudyConfiguration.cs`) approved by the team and the instructor, and checked against the university's consent
  procedure. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Approved: ____ Date: ____
- [ ] `Docs/ResearchProtocol.md` (draft for instructor review) reviewed. Known confounds the team must accept or redesign:
  condition B has ambience and A has none, so sound and visuals cannot be separated; head-direction dwell is a proxy
  that over-counts things in front of the head and under-counts side glances; the researcher is not blind to the
  condition. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Reviewed: ____ Date: ____
- [ ] `Docs/Questionnaire.md`: the items are proposed and not a validated scale. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Wording approved: ____ Date: ____
- [ ] Data handling (retention, deletion, ethics or data-protection approval). Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Decided: ____ Date: ____

## In-app copy

- [ ] ESSENCE note descriptions, impression words and story clauses (`Assets/_Project/ESSENCE/ScriptableObjects/Notes/`,
  written by `EssenceDataBuilder.cs`), naming rules (`NamingRules`), tutorial and panel texts. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Approved: ____ Date: ____
- [ ] Mojave Ghost spec card and the coaster descriptions (`PerfumeSetup.Profiles.cs`, `Assets/Perfume/Profiles/MojaveGhost.asset`).
  The card rows come from the brief; the coaster descriptions were written by the AI. Assigned to: **Ughurlu**. Approved: ____ Date: ____
- [ ] Perfume tryout panel texts (Enter prompt, tone panel, Back button, empty-slot card). Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Approved: ____ Date: ____

## Audio (27 synthesised clips, none listened to)

- [ ] ESSENCE: 15 clips from `Tools/generate_audio.py` in `Assets/_Project/ESSENCE/Audio`. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Listened to: ____ Date: ____
- [ ] Perfume: 10 clips (plus Cedar_Tone, Naseberry_Bloom, Magnolia_Breath, Magnolia_Bloom, Magnolia_Pad, Button_Click added later) from `Tools/generate_perfume_audio.py` in `Assets/Audio/Perfume`. Assigned to: **Ughurlu**. Listened to: ____ Date: ____
- [ ] Showroom: `Assets/Audio/Placeholder_Click.wav`, `Placeholder_Pickup.wav`. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Listened to: ____ Date: ____

## Visuals and comfort on a Quest 3

- [ ] Procedural and Blender geometry, materials and lighting of the boutique, the Mojave Ghost world and the starter
  worlds look as intended. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Checked: ____ Date: ____
- [ ] Dissolve (boutique ↔ world) and haze are comfortable. Assigned to: **Ughurlu**. Checked: ____ Date: ____
- [ ] Text is readable: spec card, coaster labels, Enter prompt, tone panel; ESSENCE panels and vial labels. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Checked: ____ Date: ____
- [ ] ESSENCE worlds and the neutral studio: appearance, ambience level. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Checked: ____ Date: ____

## Controls and performance on a Quest 3

- [ ] Perfume tryout: grab with controllers and hands, ENTER and tone buttons by touch (hands: index fingertip only) and by ray (controllers only), Back, putting the bottle
  down in a world, cap off and on, spray, teleport and turn. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Checked: ____ Date: ____
- [ ] One world at a time (2026-12-17), step by step in `Docs/STATUS_MojaveGhost.md` (headset checklist): start panel by
  hand, display bottles stay put, no stutter after ENTER, fog on the mountains, Back, the end after 4 minutes, next
  participant without restarting the app, data files on the headset. Assigned to: **Ughurlu**. Checked: ____ Date: ____
- [ ] Perfume tryout frame rate: no frame over 13.9 ms in the boutique, each tone, and the dissolve (profiling APK or
  Meta VR Developer Hub's Performance Analyzer). Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Measured: ____ Date: ____
- [ ] ESSENCE: every item under *Device-only checks still open* above. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Checked: ____ Date: ____
- [ ] Research data retrieval: pull `EssenceStudy` with `adb` and open the files. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Done: ____ Date: ____

## Trademark and stimulus

- [ ] `Assets/Perfume/CREDITS.md`: Byredo and Mojave Ghost are used as an academic study stimulus only; the label wording
  and spec card reproduce the real product. Assigned to: **Ughurlu**. Confirmed with instructor: ____ Date: ____
- [ ] Reference photos in `Assets/Perfume/Reference~/MojaveGhost/` stay out of the build (`~` folder) and are not
  redistributed. Assigned to: **Ughurlu**. Checked: ____ Date: ____
- [ ] Bottle measurements (`Docs/validation/BottleTrace.md`) verified against the stimulus. Assigned to: **Ughurlu**. Verified: ____ Date: ____
- [ ] "ESSENCE" and the generated perfume names: no trademark search has been done. Assigned to: **All four (Isilay, Ya-chun, Kripa, Ughurlu)**. Decision: ____ Date: ____
