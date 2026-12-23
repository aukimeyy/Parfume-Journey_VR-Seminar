# Phase 6: complete fix list after the dry run

Read `CLAUDE.md` and the top of `Docs/STATUS_MojaveGhost.md` first. Save this file as `Docs/prompts/phase-6-dry-run-fixes.md`.

**Goal:** interactions that work with real hands, and a world without the visible faults below, before the freeze on **12 January** (pilot 18 to 19 January).

| Part | Steps | Ends with |
|---|---|---|
| A. Interaction | 6.0 bugs, 6.1 one-hand spray, 6.2 movable items, 6.3 cards and survey | APK 1 for the Quest |
| B. Look | 6.4 mountains, 6.5 other faults in the world, 6.6 boutique | Pictures for my yes |
| C. Finish | 6.7 Quest results, full check | APK 2, status file |

Part B does not need the Quest, so do it while APK 1 is being tested. If time gets short, cut in this order: 6.6, 6.5, never 6.0 to 6.3.

**Rules**
- Branch `ughurlu/dry-run-fixes` from the newest local commit of `ughurlu/mojave-world-quality`. Never push or merge unless I ask. Leave the uncommitted ESSENCE materials, `Unity_Hand_Medium.mat` and the PDF alone.
- Interaction and card changes are shared code and must work the same in all four worlds. Only 6.4 and 6.5 are Mojave's.
- Per step: short plan, wait for my "go", build, tests, commit, stop. Say plainly what was only tested in the Editor.
- The findings below come from reading the code and the review pictures. Confirm each one first; if one is wrong, say so and skip it.
- Change the scenes through the builder scripts, not by hand, so a rebuild keeps everything.
- Check names in the installed XRI 3.3.2 and XR Hands 1.7.3 source. Do not add the Meta Interaction SDK; its spray-bottle sample (`WaterSpray.cs`, HandGrabUse) is only the model for the idea.
- Hand values are starting values: put them in one settings asset.
- Limits per eye: 500k triangles (now up to about 382k), 150 draw calls, no memory allocated per frame.

# Part A: interaction

## 6.0 Bugs found in the code

1. **Spray works with the cap on.** `m_SprayRequiresCapOff` is false, so a press on the cap sprays and can make the strip damp, while the card says "Remove the cap." Set it to true for every bottle and update the test that expects false. A press on the cap does nothing, and the cap card stays.
2. **Ingredients ignore lost tracking.** The bottle and the strip hang still for 2 s when a hand loses tracking; `BaseIngredient` floats home after 0.6 s as if it had been let go. Give it the same rule, and share the code instead of copying it.
3. **Tipped cap falls through the bottle.** The two never collide. When the cap is let go tipped within about 5 cm of the nozzle, let it float to its seat, or slide off beside the bottle.
4. **Cap flies into the hand.** Carrying the bottle more than 1.5 m from a cap on the table brings the cap to the bottle and closes it. Let it wait where it lies as long as it is on a surface; bring it back only if it fell, or when the visit returns to the boutique.
5. **Sudden end after 4 minutes.** At 240 s the world ends without notice, maybe in the middle of a smell. If a smell or an opening flower is running, let it finish, at most 5 s more. No countdown. Log the real time as now.

**Tests** for each, with both hands. **Stop.**

## 6.1 Spray with one hand

**Goal:** hold the bottle in one hand, index finger on top, press, and it sprays.

**What stands in the way now**
- `FistDetector` needs the index finger bent (0.5 to pick up, 0.3 to keep). Laying the index on the nozzle straightens it, so the bottle drops.
- `PerfumeBottle.Press` refuses the holding hand's index.
- The bottle is held wherever the fingers first touched it, so the finger never has a fixed distance to the nozzle.
- The thumb press (8 cm zone, 6 mm within 0.4 s) never sprayed on the Quest, and the cause was not measured. Keep it off.

