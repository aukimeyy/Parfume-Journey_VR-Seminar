# Mojave Ghost tryout: status

**Return reset, brighter cues, cap card (2026-12-21, branch `mojave-Interactions`, not pushed; shared, every world).**
(A) **Return:** the tone panel's back button (and the time limit) logs `world_end` as before (same CSV, no new session_start);
then every hand lets go (each non-socket selection cancelled: bottle, cap, strip, ingredients), the cap goes back on at once
(no click), the spray guard, nozzle dip, mist and the bottle's hover glow are reset, the strip is back on its stone (it unloads
with the world, not loaded again after the last return), and the bottle hangs still where the hand left it until the showroom is
in, then floats to its table spot (released again first if a hand took it during the dissolve, and once more if the float did
not end on the riser). Loading unchanged: the showroom comes in over the dissolving world, then the world unloads (both are
loaded during that ~2 s; never two worlds). A held bottle now writes a `release` row right after `world_end`
(DataDictionary). The survey still hides the bottle on return (PostSurveyPanel, unchanged), so the visitor does not see it
back on its spot. (B) **Magnolia bud:** glowColor (0.085, 0.082, 0.075) -> (0.34, 0.33, 0.30), plus a new shared hint
halo (Perfume/HintHalo: one quad facing the eye, additive, 20 cm, colour (0.9, 0.9, 0.82) from the profile's new
`haloColor`), breathing with the glow, off while the glow is off; still milky, 4 s breath, stops at the first pick-up (fades
with the bud). +1 draw call and 2 triangles only while it glows. (C) **Hint glow:** shared: the breath runs from 25% to full
(no longer fully dark); cedar (0.10, 0.065, 0.025) -> (0.30, 0.195, 0.075), naseberry halves (0.12, 0.085, 0.02) -> (0.36,
0.255, 0.06). (D) **Cap card:** "Remove the cap." (profile `capHintText`) above the held bottle while it is held in the world
with its cap on, each pick-up, until the cap is off (then the aim card) or the bottle is let go; not in the showroom. Not "...
and place the perfume on the table": the spray flow keeps the bottle in the hand. In all five world scenes (template, Mojave,
Perfume2-4). **No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated interactors, while the bottle, cap, strip and ingredients depend on real hand input; Ughurlu builds the APK and tests on the Quest. Checked: compile 0 errors; menus 3e, 5a and 5 twice, second runs unchanged; scan all checks passed;
Play mode (scripted stand-in hands, not a test): return with bottle, cap and strip held -> nothing held, cap on, strip at rest,
bottle home after the showroom came in, scenes Core + PerfumeRoom; card [RemoveCap] held cap on, [Aim] cap off, none let go.
Editor draw calls from the standing spot: dawn 63, holding the bottle with the card 64, midday with the bud halo 55. Stills
`Docs/review/2026-12-21/cues_*.png`. **Not checked on a Quest:** whether the bud and hint glows are clearly visible from the
standing spot, whether the card is readable and comes in time, whether the reset is complete (cap, strip, held objects) and
the return works with hand tracking. Values need tuning there. Headset item 3r.