**Build**
1. **Keep hold without the index.** Pick-up stays as it is. Once the bottle is held, only middle, ring and little finger count: 2 of 3 above 0.4. The index is free. Other ingredients keep the old rule.
2. **Settle the bottle in the hand.** On pick-up, move it within 0.12 s so the nozzle top is 45 mm out from the index knuckle along the palm normal and 10 mm above it. Correct at most 40 mm. Keep its rotation, so the label still faces the visitor and the mist still goes away from the face. Then hold it by the palm as now.
3. **Invisible press box** (a zone, never a physical collider), fixed to the bottle: 90 x 90 mm wide, 80 mm high, from the glass shoulder (56 mm above the base) to 136 mm. The nozzle top is at 75.7 mm. Fingers round the glass stay below it.
4. **Ready:** cap off, bottle held, the holding hand's index tip inside the box for 0.15 s.
5. **Press:** within 0.08 to 0.5 s, either the index tip moves 10 mm down along the bottle's axis, measured relative to the palm, or the index curl rises by 0.12. Moving the whole hand must not count.
6. **Again:** only after the finger has come back half way. Keep the 0.6 s pause between puffs and the 0.5 s block after picking up.
7. **Lost tracking:** if the index tip is not tracked, do nothing and start "ready" again. Never spray from a guess.
8. **Feedback:** the nozzle follows the finger down, 4 mm at most; hiss and mist at the press point.
9. **Backup:** the free hand's index still works. If the bottle is held with the cap off and nothing was sprayed for 10 s, the card adds: "You can also press with your other hand."
10. **Card:** "Aim at the strip and press the top with your index finger." Place it so it never covers the strip (known open bug): move it up or to the side away from the strip.
11. **Data:** add to each spray row how it was made (`one_hand` or `other_hand`), at the end of the row, and update `DataDictionary.md`.
12. **Test readout** (menu switch, off for participants): index tracked or not, tip position in the box, travel in mm, curl change, ready, pressed, reason for refusal. Also write it to a separate test file, so one Quest run shows why a press failed.

**Tests:** straight index keeps the bottle; opening the other fingers drops it; press sprays once; moving, tilting or shaking the hand does not; lost index does not; cap on does not; both hands; other-hand press still works; the pointing free hand never steals the bottle.

**Quest gate (3 people, each hand, 10 presses):** at least 9 of 10 spray, no spray during 10 pick-ups and put-downs. Below 8 of 10 after one tuning round: the other hand becomes the main instruction again. Use one method for all participants of the study.

**Stop** when the tests pass. The readout goes into APK 1 (after 6.3).

## 6.2 Every ingredient can be picked up by hand

The visitor can take every ingredient in the hand, turn it and look at it: on the boutique table before entering, and on the slab in each tone. No arrival animation: the items fade in and out with the tone as they do now.

**What works now** (check it first)
- Can be picked up: both naseberry halves (dawn), magnolia (midday), cedar (sunset).
- Fixed, merged into the still-life mesh: ambrette pods (dawn), sandalwood and violets (midday), vetiver and musk dish (sunset).
- Fixed, on the boutique coasters: naseberry, violet, magnolia, cedarwood.

**In the world**
- Cut the five fixed items out of the merged mesh after the light bake, the way the cedar and the naseberry were (`SplitOff`, `AddIngredient`), so they look the same as before. The tray, coasters, labels and slab stay fixed.
- Same handling as the cedar: closed hand, follows the hand, floats back to its place 0.6 s after letting go, only while its tone shows. If the tone changes while one is held, do what the cedar does now.
- Each gets a card. Draft the five texts in the style of the existing ones and show them to me before building. Label them as notes of this perfume; invent no facts.
- No new light, sound or particle response for these five, only the soft hint glow until the first pick-up. The three existing responses stay as they are. The musk dish keeps its warm glow.

**On the boutique table**
- The four coaster items get the same grab and float back to their coaster. No card (the label is on the table) and no world response.
- Picking one up here must not count as a pick-up in the world: naseberry, magnolia and cedar must still glow and respond there at the first pick-up.
- If one is held when the visitor presses ENTER, release it and put it back before the room fades. Everything stands in its place again for the next participant.

**For all of them**
- Grab box: the item's own size, at least 50 mm in every direction, and never overlapping a neighbour's box, the bottle's or the smell strip's. Where 50 mm does not fit, tell me the size you used.
- Items never push the bottle, the cap or each other. One hand holds one thing. Lost tracking: as fixed in 6.0.
- Two items close together: the nearest one to the palm is taken, never both.
- Shared code: a teammate's items become movable through the same builder step and data, in all four worlds.
- Data: log each pick-up with the item and where it was (`boutique` or `world`), without changing the existing rows. Update `DataDictionary.md`.
- At most 10 more draw calls in any view.

**Tests:** each of the 13 objects (4 boutique, 9 world) can be taken with each hand and returns home; hidden tones give nothing; boutique pick-ups do not start world responses; ENTER while holding; tone change while holding; second visit starts clean.

**Stop:** a video of every item picked up once, and the list of grab boxes.

## 6.3 Cards, panels and survey

1. **Overlap.** Check the ingredient card, the tone panel, the follow-up card and the spray cards against each other, the bottle, the strip and the tray, in all tones, for eye heights 1.45, 1.6 and 1.8 m, with an item held in either hand. Fix it by position first. Sorting order only decides what is drawn on top; it does not remove the overlap. Never show more than one card at a time: with a naseberry half in each hand two cards show now. The item picked up last wins, and an ingredient card wins over a hint card.
2. **Smell strip hint.** Replace "Pick up the damp test strip." with "Want to smell it? Pick it up."
3. **Smell strip grab box.** Its collider is only 14 x 6 mm wide. Give it a separate grab box, 50 x 50 mm wide and 20 mm longer than the strip at each end. It must not push the bottle, the table or other items, and must not take a grab meant for the bottle or tray. The visible strip stays the same.
4. **Survey answers.** The gap between columns is 5.6 mm. Meta's touch guide asks for targets of at least 22 x 22 mm with 12 mm between them (https://developers.meta.com/vr/design/touch_bp/). Use a 14 mm gap, which leaves buttons about 37 mm wide, and at least 12 mm between rows. If a table then gets buttons under 22 mm high, make the panel taller. Don't change questions, order, codes or which questions share a page. First tell me whether "stars" exist in Kripa's branch `journey/questionnaire-panels`; that survey is hers, so don't merge it without my yes.
5. **Finger touch.** On every button: only the index tip presses, once per touch, with a visible hover and pressed state and a click. Block a second press for 0.25 s. Check that the poke point sits on the tracked index tip of both hands, not on an offset. Add a test scene view that draws both, for the Quest.

6. **Readable cards.** The hint and ingredient cards have 6 to 7 mm text on a board that is only 62 % opaque, and in the review film they are hard to read against the desert. Use at least 10 mm for the hint text, 9 mm for the ingredient text and a board of about 88 %. Make the board larger if needed, never the text smaller. Then repeat the overlap check.
7. **Smell strip looks like a table leg.** Seen from the standing spot, the white strip stands right in front of the tray and seems to carry it. Try two places where it stands alone against the stone, within easy reach and clear of tray, bottle, ring and tone panel. Show me both and wait for my choice. It is a shared position (`k_PaperRest`), so it moves in all four worlds. Check the spray range and the vetiver overlap at sunset again.
8. **Kripa's newer survey** (`23432a6`): do not merge. Tell me in five lines what it changes (question codes, 13 new ingredient questions, length), and check that the wider buttons also fit its pages, without changing her branch.

**Stop:** before/after pictures, then build **APK 1** with 6.0 to 6.3 and the hand readout on, and a one-page Quest checklist for my friend: the spray gate of 6.1, each item picked up once, card readability, survey buttons, index finger of both hands, and the frame rate run from `Docs/perf/phase5_quest_measuring.md`.

# Part B: look

## 6.4 Light on the mountains

Ughurlu's feedback: the light on the mountains looks off. Only Mojave's distance ring (`Tools/Blender/build_mojave_ring.py`); it can be done while 6.1 waits for the Quest. Keep the shapes, the sun directions and the near ground; the skies too, apart from the dawn horizon below.

**What is visible** (`Docs/review/2026-12-23/`)
- Dawn: the range ahead is one flat purple, like a paper cut-out, before an orange sky. The sun stands behind the visitor to the right, so slopes facing it should catch warm light.
- Midday: blue-grey and soft, almost no difference between sunny and shaded slopes, while the ground in front has clear sunlight.
- Sunset: evenly pink, with pale lumps at the foot. The low sun on the left should give warm left sides and dark right sides.