**Magnolia petal split (2026-12-21, branch `mojave-Interactions`, not pushed; changes only the bloom of the "Magnolia, midday"
entry below).** The bloom now opens the flower petal by petal (IngredientBloom Mode **PetalSplit**, the default); the first
version (**Crossfade**) stays behind the same field to compare on the Quest: flip it on the magnolia's IngredientBloom in the
Inspector before building. New `Tools/Blender/build_magnolia_petals.py` splits the open magnolia into 9 petals
(`StillLife_Magnolia_Petal_1..9.fbx`, origin at each petal's base), the stamens and the centre (cone and stalk end), plus
`magnolia_petals.json`; no decimation (3094 triangles, as before), no new material or texture (recorded in
`Docs/art/manifests/blender-product.json`). The builder cuts the baked open flower into those pieces and fits each piece's closed
pose from the bud (turn and shift, checked on every vertex: within 0.000 mm). **Order over the 4 s:** outer ring (3 petals,
closed 77 deg), middle (66 deg), inner (54 deg); a petal starts every 0.24 s within a ring, rings 0.4 s apart, starts over the
first 55% (0 to 2.2 s), each turns about its base over 1.8 s, all end at 4 s; the stamens grow from the bud's size (x0.45) with
the inner ring; the cone does not move; the gold rises from 43% (inner ring). **Bud cue:** unchanged before the pick-up (milky
glow, 4 s breath, on the bud); at the first pick-up the bud dissolves away over 1 s while the outer petals start, and its glow
fades with it over that second (before: stopped at once; leaving the tone still stops it at once). The pieces have no milky glow.
At the end the pieces give way to the one open flower model (same vertices), so the open flower costs 1 draw call as before.
Bloom while held, finished on the tray if let go, no second bloom, card, effects, sounds, CSV: unchanged. Budget (Editor,
standing spot): closed 54 draw calls, opening 62-64 (SetPass 23-24), open 54-55; 138-141k triangles; no light, no particles.
The scan now counts a bloom's pieces once with its open flower (never shown together). **No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated interactors, while the magnolia's pick-up depends on real hand input; Ughurlu builds the APK and tests on the Quest. Checked: compile 0 errors;
the Blender script run twice (second run wrote nothing); menus 3e and 5a twice, second runs unchanged; scan all checks passed;
Play mode (scripted stand-in hand, not a test) and the new menu Tools > Perfume Tryout > Debug > Bloom Scrub (Play mode only).
Stills `Docs/review/2026-12-21/petals_*.png`. **Not checked on a Quest:** whether it reads as petals opening and is better than
the crossfade, whether the glow is noticed and its fade reads, whether any petal passes through another while turning. Values
need tuning there. Headset item 3q.

**Magnolia, midday (2026-12-21, branch `mojave-Interactions`, not pushed).** The magnolia on the midday tray now starts as a
closed bud (new models from `Tools/Blender/build_magnolia_bud.py`: stem, open flower, bud with the same vertices; the bud reuses
the open flower's baked colours). The bud glows pale milky white, breathing every 4 s, at midday until the first pick-up. A
closed hand takes it (a pinch does not); every pick-up of the bud or the open flower writes one `grab,Magnolia` row (value
empty). **Bloom** at the first pick-up: over 4 s the bud dissolves away while the open flower dissolves in through the same
noise (new `_BLOOM` variant of Perfume/Desert, only on `M_Mojave_Magnolia`), growing from 45% to full about its centre, with
gold at the dissolving edges and a faint gold light rising at the centre (shader emission, not a quad). Let go during the
bloom: it finishes on the tray. Open for the rest of the visit (flag in `PerfumeSession`); a second pick-up does not bloom or
sound. **Card** MAGNOLIA / Heart Note · Floral / "Magnolia brings a delicate, ..." (texts in the profile) while the open flower
is held at midday; while it still opens the card waits. **Effects** once the bloom ends, midday only, blended over 3 s: sun
(1, 0.97, 0.9) x1.08, ambient (1.03, 1.03, 1.06), fog unchanged; faint white mist (5 cm dots, alpha 0.22, 5/s, 5 s, about 25
alive in the shared 30-mote system) drifting out from the flower; a soft pad loop (volume 0.12, follows the blend). Leaving
midday: all fade out in 1 s and **do not return** for the visit (new `endsWhenToneLeft`); back at midday the flower is open
with no effects. If midday is left before the bloom ends, the effects never show. **Sounds** (new, generated, other wavs
byte-identical): Magnolia_Breath 0.9 s at volume 0.2 and Magnolia_Bloom 4.2 s at 0.25 at the first pick-up; Magnolia_Pad loop
at 0.12. Budget (Editor, eye view): bud 54 draw calls / 138.3k triangles; open with effects 55 / 138.3k; held with card 61 /
140.8k; back at midday 54 / 138.3k; no new light; particles in the world unchanged at most 680 (< 800; the mist shares the existing 30-mote system). **No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated interactors, while the magnolia's pick-up depends on real hand input; Ughurlu builds the APK and tests on the Quest. Checked: compile 0 errors;
shader 0 errors; menus 3e and 5a twice, second runs unchanged; scan all checks passed; in Play mode (scripted stand-in hand, not a
test) states read out and CSV rows seen (two pick-ups, two `grab,Magnolia,` rows). Stills `Docs/review/2026-12-21/magnolia_*.png`.
**Not checked on a Quest:** whether the bloom reads as petals opening, whether the bud's glow is noticed from the standing
spot, whether the sounds are pleasant, whether the card is readable. All values need tuning there. Headset item 3p.

**Naseberry look-around card (2026-12-21, branch `mojave-Interactions`, not pushed; adds to the "two halves" entry below,
which is unchanged).** Once both halves have been picked up and the response starts, a card asks the visitor to look around:
"Look around. The whole desert has grown brighter and more cheerful, just as naseberry lifts the fragrance with its fresh,
sweet vitality." Body only, the same card component (`IngredientCard`, new follow-up kind), text from the profile
(`followUpBody`). It appears 2.5 s after the response starts; while a half is still held it waits for the hand to be empty,
at the latest 10 s after the start; it fades in and out (0.5 s) and hides itself after 7 s. Once per visit (flag in
`PerfumeSession`, new for each visitor). Leaving dawn hides it for good; if dawn is left before it appears it is given up.
Back at dawn: the response returns, the card does not. No sound, no log line. Place: fixed (like the spray hint card, not
following the head) at (-0.05, 1.47, 0.95), facing the eyes at 1.6 m, above the bottle and the tray, 42 x 11 cm, 12-14 pt
(30 x 8 cm read too small in the first still). Budget: with the card and a held half's card in view +5 draw calls (Editor,
ahead: 46 vs 41), +1.3k triangles; no light, no particles. **No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated interactors, while the halves and the card's timing depend on real hand input; Ughurlu builds the APK and tests on the Quest. Checked: compile 0 errors; menus 3e and 5a twice,
second runs unchanged; scan all checks passed (a new check for follow-up cards; the held-card check now skips them). In Play
mode (scripted stand-in hand, not a test), two runs: B let go 6.8 s after the start, card appeared then and hid 7 s later; B
held on, card appeared at about 10 s while held. Midday: no response, no card; back at dawn: response, no card, sound count
1. Stills `Docs/review/2026-12-21/look_*.png`. **Not checked on a Quest:** whether the second half is found after the first
is let go, whether the response is noticed from the standing spot, whether the card is readable and comes at the right
moment, whether the sound is pleasant, whether each half's glow reads. All values need tuning there. Headset item 3o.

**Naseberry, two halves (2026-12-21, branch `mojave-Interactions`, not pushed; replaces the naseberry entry below where they
differ).** The two halves on the dawn tray (Naseberry A and B) are pieces of one ingredient (`m_PartCount` 2). Each half has
its own closed-hand grab (a pinch does not take it), its own card (NASEBERRY / Top Note · Fruity, shown while that half is held
at dawn) and its own glow (warm gold, every 2 s, at dawn until that half is picked up; picking up one half leaves the other
glowing). The visit record (`PerfumeSession`, new for each visitor with Core) counts each half once; "Naseberry" counts as
picked up, and the response starts, only when both halves have been. One half alone: no response, no sound. Every pick-up of
either half writes one `grab,Naseberry` row (value empty). **Response (dawn only, over 2 s):** the six plants within **7.8 m**
(creosote 6.39 and 7.43 m, galleta 6.79, 7.34, 7.72 m, yucca 6.87 m; next plant 9.0 m) gain saturation (x1.8) and a green-gold
tint (0.9, 1.45, 0.6): vivid green, dry grass towards green-gold; sun warmer gold (1, 0.9, 0.72, x1.15); ambient blue only
x1.2; sky (1.06, 1.03, 0.97); fog unchanged; gold motes (7 cm, 6/s, 4 s, about 24 alive, shared 30-mote system) rise among
those plants; one new sound "Naseberry_Bloom" (three rising bell notes E5, G#5, B5 and a shimmer, 1.4 s, volume 0.45) from the
second half. Leaving dawn: back to normal in 1 s (motes too); back at dawn: shown again without the sound, record unchanged.
Budget: no new light or object; +2 draw calls at dawn (the halves, from before), triangles unchanged; Editor eye view turned
left at dawn with the response 22 draw calls, 89k triangles; tray view 30, 124k; particles in the world at most 680 (< 800).
**No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated
interactors, while the halves need real hand input; Ughurlu builds the APK and tests on the Quest. Checked: compile 0 errors;
shader 0 errors; menus 3e and 5a twice, second runs unchanged; scan all checks passed; ten Editor stills with the state read
out (`Docs/review/2026-12-21/halves_*.png`). Seen: the glow is still very faint in the stills; the motes are small dots from
the standing spot. **Not checked on a Quest:** whether the second half is found after the first is let go, whether the
response is noticed from the standing spot, whether the sound is pleasant, whether each half's glow reads. All values need
tuning there. Headset item 3n (replaces 3m).

**Naseberry, top tone only (2026-12-21, branch `mojave-Interactions`, not pushed).** Both naseberry halves on the dawn tray
are their own objects (Naseberry A and B, cut out of the dawn still life like the cedar); either one is the naseberry. Before
the first pick-up both pulse a warm gold at dawn (0.12, 0.085, 0.02, every 2 s); the glow stops at the first pick-up and does
not return. A closed hand picks a half up, a pinch does not; Default interaction layer, no socket takes it; each pick-up writes
one `grab,Naseberry` row, the visit records the first. Card while held at dawn: NASEBERRY / Top Note · Fruity / the team's
sentence. **Response, dawn only:** over 2 s the six plants whose foot lies within **7.8 m** of the standing spot (creosote
6.39 and 7.43 m, galleta 6.79, 7.34, 7.72 m, yucca 6.87 m; the next plant is 9.0 m away) turn a lively, slightly warm
yellow-green (tint 0.8/1.8/0.5 at 85%: the first value, 0.85/1.2/0.68 at 60%, hardly showed in the stills); the sun turns a
warmer gold (1, 0.94, 0.82, x1.08), the ambient light gains blue only (1, 1, 1.1), the sky photo brightens and warms a touch
(1.04, 1.02, 0.98), the fog stays; soft gold motes rise round the fruit (3/s, 3 s, in the shared 30-mote system); one soft
chime (0.9 s, volume 0.25). Leaving dawn ends it in 1 s (plants, light, motes); back at dawn it returns without the chime,
the record unchanged. How: each plant's foot is written to UV3 of the four combined plant meshes and Perfume/Vegetation tints a
whole plant whose foot is within the radius (global shader values): no new object, material or light; +2 draw calls at dawn
(the two halves); triangles unchanged; particles in the world at most 680 (< 800). The cedar is unchanged.
**No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated interactors, while this feature depends on real hand input, so Ughurlu builds the APK and tests it on the Quest with real hands. Checked: compile 0 errors; shader check 0 errors; menus 3e and 5a twice, second run unchanged; scan all
checks passed; the six feet within 7.8 m read from the meshes; eight Editor stills. Seen: the hint glow is very faint in the
stills (same strength as the cedar's). **Not checked on a Quest:** whether the revival is visible from the standing spot,
how the warmer light reads, whether the chime is pleasant, whether the glow is noticed; all values need tuning there.
Headset item 3m.

**Spray flow, revised (2026-12-21, branch `mojave-Interactions`, not pushed). Replaces the "new order" entry below: the
strip no longer flies.** The visitor holds the bottle in a closed hand and pinches the cap off. **Card 1** ("Aim the bottle at
the strip and press the top with your free hand's index finger.") follows the bottle while it is held with the cap off and
the strip is not yet damp; it hides when the strip is damp, the cap goes back on, the bottle is let go, or the world ends.
The strip **stays on its stone**. The free hand's index presses the top (or the nozzle with the cap off); the bottle hand's
index and thumb cannot spray (thumb press still off, code and menus 6e/6f kept, readout off). Guard unchanged (0.5 s after a
grab or release, 0.6 s cooldown, about 6 mm press, `sprayRequiresCapOff` false). **Hit:** a point of the strip within
**0.2 m of the nozzle** and within **25°** of the mist's direction (10° up, away from the visitor; the puff uses the same
direction). The visitor must bring the nozzle within about 20 cm of the strip (strip on its stone at about 1.0 m height,
about 72 cm from the start), label towards themselves, nozzle about at the strip's middle height. **Card 2** ("Pick up the
damp test strip.") stands above the strip once it is damp and not held, until its first pick-up (then not again this visit)
or the world end. Both cards: same in all four worlds, no sound, no log. The bottle's Strip Aim stays in the prefab, unused.
**No EditMode or PlayMode tests were run and no APK was built, as Ughurlu asked:** the automated tests drive simulated
interactors, while this flow depends on real hand input, so Ughurlu builds the APK and tests on the Quest with their own hands.
Checked: compile without errors; menus 5 and 6e run twice, second run unchanged; three Editor stills. Seen in the stills:
card 1 floats over the strip while aiming and partly hides it; card 2 overlaps the cedar tray behind the strip. **Not checked
on a Quest:** whether the nozzle can be brought within range of the stone with real hands, whether the free hand's index
press is comfortable, whether the mist reads well, whether the cards are readable. The hit range and angle may need to grow
after the device test. Headset item 3l.

**Spray flow, new order (2026-12-21, branch `mojave-Interactions`, not pushed).** Ughurlu changed the flow: the thumb no
longer sprays; the **free hand's index finger** presses the top (or the nozzle with the cap off), as in the first version.
(1) **Strip flight:** when the cap comes off, a strip resting on its stone flies in about 1 s (smooth ease) to the bottle's
**aim point**, 12 cm out from the hole away from the visitor and 2 cm lower (about 9.5° below level), and waits there,
following the bottle, until a hand takes it. A strip already in a hand does not fly; a grab mid-flight stops it. Cap back on
(before or after a spray) sends it home; the bottle put down sends it home after 1 s. After a spray it stays at the aim
point until grabbed. This decides part of the strip's timing (it now moves at cap removal). (2) **Hit:** a puff counts when a
point of the strip is within 0.2 m of the aim point and within 25° of the mist's direction (10° up, away from the visitor;
the aim point is 19.5° from it). (3) **Card**, same in all four worlds: "Press the top with your free hand's index finger to
spray on the strip." Shown in the world while the bottle is held, cap off, strip at or flying to the aim point; hidden on a
spray (until the next cap removal), cap on, bottle let go, world end. (4) **Thumb press off** (builder 6e disables both
`ThumbPress` components; code, objects and menu 6e/6f kept; readout off). Unchanged: spray guard (0.5 s after grab/release,
0.6 s cooldown, about 6 mm press, bottle hand's index never sprays), cap rules, smell moment, damp strip, cedar, tone panel,
closed-hand grab. **APK not built** (Ughurlu builds it, steps in the report). **Not checked on a Quest:** reaching the aim
point with the free hand, the index press, how the flight feels, the card's readability, whether the 10° mist reads well; the
aim point and flight numbers need tuning there. Headset item 3k.

**Thumb press, third version, and a thumb readout (2026-12-21, branch `mojave-Interactions`, not pushed).** On the Quest the
second version still never sprayed. Ughurlu's screenshot shows why: the bottle sits where the fingers first touched it, in
front of the curled fingers, and the thumb stands up beside it, about 5 to 6 cm from the top (estimated from the picture),
outside the 3.5 cm cylinder. With hand tracking there is no real bottle to put the thumb on, so its position cannot be
predicted. The thumb now only has to make the pressing movement: its tip **within 8 cm of the middle of the top** and **not
below half the top's height** (in the bottle's space, so the fingers round the base do not count), pushing down along the
bottle's axis 6 mm within 0.4 s. Everything else as in the second version. Risk: more chance of an unintended puff while
adjusting the grip (still needs a quick 6 mm push, not within 0.5 s of the grab). **Thumb readout** (tuning aid, never for
participants): with it on, a small yellow line above the held bottle shows per hand: distance of the thumb tip from the top,
in or out of the zone, deepest push of the last 2 s, pushes/puffs. It is off in the committed Core scene; menu **6f** switches
it. Two APKs: `Builds/PerfumeTryout.apk` (readout off) and `Builds/PerfumeTryout_ThumbReadout.apk` (readout on, for the
friend's test only). Builder 6e twice: Core byte-identical. **Not checked on a Quest:** whether it now sprays, whether
unintended puffs happen, and the actual thumb distances (that is what the readout APK is for).

**Thumb press, second version, and the nozzle's hole turned (2026-12-21, branch `mojave-Interactions`, not pushed).** Found on
the Quest by Ughurlu: the thumb could not reach the top, and the hole on the nozzle pointed the other way from the mist.
(1) The hole was modelled on the label side, facing the visitor, while the mist went away from the visitor. The bottle builder
(menu 4) now turns the hole half round the nozzle to the far side; the mist leaves 2 mm outside it, away from the visitor,
**10° above level** (was 35°, which did not match a level hole). Strip aim point unchanged. (2) The bottle is squat (about 6 cm
wide and tall) and the press pad on top is 2.6 cm across; a thumb of a hand closed round the body could not poke into it from
above, and a thumb bent over the top did not count as "straight". The thumb no longer pokes: `ThumbPress` sprays when the
thumb tip of the hand holding the bottle is **near the top** (in the bottle's own space: within 3.5 cm of the axis, from 2.5 cm
below the top to 4 cm above it, so over the shoulder beside the nozzle counts) and **pushes down 6 mm within 0.4 s**; after a
push the thumb must come up 3 mm before the next one counts. The "thumb straight" condition is gone. Kept: only the hand
holding the bottle, not while it pinches, not within 0.5 s of a grab or release, at most once per 0.6 s; the holding hand's
index still cannot press the pad; the other hand's index presses as before. The nozzle dips on a thumb press as on a finger
press. Zone sizes are fields on `Thumb Press` (Core) to tune after the Quest test. Builders: menu 4 twice (prefabs
byte-identical), 6e twice (Core byte-identical; against before only the two thumb pokes removed). Not changed: card, grip anchor,
strip, cap. **Not checked on a Quest:** where real thumbs end up (the zone is an estimate), whether a natural thumb push is
6 mm in 0.4 s, whether adjusting the grip sprays by mistake, how the turned hole and the flatter mist look.

**Held bottle no longer moves with the thumb (2026-12-21, branch `mojave-Interactions`, not pushed).** Found on the Quest by
Ughurlu: with the bottle in the closed hand and the cap off, pressing the top with the thumb moved the bottle with the thumb, so
it never sprayed. Cause: the hand rig (XRI Hands sample) holds things by its `Pinch Grab Pose`, the middle of the thumb and
index tips, so the thumb dragged the bottle along (by about half its own movement). Fix: each hand now holds things by a
`Grip Anchor` (`GripAnchor`; the attach controller of the hand's Near-Far interactor follows it). It copies the pinch pose,
so pinching, reaching and picking up are as before, until the hand picks up a closed-hand object (bottle, cedar); from then
until it lets go it keeps its place on the palm (XR Hands Palm joint), so the thumb and fingers no longer move what the hand
holds. No jump at the pick-up (it starts where the pinch pose was). Pinch holds (cap, test paper) unchanged. If the palm is
lost, the point stays where the palm was last seen. Builder: menu 6d (and 6a); twice: Core byte-identical; against before
only the two anchors and the follow target. Tests: `GripAnchorTests` (EditMode, 3), `GripAnchorPlayTests` (PlayMode, 4; the
old way, held by the pinch pose, the lifted bottle moves more than 8 mm with a 12 mm thumb push; with the anchor, less than
1 mm). The earlier thumb tests had missed this because their stand-in hand had no pinch pose. **Not checked on a Quest:**
that the bottle now stays still under the thumb, whether holding by the palm feels as natural as before (turning the bottle
with the fingers no longer turns it), whether the thumb reaches the top.

**Minimal spray fix (2026-12-21, branch `mojave-Interactions`, not pushed).** Three changes. (1) The mist leaves the nozzle
about 35° above level, **away from the visitor** (the label side faces the visitor, the mist goes the other way, +Z on the
table), so it no longer flies at the face; the puff in the world uses the same direction. (2) Whether the strip is hit is no
longer judged along the mist: each bottle has a `Strip Aim` point 12 cm out on the mist's side and 3 cm below the nozzle; a
strip counts if one of its points is within 0.2 m of that point and within 25° of the nozzle-to-aim direction
(`SprayHit.HitsAround`). A strip on the face side never counts. (3) **Thumb press while held:** each tracked hand in Core has a
`Thumb Press` object (`ThumbPress` + its own poke interactor, sized like the index poke) that follows the XR Hands thumb tip.
The poke is on only while that hand holds a bottle, the thumb is straight (full curl 0.45 or less) and the hand does not
pinch; it presses through the same press target as an index: downward push of about 6 mm, not within 0.5 s of a grab or
release, at most once per 0.6 s. The holding hand's index still cannot press; the other hand's index still sprays the resting
bottle. (4) **Spray card** on every world rig: "Press the top with your thumb to spray on the strip." (16 × 5 cm, same board and
Jost as the cedar card), above the bottle facing the head, shown only while the bottle and the strip are in different hands;
hidden after a spray until either is let go and taken again, when either is let go, and outside the world. No sound, no log,
nothing to touch. Builders: menu 4 (bottle prefabs, twice byte-identical), new menu 6e (and 6a) for the thumb (Core twice
byte-identical; only the two new objects), menu 5 for the card (five world scenes identical between runs; only the card is
new). Not changed: strip position, tone order and panel, cedar response, glow and card, cap pinch and fall-off, smell moment,
damp strip. Tests: EditMode 128 of 128; PlayMode 98 of 99 (only the older gaze test fails, as before). Stills: `Docs/review/2026-12-21/spray_mist_side.png`,
`spray_card_bottle_and_strip.png`, `spray_card_hidden_after_spray.png`. APK: `Builds/` (not installed). **Not checked:** the
thumb press with real hands on a Quest (whether the thumb tip lands on the top while the hand is closed round the bottle, and
whether the curl threshold 0.45 fits real thumbs); whether the mist direction feels right; how the card reads in the headset.

**Cedar card (2026-12-21, branch `mojave-Interactions`, not pushed).** While a closed hand holds the cedar at sunset, a
small card shows beside it: CEDARWOOD / Base Note · Woody / "Cedarwood adds dry, warm woody depth to Mojave Ghost, balancing its
delicate floral notes and creating a lasting impression of the desert's quiet warmth." It shows on every pick-up (the response
and sound still only on the first), fades in and out in 0.25 s, and hides when the hand lets go; never while the cedar rests,
never in other tones, never with a pinch. It follows the branch, 12 cm above it and 3 cm towards the head, upright and turned to
face the head, smoothed against hand-tracking jitter (0.08 s), so the visitor can read it while watching the world warm (as
Ughurlu asked, instead of a fixed card by the tray). Card 16 × 10.5 cm, dark board at 62 % opacity, Jost: title 11 mm,
subtitle 6.5 mm, body 7 mm, sized for the 0.4 to 0.6 m a held branch is from the eyes. No sound, light, particles, log line,
raycaster or collider. Text: `IngredientResponse.cardTitle/cardSubtitle/cardBody` on the profile (menu 3e), read when first
shown. Code: `IngredientCard`; builder `AddIngredientCard` in `PerfumeSetup.Cedar.cs` (5a), scan check. Cost, wide sunset view
with the card in view: +2 draw calls, +2 SetPass, about 310 triangles; hidden: nothing (canvas off). Also fixed: the hint
glow took `Renderer.material`, against the scan's rule (scan not run in step 3); it now copies its material once in Awake
(same glow); scan 0 failures. Since commit `5f4bfb6` (Ughurlu) the cedar's response is **warm and dry**, no longer cool:
golden sun ×1.1, warmer shadows, amber sky and fog, fog a little closer (heat haze), amber motes, amber glow, a soft wooden
note. Tests: EditMode 109 of 109; PlayMode 89 of 90, the one failure `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`
is older (showroom, head reset by the tracked pose driver). Stills: `Docs/review/2026-12-21/cedar_card_*.png`. **Not checked:**
how the card reads on a Quest, its size and height for a standing visitor holding the branch, whether the fade and the
following feel right, whether the card helps the visitor understand the scent.

**Cedar response made stronger after the first Quest test (2026-12-21, branch `mojave-Interactions`, not pushed).** On the
Quest the glow, sound and grab worked, but the colour change was hard to see. The sky photo, most of the view, did not change at
all, so `PerfumeSkyPhoto` now has a `_Tint` (white by default: other worlds and tones unchanged) and the response a `skyTint`.
Cedar values are two to three times stronger: sun ×(.82, .95, 1.15), ambient ×(.72, .80, .95), sky ×(.86, .95, 1.10), fog
×(.85, .95, 1.12) and 1.5 times as far. Stills: `Docs/review/2026-12-21/cedar_response_v2_compare.png` (left before, right
after: sunset wide, sunset close, dawn). Same draw calls and triangles. Tests: EditMode 100 of 100, PlayMode 86 of 86. To tune:
change `MojaveResponses()` in `PerfumeSetup.Profiles.cs`, run menu 3e. **Not checked on the Quest yet.**
Also found on the Quest: going close to the rock with the bottle (about 1.7 m from the start spot) showed the real room. That
is the Quest's boundary (Guardian) passthrough, not the app (the app has no passthrough; its background is opaque). Set up a
room-scale boundary of at least 2.5 × 2.5 m with the start spot in the middle. Whether the rock should be closer to the start
spot is a study-design question for the team (it would change all four worlds).

**Base notes step 3: the cedar's response and hint glow (2026-12-20, branch `mojave-Interactions`, not pushed).** The first
time in a visit that a closed hand picks up the cedar, the world answers and keeps the answer for the rest of the visit, over
every tone: over 2 s the sun cools a little (sunset sun (1, .62, .28) becomes (.93, .61, .30)), the ambient light, which is
all that lights the shadows, gets darker and cooler (×(.86, .90, .97): more contrast), the fog moves 20 % further out and
cools; a few fine pale motes rise round the branch (3 a second for 8 s, at most 30 alive, in a new shared `Ingredient Motes`
system on every world's rig); and one clean tone sounds from the branch (`Cedar_Tone.wav`, 1.2 s, E6 with a fifth, volume
0.35, made by `Tools/generate_perfume_audio.py`; every other sound file is byte-identical). A second pick-up does nothing. The
smell moment's swell still runs, on top of the response. Before the first pick-up, while sunset shows, the cedar glows: a slow
cool pale-white pulse (2 s) on its own material `M_Mojave_Cedar` (same look as before with the glow off: largest pixel
difference 2 of 255). It stops at the first pick-up and never returns in that visit; leaving sunset before a pick-up turns it
off, returning turns it on. The agreed peak (0.16, 0.18, 0.18) washed the dark branch grey in the still, so it is halved to
(0.07, 0.08, 0.08). Not logged. Data: `PerfumeProfile.ingredientResponses` (one entry per ingredient, they stack), Mojave values
in `PerfumeSetup.Profiles.cs`, written by the new menu 3e (only that field). Code: `IngredientResponses` (rules), `WorldRig`
(applies them between the tone and the swell, emits the motes, starts the sound), `BaseIngredient` (glow, sound source).
Cost, wide sunset view in the Editor: before the pick-up 32 draw calls, 21 SetPass, 123,883 triangles, the same with the old
shared material; after it 33, 22 and 123,931 (the 24 motes); still one light. Builders: 5 twice gave the same five scenes;
against before, only the motes system, the cedar's sound source and material. Tests: EditMode 99 of 99; PlayMode 85 of 86, the
one failure `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle` is older and has nothing to do with this step: it runs in
the showroom, and the head's tracked pose driver puts the head back to (0, 1.36, 0) before the gaze sample, so the ray hits the
wall (now fails every run in this Editor; the test needs to stop that driver). Stills: `Docs/review/2026-12-20/cedar_hint_*.png`,
`cedar_response_*.png`. **Not checked:** how it looks and feels on a Quest; whether the glow is noticed and how strong it should
be; whether the tone is pleasant (nobody has listened to it); whether "cool and sharp" reads that way in a headset. No APK built.

**Base notes step 2: the cedar can be picked up (2026-12-20, branch `mojave-Interactions`, not pushed).** The cedar branch of
the sunset still life is now its own object, `Cedar`, in Spawn Base of the Mojave world. The builder (5a) cuts it out of the
sunset still-life mesh after the light is baked, so it looks and sits as before (a close still before and after differs in 2
of 921,600 pixels: `Docs/review/2026-12-20/cedar_split_before.png`, `cedar_split_after.png`). A closed hand picks it up, a
pinch does not (`ClosedHandGrip`, as the bottle). It can be taken only while the base tone shows, since it is only visible then;
if the tone changes while it is held, the hand lets go. Held, it follows the hand; let go, it waits 0.6 s and floats back to its
place in 0.8 s (with the bottle's small lift). It is on the Default interaction layer only, which the hands reach and no socket
takes (the user asked for the bottle's layer; the sockets on the table and rock accept that layer, so it was left out, as agreed).
`PerfumeSession.PickedIngredients` records, for this visit only, what was picked up; a second pick-up adds nothing. The session
file has a `grab,Cedar,` line (no value) for every pick-up; no new event, but the data dictionary's `grab` row now says its
object can be an ingredient. New runtime component `BaseIngredient` (values in the Inspector on `Cedar`). The scan checks the
cedar in every world. 5a run twice: the same scene object by object, the meshes byte for byte. Not done (later steps): the
cedar's response (light, fog, sound, particles), vetiver and musk. Tests: EditMode 83 of 83; PlayMode 80 of 81, the one
failure `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle` is older and comes and goes. **Not tried with real hands or on a
Quest**; the cedar's exact place in the headset's view is not checked. No APK built.

**No floating motes in the Mojave air (2026-12-20, branch `mojave-Interactions`, not pushed).** The dawn, midday and sunset
tones no longer fill the air with motes: their particle rate in `MojaveTones()` (`PerfumeSetup.Profiles.cs`) is 0 (was 5.5,
15 and 11 per second), written to `MojaveGhost.asset` with menu 3c (the asset changed in those three lines only). The two
world particle systems stay, and so do the presets: a spray still puffs 40 motes of the current tone (same colour, opacity,
size, life and drift), and the smell moment (`WorldRig.Swell`, from the test paper) still raises 40 motes at the strip. Puff
and smell motes may cross the line from the eyes to the bottle on the rock for 4 s, then they end. Other worlds unchanged.
The world scene did not change: the rate lives in the profile. Menu 5a rebuilt it twice; compared object by object (5a gives
every object new file ids, so the file never matches byte for byte) both runs equal the committed scene, so no scene commit.
This brings World Particles A/B back on in the saved scene (the local change that switched them off is gone, as agreed).
Tests: EditMode 81 of 81; PlayMode 77 of 78, the one failure `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle` is older
(it passed in the run just before this step: it fails now and then). Also fixed a timing flaw in my own cap test (it let go of
the cap before XRI had moved it to the hand). Stills: `Docs/review/2026-12-20/motes_before_*.png`, `motes_after_*.png`, the
`_zoom` crops, and `motes_after_dawn_spray_puff*.png`. At 1280 x 720 the old motes were hard to see (sunset motes are 6.5 mm);
particle counts in Play mode are the clearer proof: before 84 (dawn) and 138 (sunset) alive, after 0, and 40 after a spray.
**Not seen on a Quest.** The cedar step (base notes step 2) is still waiting: explained, not started.

**Detachable cap (2026-12-20, branch `mojave-Interactions`, not pushed).** The cap no longer floats back by itself. Pinched off
(bottle held) and let go, it becomes a normal physical object where the hand left it: it falls onto the table, rock or ground
and stays there. A pinch picks it up again from anywhere, bottle held or not. It snaps back on only when let go within 2 cm of
the nozzle **and** upright (axis within 25°); then it is kinematic and rides on the bottle again. Safety exception: a loose cap
more than 0.4 m below the surface the bottle stands on (its table riser, or the rock while the world shows), or more than
1.5 m from the bottle's seat, waits 1.5 s and floats back. All four values are fields with tooltips on `PerfumeCap`
(`m_SnapDistance`, `m_SnapAngle`, `m_FallBelow`, `m_MaxDistance`). The cap still never collides with its own bottle. Physics:
0.03 kg, continuous speculative collision, interpolation only while loose (an interpolated kinematic child lagged behind the
moving bottle). The scan checks the seated state; the loose state is covered by PlayMode tests. **Gaze changed:** the cap counts
as the bottle only while it is on (`Docs/DataDictionary.md`). Not changed: the bottle's fist grab, spraying (`PressToSpray`,
`SprayGuard`), `sprayRequiresCapOff = false`. Tests: EditMode 79 of 79; PlayMode 73 of 75, the same 2 older failures as below.
Found: `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle` fails because the camera's tracked pose driver (fed by the
Editor's simulated headset) puts the head back every frame, so the test's head pose never holds; the new cap gaze test turns the
driver off for its duration. Stills: `Docs/review/2026-12-20/cap_lies_on_table.png`, `cap_back_on_bottle_after_falling_off.png`.
APK built (not installed by the AI). **Not tried with real hands or on a Quest.** Known edge: with the cap on the table, carrying the
bottle more than 1.5 m away makes the cap float back to the bottle in the hand; a cap released tipped right at the nozzle falls
through the bottle (they never collide) onto the table.

**Base notes step 1: closed-hand grab (2026-12-20, branch `mojave-Interactions`, not pushed).** From
`Docs/BaseNotes_CedarPilot_Design.md`. With tracked hands the bottle is now picked up by closing the hand (a fist), not a
pinch, and let go when the hand opens; the cap, the test paper and everything else still take a pinch; controllers are
unchanged. How: `FistDetector` (finger curl: index bent, and two of middle, ring, little), `HandGripInput` (the hand's select
input: fist when it points at a `ClosedHandGrip` object, else the old pinch reader), `ClosedHandGrip` (on the bottle prefabs;
the cedar gets it in step 2). Builders: menu **6d Closed-Hand Grab** (also part of 6a), bottle prefabs from menu 4.
Checked in the Editor with the XRI Interaction Simulator's hand poses in the real Core: Pinch, Poke, Grab and Open do not take the
bottle, Fist does, opening lets go (`Docs/review/2026-12-20/closed_hand_grab_*.png`). The check found that a poke counted as a
fist, which would have grabbed the bottle while spraying; fixed by also requiring the index finger. Tests: EditMode 70 of 70;
PlayMode 67 of 69: the 2 failures also fail without these commits (see "Open" below). **Not tried with real hands or on a Quest.**
Open: (1) curl values are first guesses (close 0.6, index 0.5); the simulator's loose "Grab" (all fingers 0.4) does not count,
so a gentle wrap around the glass may not pick the bottle up: tune on the Quest (Inspector of `HandGripInput` on each hand's
Near-Far Interactor). (2) Found, not fixed: the hand affordances of the sample rig colour material index 1, but the hands have
one material (`M_Hand`), so every hover or grab with hands logs `IndexOutOfRangeException` each frame (XRI
`MaterialHelperBase.cs:99`); this is older than this step. (3) Two PlayMode tests fail in the Editor today, with or without this
step: `QuickWinTests.Motes_StayOffTheLineFromTheEyesToTheBottle` (World Particles A and B are switched off in the
saved world scene, a local change from 16:31 that is not committed) and `SessionFlowTests.Gaze_IsOneWhenTheHeadPointsAtTheBottle`
(cause not found). Next: step 2, split the cedar out of the still life and give it `ClosedHandGrip`.

**Kripa's panels merged (2026-12-20).** Branch `questionnaire-panels` is merged into `ughurlu/mojave-steps`. Kripa's ID panel
replaces ours (no world code and no consent tick any more: consent is in the Qualtrics pre-survey), and Kripa's post-survey replaces
the end panel. Adapted: both live in Core, the survey opens in the boutique after Back or
when the 4 minutes are up (both end the visit; nobody can go into the desert a second time), answers go into our one
file per visit (`StudyLog` is gone), and "press the trigger" became "touch or pinch" because participants use their hands.
**A build must have exactly one world ticked In Build**, because nobody chooses a world in the headset any more; with two, the start
panel refuses to start. How to pick the world once a second one is ready is still to be decided. Pictures:
`Docs/review/2026-12-20/survey_in_boutique/`. Tests: EditMode 71 of 71; PlayMode 63 passed, 0 failed, 10 skipped on purpose; scan passed.
Not tried on a Quest.

**Phase 4, waves 1 and 2, handoff (2026-12-19).** New land, plants, stones, bottle with moving perfume, still life, light per
tone, glow transition, tone panel, hidden empty slots. In simple words: `Docs/WhatWeChanged.md`. Numbers: `Docs/perf/phase4.md`.
Pictures: `Docs/review/2026-12-19/phase4/wave2_final/`. Agents and their rules: `.claude/agents/`, `Docs/art/`. **Nothing of Phase 4
has run on a Quest.** Next is wave 3, freezing for the dry run: `Docs/prompts/phase-4-wave3-handoff.md`. Its art review stopped
after round 2 because of the usage limit, so the round-2 fixes have had no third review.
Open: start panel in a grey void, simple showroom light, sounds, per-tone look on the headset, the lab bottle's real size, the unused
Phase 2 desert code and files. Sections further down that describe the Phase 2 desert (W rows) are out of date.

**Phase 3, handoff (2026-12-18).** Hands, spray and the smell moment, committed locally on `ughurlu/mojave-steps` (not
pushed): 3a grip (the bottle is held where the fingers touch the glass, the hand fades while holding, a 2 s hold when
tracking drops), 3b press to spray (a fingertip of the other hand presses the top), 3c the test paper and the smell
moment (`key_moment,test_paper` in the session file), 3d the same shared parts in all four worlds (menu 5d and a test).
Pictures: `Docs/review/2026-12-18/phase3/`. Numbers: `Docs/perf/phase3.md`. **Nothing of Phase 3 has run on a Quest or
with real hands**: the tests use stand-in interactors that are moved by code. 3e (flowers where the spray lands) was left
out, as agreed. Found and not fixed: the template's return-rock blob shadow is placed at the standing spot (0, 0), not under
the rock (`Shadow()` takes a world position, the call passes a local one); at sunset the vetiver roots overlap the strip as
seen from the standing spot. Phase 4 (polish) is next, and starts with the agent files and a plan, then waits for a go.

**Phase 2, handoff (2026-12-18).** The new rocky Mojave is built and committed locally on `ughurlu/mojave-steps` (not
pushed). In order: bottle glass fix; blockout with baked light for three tones; photographed skies; Poly Haven rocks, stone
slab and textured ground; Joshua trees, creosote and junipers from NPS photos; still life from the ingredient models with the
brief's notes; wind. Pictures: `Docs/review/2026-12-18/phase2/final/` (blockout pictures in `.../blockout/`). Numbers:
`Docs/perf/phase2.md`. **Nothing of Phase 2 has run on a Quest.** Not done from the brief: yucca, cholla, barrel cacti and
the flowers are still simple shapes (the yucca photos could not be keyed cleanly), no light-ray cards (optional), no extra
ghost flowers (first in the cut order). Phase 3 needs its own go.

**Handoff, 2026-12-17.** Branch `ughurlu/mojave-steps` (local, not pushed), on top of the group baseline on `main`. Phase 0
(baseline) and Phase 1 (one world at a time, start panel, session file) are done; everything below was checked in the Editor
only. **Nothing from Phase 1 has run on a Quest yet.** Next: the headset checklist below, then Phase 2 (environment, assets,
bottle look).

Byredo Mojave Ghost is reproduced as an academic study stimulus only. **Tools > Perfume Tryout > Build All (3-6)** rebuilds
everything, including shared files; teammates use **6 Build Entrance** instead (see `Docs/AddYourPerfume.md`).

## What a visit looks like

0. The app starts on the start panel in an empty grey space. The participant (or the experimenter) types the ID from the
   pre-survey, presses OK, checks it and presses **YES, START**. The visit leads to the one world that is in the build, Mojave
   Ghost (code 2).
1. The boutique fades in: warm off-white walls and a long white table 0.85 m ahead. Mojave Ghost is on the left, on a clear
   riser, with four ingredients on stone coasters and a spec card. Three empty bottles (Perfume 2–4) wait for the rest of
   the group. Only the bottle of the assigned world can be picked up; the others are for display.
2. Meanwhile the desert loads in the background and waits.
3. Picking the bottle up shows a card with the name and an **ENTER** button. Pressing it dissolves the room into the
   Mojave at dawn over 1.6 s (T1): a flat sandstone ledge at the edge of a dry wash, gravel and cobbles in front, Joshua
   trees on the left, a granite rock pile behind, dark mountains about 1 km ahead. You stay where you are, the bottle stays in your hand, and the boutique is
   unloaded.
4. A panel on your left picks the tone:
   - Top, dawn (ambrette, naseberry): cold light, pink mountain tops; on the stone slab ambrette pods, two halved
     naseberries and dew.
   - Heart, midday (magnolia, sandalwood, violet): high sun, deep blue sky; an open magnolia, sandalwood and violets.
   - Base, sunset (cedarwood, musk, vetiver): gold light and long shadows; cedar, vetiver roots and a small dish with a
     warm glow for musk.
   No tone has floating motes in the air (since 2026-12-20); only a spray and the smell moment make motes.
5. To spray, press the top of the bottle (the cap, or the nozzle with the cap off) straight down about 6 mm with a
   fingertip of the **other** hand: a mist with a hiss, plus a puff of the current tone's particles. It works held or
   resting on the rock. The hand holding the bottle can't spray it, and a brush from the side doesn't count.
   A white test paper stands on a small stone to the right of the rock. Spray it (it turns damp with a short shimmer),
   pick it up with a pinch and bring it to your nose: that is the smell moment. The session file gets a `key_moment`
   line, the tone swells a little warmer for about 4 s and the strip glows while it is at your face. Let go, and it
   floats back to its stone.
6. Putting the bottle on the sandstone rock in front of you, or letting go (it floats to the rock after
   1 s), only rests it there: the world stays.
7. **Back to the boutique** on the panel ends the time in the desert; after 4 minutes the app goes back by itself. The desert
   dissolves into the boutique (T2) and is unloaded, the bottle and its card disappear, and the post-survey opens there: 20 questions in 6
   tables, no answer chosen beforehand, NEXT locked until a table is complete, BACK to correct. There is no way back into the
   desert. On the thank-you screen **FINISH (RESEARCHER)** closes the data file and opens the start panel for the next
   participant.

Everything in a visit is the same code for all four worlds. What goes into the data file: `Docs/DataDictionary.md`.

## Headset checklist for the friend with the Quest

Install `Builds/PerfumeTryout.apk` (built 2026-12-20, 94.9 MB; older ones were bigger only because of unused space in the file) and use your bare hands, no controllers. Use the ID `T01`, so
the files are recognisable as tests. Turn on the OVR Metrics Tool overlay (frame rate) before starting.

1. **Start panel.** Type `T01` with your finger, press OK, then **YES, START**.
2. **Grip, each hand.** (Needs an APK built after 2026-12-20 with the closed-hand grab.) First try to pick up Mojave Ghost
   with a pinch: it should **not** come up. Then close your hand around it like a fist: it should come up; open the hand
   and it should drop. Try a loose, natural wrap around the glass too and note whether it picks up. Then the same with the
   other hand. Do your fingers stay on the glass (not sunk into it)? Does the bottle follow your hand without lagging behind? Does your hand fade while holding and come
   back when you let go? Press ENTER.
3. **Press to spray, 10 times.** Hold the bottle in one hand and press the cap's top straight down with the index finger of
   the other hand, 10 times. The pressing hand must never take the bottle over. Write down: how many presses sprayed, how many did nothing, and any puff you did **not** mean
   (while picking up, letting go or passing the bottle between hands). Take the cap off, put it on the table, and press the nozzle 3 times. Put
   the bottle on the rock and press its top 3 times.
3r. **Return reset, cues, cap card.** (APK built after 2026-12-21 "cap card".) At dawn from the standing spot: do the naseberry
   halves (and at dusk the cedar) glow clearly, never fully dark? Midday: does the bud glow with a soft milky halo you notice
   at once? Pick up the bottle: does "Remove the cap." appear above it, readable? Pull the cap off: does the aim card replace
   it? Put the cap back on while holding: the cap card again? Then, holding the bottle with the cap off in one hand and the
   strip in the other, press "Back to the boutique": both hands empty at once? Cap on? In the boutique, after the survey
   (or ask the researcher to look): bottle on its spot, cap on? Note anything left behind.
3q. **Magnolia petal split.** (APK built after 2026-12-21 "Magnolia petals"; replaces the bloom part of 3p.) Midday: the bud glows
   as in 3p. Take it with a closed hand: does the bud's glow fade within about a second while the three outer petals start to
   fold out, then the middle three, then the inner three with the stamens and the gold centre, all done after about 4 s? Does it
   look like petals opening (not a fade)? Any petal passing through another, a flicker at the start, a jump at the end? Let go
   during the opening: it finishes on the tray. Pick it up again: card, no second bloom. Then a second APK with Mode =
   Crossfade on the magnolia's IngredientBloom: which reads better?
3p. **Magnolia, midday.** (APK built after 2026-12-21 "Magnolia".) Choose Midday. On the tray: is there a closed white bud
   that glows softly every few seconds? Noticed from the standing spot? Pinch it (should not come up), take it with a closed
   hand: a soft breath and a gentle rising tone; over about 4 s does the bud seem to open into the flower (or just cross-fade)?
   A faint gold at the centre? The card appears once it is open (readable?). Let it go: a slightly brighter, clearer light, a
   faint white mist drifting from the flower, a soft pad. Another visit: let go during the opening: does it finish on the tray?
   Choose Dusk and back to Midday: flower still open, no mist, no pad, no change in light. Pick it up again: card, no bloom, no
   sound. Note: sounds pleasant? loud enough? mist visible?
3o. **Naseberry look-around card.** (APK built after 2026-12-21 "look-around card"; do 3n first, in the same visit.) After the
   second half: let it go within a few seconds. About 2.5 s after the desert changes (or as soon as the hand is empty), does a
   dark card appear above the bottle: "Look around. The whole desert ..."? Readable from the standing spot without leaning?
   Does it hide by itself after about 7 s? Does it cover the bottle or the tray? Then Midday and back to Dawn: the response
   returns, the card does not. In another visit: keep holding the second half: does the card appear after about 10 s anyway?
3n. **Naseberry, two halves.** (APK built after 2026-12-21 "Naseberry, two halves"; replaces 3m.) At dawn, on the tray right of
   the bottle: do both halves glow warm gold now and then? Pinch one (should not come up), then take it with a closed hand: its
   card appears, it stops glowing, and nothing else happens (no sound, no change in the desert). Let it go: does the other half
   still glow, and do you find it? Take it: a bright rising chime; over about 2 s the nearest bushes, grass and yucca on the
   left and behind-left turn vivid green / green-gold, plants farther away stay; warmer, clearer light; gold motes among those
   plants. Choose Midday: back to normal within about 1 s, no card. Back to Dawn: green, light and motes return, no chime, no
   glow. Note: noticed at once? too strong or unnatural? chime pleasant, loud enough over the wind?
3m. (Replaced by 3n.) **Naseberry, dawn.** (APK built after 2026-12-21 "Naseberry".) At dawn, look at the tray right of the bottle: do the two
   naseberry halves glow warm gold now and then? Try to pick one up with a pinch (should not come up), then with a closed hand
   (should). Is there a soft chime, does the card appear (NASEBERRY, Top Note · Fruity)? Look left and behind-left: do the
   nearest bushes, grass and the yucca turn greener over about 2 s, while plants farther away stay as they were? Is the light
   warmer and clearer (not softer)? Gold motes round the fruit? Then choose Midday: back to normal within about 1 s? Back to
   Dawn: the green and warm light return, no chime, no glow. Note: too faint, too strong, does the green look natural?
3l. **Spray flow, revised.** (APK built after 2026-12-21 "Spray flow, revised".) Lift the bottle with a closed hand, pinch the
   cap off with the other hand and put the cap down. Card 1 appears. Bring the bottle to the strip on its stone, label towards
   you, nozzle about 10 to 20 cm in front of the strip, and press the top with the free hand's index finger. Does the strip
   turn damp? How many tries? Does card 1 go and card 2 ("Pick up the damp test strip.") appear above the strip? Pick the strip
   up: card 2 goes. Also try: pressing with the bottle hand's index (no puff), cap back on (card 1 goes). Note: could you get
   close enough without stretching, was the press comfortable, did the mist look like it reached the strip, could you read
   both cards, did card 1 hide the strip while aiming?
3k. **Spray flow, new order.** (Superseded by 3l: the strip no longer flies.) (APK built after 2026-12-21 "Spray flow".) Lift the bottle with a closed hand. Take the cap
   off with the other hand: does the strip rise from its stone and fly behind the bottle in about 1 s? Does the card appear?
   Put the cap down, press the top with the **free** hand's index finger: does it spray onto the strip, and does the card go?
   Try pressing with the index of the bottle hand: no puff. Second round: take the strip in your hand first, then the cap off:
   the strip stays in your hand. Third: cap off, grab the strip while it flies: it stays in your hand. Fourth: cap off, then
   cap back on: the strip floats home. Note: is the strip easy to see and reach, is the flight too fast or slow, can you read
   the card, does the mist look like it lands on the strip?
3j. **Thumb spray, third version, with the readout APK** (`PerfumeTryout_ThumbReadout.apk`; give participants the normal APK).
   Hold the bottle in a closed hand, cap off. A yellow line appears above it: "R 5.2 cm in  push 0.0 mm  0/0". Put the thumb
   where it feels natural and push it down firmly once. Take a screenshot of the line right after each push (the push value
   stays for 2 s). 10 pushes: how many sprayed? Then 1 minute of turning the bottle, adjusting the grip, taking the cap off:
   any puff you did not mean? Send the screenshots: the numbers set the zone and push size.
3i. **Thumb spray, second version.** (APK built after the second thumb version.) Close a hand round the bottle, lift it, take
   the cap off with the other hand. Put the thumb of the bottle hand on or beside the nozzle and push down once, firmly. Write
   down: how many of 10 pushes sprayed, any puff you did not mean (while adjusting the grip, turning the bottle, taking the cap
   off). Look at the nozzle from the side: does the mist come out of the little hole, away from you, nearly level?
3h. **Bottle still under the thumb.** (APK built after the grip anchor.) Close a hand round the bottle, lift it, take the cap
   off with the other hand. Push the top down with the thumb of the bottle hand: does the bottle stay still in the hand (not
   move down with the thumb)? Does it spray? Turn and move the hand: does the bottle follow as before? Pick up the paper strip
   and the cap with a pinch: as before?
3g. **Thumb spray.** (APK built after 2026-12-21 with the thumb press.) Close one hand round the bottle, take the paper strip
   in the other hand. Does the card "Press the top with your thumb to spray on the strip." appear above the bottle? Readable?
   Hold the strip a little in front of the bottle, on the far side from you, a bit lower than the top. Straighten the thumb of
   the bottle hand and press the top down 5 times. Write down: how many sprayed, how many did nothing, any puff you did not mean.
   Does the mist go up and away from you (not at your face)? Does the strip turn damp? Does the card disappear after the puff?
   With the thumb curled round the bottle: no puff. Pinching the cap off: no puff. Index of the bottle hand: no puff.
0. **Boundary.** Before every test: a room-scale boundary of at least 2.5 × 2.5 m, start spot in the middle. With a stationary
   or small boundary, walking to the rock (about 1.7 m) shows the real room.
3f. **Cedar card.** (APK built after 2026-12-21 with the card.) At sunset pick up the cedar with a closed hand and bring it up
   to look at it: does the card appear beside it, readable without leaning in? Is it the right size, does it cover too much
   of the view you want to watch? Turn and move the branch: does the card stay upright, facing you, and follow without lag or
   shaking? Open the hand: does it fade away? Pick up again: card again (no sound). Pinch: no card.
3e. **Cedar response.** (APK built after 2026-12-21 with the warm response.) In the world choose sunset. Before touching the
   cedar: does it pulse softly and slowly in amber? Is it noticed? Too strong or too weak? Go to dawn and back: no glow at
   dawn, glow again at sunset. Pick it up with a closed hand: is there one soft wooden note (pleasant? too loud against the
   ambience?), does the whole view, sky included, turn warmer and drier (golden light, amber haze) over about 2 s, do a few
   amber dots rise round the branch? Does it feel "dry, warm, woody"? Too strong? Pick it up again: no sound, nothing more.
   Change tones: the warmth should stay, the glow should not come back. Do the smell moment with the paper after it.
3d. **Cedar.** (APK built after 2026-12-20 with the cedar.) In the world, choose the base tone (sunset). Close your hand around the
   cedar branch on the tray right of the bottle: does it come up? Try a pinch: it should **not**. Move it, open the hand: does it
   stay a moment and float back to its place? Is the branch easy to reach and to close a hand on (it is flat)? At dawn or midday
   the branch is not shown: reaching there should take nothing.
3c. **Air.** (APK built after 2026-12-20 with the mote removal.) In each tone look around for a few seconds: is the air clear,
   with no floating dots? Spray once: does a small cloud of dots appear and drift away? Do it at sunset too.
3b. **Cap.** (APK built 2026-12-20 or later.) Hold the bottle, pinch the cap off, let go above the table: does it fall and stay
   where it lands (not jump back, not sink into the table)? Pinch it from the table without holding the bottle, move it, let
   go again. Hold the cap tipped right at the nozzle and let go: it should **not** go on. Hold it upright right on the nozzle
   and let go: it should click on and move with the bottle. With the cap on the table, move the bottle a little: the cap stays.
   With the cap off, press the nozzle with the other hand: does it spray? Drop the cap off the table edge: does it come back to
   the bottle after about 2 s? Is the click audible when it goes on?
4. **Test paper.** Pick up the bottle, hold it about 10 cm from the white strip on the stone to the right of the rock, and
   spray. Does the strip turn a little darker with a short shimmer? Pick up the strip with a pinch and bring it to your
   nose. Does the world turn a little warmer and the strip glow? Let go of the strip: does it float back to its stone?
   Do it once more after holding the strip away from your face for a few seconds.
5. **Lost hand.** While holding the strip or the bottle, hide that hand behind your back for a moment. The object should
   hang still for about 2 s and then float home, not fly off.
6. **Tones.** Press TOP, HEART, BASE on the left panel. In each tone, turn slowly all the way round and note the frame rate
   from the overlay (it should stay at 72) and any stutter.
   Do the plants or the ground shimmer? Is the tone panel readable without bending down? Are dawn and sunset clearly different?
   **Perfume:** move and tilt the bottle in front of you: does the liquid swing and settle naturally? Is the glass clear?
   **Transition:** is the warm white fade comfortable?
7. **Back to the boutique.** The survey should open there by itself. In a second visit, don't press Back: after 4 minutes the app
   should go back and open the survey on its own. In the survey,
   answer it once by touching the buttons and once by pointing and pinching. Can you read everything? Do you hit the answer you
   mean? Correct one answer with BACK. Then press FINISH.
8. **Take the headset off** for 20 seconds during a visit and put it on again. Does it go on?
9. **Copy the files** off the headset: `/sdcard/Android/data/com.tum.mgthn0183.perfumetryout/files/`. `T01_W2.csv` should
   contain `spray` lines, 20 `answer` lines (plus corrections) and at least one `key_moment,test_paper` line. Send the files with your counts from step 3 and
   anything that looked or felt odd.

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
| I1 | Pick up the bottle (the Enter card appears) | Grip | Close the hand (fist); a pinch or a poke does not pick it up (base notes step 1) |
| I2 | Spray | Trigger while holding (development only) | Press the bottle's top down with a fingertip of the other hand, held or on the rock |
| I3 | Take the cap off | Grip with the other hand, while the bottle is held | Pinch with the other hand |
| I3b | Put the cap down, pick it up again, put it back on | Let go anywhere: it falls and stays; grip it again from anywhere; let go upright within 2 cm of the nozzle to snap it on | Same with a pinch. Fallen off the table or rock, or 1.5 m from the bottle, it floats back after 1.5 s |
| I4 | Move, turn | Thumbstick teleport, 45° snap turn | Point and pinch |
| I5 | Put down (stays in the world) | Put the bottle on the rock, or let go (floats there after 1 s) | Same |
| I7 | Test paper: spray it, smell it | Grip the strip, bring it to the face | Pinch the strip, bring it within 15 cm of the face |
| I8 | Hand while holding | | Fades to 35 % so the bottle's glass stays visible; back to 85 % after letting go |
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
| T7 | Time in the world | at most 240 s, then back to the boutique and the post-survey (`World Seconds` on `SessionManager` in `Core.unity`) |
| T3 | Haze peak | 0.55 of the haze colour `#CCC9C2` (limit 0.8), at mid-dissolve |
| T4 | Spawn group fade-in | 1.5 s per group; groups stay once shown |
| T5 | Ghost flower bloom | 2.2 s from 18 % to full size, when the top layer starts |
| T6 | Dissolve pattern | Noise on the view direction from the head; the room and the desert are exact complements, so nothing shows through |

### W: world

| Code | What | Now |
|---|---|---|
| W1 | Ground | Flat 6.15 m sandstone ledge, gravel around it, a sandy dry wash 10 m ahead; gravel, sand and stone photos as detail (`PerfumeSetup.Mojave.cs`) |
| W2 | Mountains | Ring at 590–940 m, tall and dark ahead, a cinder cone on the left; photographed skies per tone |
| W3 | Rocks | Poly Haven granite pile 7–10 m behind, 8 boulders, about 100 cobbles; one 2K sheet with normal maps |
| W4 | Creosote | 34 near (sway in the wind) and 420 far, NPS photo cards facing the standing spot |
| W5 | Joshua trees | 3 at 8–26 m on the left, NPS photo cards; yuccas, cholla, barrel cacti still simple shapes |
| W6 | Flowers | 31 ghost flowers, 9 desert lilies, 25 sand verbena on the wash bed and by the ledge; still simple shapes |
| W7 | Return rock | Flat top at 0.96 m exactly under the table socket, soft glowing ring, set into a stone slab 1.7 × 0.75 m (top 0.935 m) |
| W8 | Top / dawn | Photo sky (Klippad Sunrise 1), sun 6° from the right (yaw 122°); fog 15–2,600 m. Slab: ambrette pods, two halved naseberries, dew |
| W9 | Heart / midday | Photo sky (Goegap), sun 47° behind you (yaw 200°); fog 60–3,800 m. Slab: open magnolia, sandalwood, violets |
| W10 | Base / sunset | Photo sky (Rogland Sunset, warmed), sun 13° on the left (yaw −70°). Slab: cedar wood and branch, vetiver roots, glowing musk dish |
| W11 | Fog | Linear, coloured like each sky's horizon haze |
| W12 | Shadows | No realtime shadows: the sun's shadow for all three tones is baked into the vertices and one ground texture (menu 5a) |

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
| Development APK | `Builds/PerfumeTryout.apk`, 109.0 MB, 0 errors, 2 warnings (2026-12-18, Phase 3). **Not installed on a Quest yet** |
| Draw calls, measured (Mojave Ghost) | 21–29 draw calls, 13–16 SetPass calls and 67k–79k triangles per view in all three tones, unchanged by Phase 3 (`Docs/perf/phase3.md`; the test paper is below these views) |
| Particles (Mojave Ghost) | 500 at most in the world systems (limit 800), each system ≤ 300; peak 650 on screen in the test with mist |
| Memory | 17.9 MB of textures loaded in the world (≤ 2048, ASTC, mipmaps); 6.4 MB of meshes in the build. The headset figure needs a device memory capture. |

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
| Wind sway of plants | Not yet | Shader only; not watched moving |
| Sounds | Not yet | Generated by script; nobody has listened to them yet |
| Grip: held at the glass where the fingers touch, no trailing | Verified in the Editor | PlayMode test (`GripTests`), stand-in interactor |
| Hand fades while holding, returns after | Verified in the Editor | PlayMode test; not seen on real hands |
| Lost tracking: the bottle or the strip hangs still 2 s, then floats home | Verified in the Editor | PlayMode tests (tracking loss simulated) |
| Press to spray: a downward fingertip press sprays once, a sideways brush does not, the holding hand cannot, none on grab or release | Verified in the Editor | PlayMode tests with a real XRI poke interactor moved by code (`PressToSprayTests`) |
| Test paper: a puff reaches it, smell moment logged once, swell, glow, floats home | Verified in the Editor | PlayMode tests in the Mojave world (`TestPaperTests`); EditMode logic tests |
| Same shared parts in all four worlds | Verified | EditMode test (`WorldTemplateTests`) |
| Hand tracking: grab bottle, take the cap off, press to spray, pick up the strip | Not yet | Not tried by a person |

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