**Likely causes in the script: check each with a small draft render before changing it**
1. `away` multiplies sunny and shaded slopes alike with purple (dawn 0.56, 0.64, 0.82), which removes the warm sunlight.
2. `roll` starts early (dawn 0.34, sunset 0.24) and presses the bright slopes together.
3. One haze colour for the whole circle, while the sky's horizon changes with direction.
4. Midday's ring is rendered with sun 1.58, the scene uses 1.9.

**Build**
- Tint only the shade, not the sunlit slopes: weight it by the sunlight each point receives (separate sun and sky passes), or remove `away` if 2 and 3 are enough.
- Take the haze colour from the sky picture's horizon in the same direction. The farthest range fades towards it, the nearest range keeps its own rock colour, so the ranges separate in depth.
- Real shadows from ridges into the valleys; no pale lumps at the foot.
- Starting targets for the range ahead, sunlit / shaded: dawn `#B98F85` / `#6F6C8C`, midday `#A89C90` / `#6C7788`, sunset on the left side `#C47A4C` / `#5E4258`. Sunlit slopes about 1.5 to 2 times as bright as shaded ones, measured in linear light. The ridge line stays clear against the sky.
- The mountains must not be brighter or more colourful than the sunlit ground in the middle distance.
- Same picture sizes, shader and draw calls. The ingredient responses still tint the ring as before.

**First, dawn reads as dusk** (the reviewer noted it too): make the horizon light paler and cooler and the shadows bluer, so that dawn and sunset cannot be confused. Settle this before the mountains, because their dawn colours depend on it; adjust the dawn targets above to match. The sun stays where it is.

**Order:** small drafts of all three tones first, in the real scene, next to today's picture, ahead / left / right / back. Show them to me and wait for my yes. Only then the full renders (about 12 minutes per tone). Keep today's six pictures in `Art/Work/` as the way back.

## 6.5 Other faults in the Mojave world

Compare with `Docs/review/2026-12-23/phase5_7_final/` and `test_video_small.mp4`.

1. **Magnolia burnt white** (midday): bud and open flower lose their petals in pure white. Lower the glow and the petal brightness until folds and shading show from the standing spot; keep the pulse noticeable. The brightest petal stays below 95 % of white.
2. **Naseberry green is too neon:** after both halves are picked up, the grass tufts turn bright lime while the shrubs behind stay dull. Use a natural spring green, less saturated, with some difference from plant to plant, and fade it out with distance. The change must still be noticed at once.
3. **Slab from behind and the side:** a flat grey block with a straight cut. The visitor can walk there. Give it broken, layered edges and the same sandstone, with the top and its measures unchanged.
4. **Middle distance:** some shrubs and trees look like flat, soft cards with a straight lower edge, and there is a visible step where the plants end and the distance picture begins. Set them into the ground, match colour and brightness on both sides, and thin the plants out over the last 30 m.
5. **Joshua trees:** trunks look smooth. Improve the bark texture and contrast only, no new models.
6. **Sound:** nobody has listened to it. Do not change it. Give me one list of all sounds with time stamps in the preview files, so that I can judge them.

**Stop:** before/after pictures in all three tones, ahead, left, right and back, plus the slab from behind.

## 6.6 Boutique

1. **Table and coasters** are almost pure white with a yellow cast, so edges disappear. Lower the light or the material until the table edge, coasters and labels are clear.
2. **Rings on the wall:** visible colour bands around the light. Smooth them with dithering or a baked gradient.
3. **Empty stand during the survey:** the perfume card disappears, but its wooden stand stays behind the panel as a blank board. Hide the stand and the empty bottle riser too, or keep the card.
4. **ENTER panel** overlaps the perfume card, and the bottle in the hand hides the card's text. Move the panel so that both can be read.

**Stop:** before/after pictures.

# Part C: finish

## 6.7 Final check

- Put in the Quest results: tune only the hand values, then repeat the spray gate. If it still fails, make the other hand the main instruction, as described in 6.1.
- If a tone is below 72 fps, cut far shrubs, then grass, then stones. Never the ghost flowers.
- Full EditMode and PlayMode tests, project scan, a filmed visit with sound, all four worlds opened once, two visits in a row without leftovers from the first.
- Update `STATUS_MojaveGhost.md`, `TestingChecklist.md`, `DataDictionary.md` and `AddYourPerfume.md` (what teammates must do so that their items can be moved).
- Build **APK 2** without the readout. List what is still open and what nobody has checked on a Quest.
