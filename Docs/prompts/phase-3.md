# Phase 3: hand interactions and the test paper

## Context
Read `CLAUDE.md` and `Docs/STATUS_MojaveGhost.md` first. Phases 0–2 are done: one-world loading, logger, bottle fix and the Mojave world. This session is **Phase 3 (step 3)**: the hand interactions. The dry run is on **21 Dec 2026**; the plan is to finish this phase on 19 Dec, so a friend can test the APK on a Quest on 20 Dec.

**Participants use hand tracking only** (course rule). Everything here must work with hands, and must be **the same in all four worlds**, so build it into the shared bottle and world template, not into the Mojave scene.

## Goal
1. **A proper grip.** Holding the bottle must look right, with no fingers sinking into the glass.
2. **Press to spray.** The participant sprays by pressing the bottle's nozzle with a finger, not with a controller trigger.
3. **Test paper.** A small paper strip the participant sprays in VR, picks up and brings to their face to smell. At that same moment a teammate holds a real sprayed paper strip under their nose. The app logs this as the `key_moment`.

**Out of scope:** footsteps, ambience, voiceover, the post-survey panels, the sample box, and the other worlds' content. Note problems you see there, but don't fix them.

## Step 1: inspect, plan, wait
Report, and change nothing until I say "go":
1. **The grip problem.** Diagnose why fingers sink into the bottle. Check:
   - the bottle's real-world scale against a real 100 ml perfume bottle
   - its collider
   - the grab attach point
   - how the hand visual is driven (XR Hands joint data on the hand mesh)
   - whether anything snaps or poses the hand while holding
2. **Grip options.** At least these two, with trade-offs and your recommendation:
   - **(a) Fixed grip pose:** while the bottle is held, the hand visual takes a pre-made pose that wraps around the bottle, and the bottle sits at the palm attach point.
   - **(b) Simpler fallback:** a correct size and attach point, plus fading the hand mesh while holding.

   XR Hands and XRI 3.3 have no built-in hand-pose snapping that I know of. Check the installed packages and samples before you decide, and don't add the Meta XR Core SDK or the Meta Interaction SDK without asking me.
3. **Press to spray.** How you'll detect a press on the nozzle with an index fingertip. Look at XRI's poke interaction (poke interactor and poke filter) in the installed package. Answer:
   - Can the **holding hand's own** index finger press the nozzle, the way people really spray perfume?
   - Can the other hand press it?
   - How do you stop an accidental spray while grabbing?
4. **The test paper:** where it rests (the stone slab, in the template position) and how "sprayed", "picked up" and "near the face" are detected.
5. **Logging changes.** The data format is agreed with the team (`Docs/DataDictionary.md`). Propose any new events, but don't add them until I confirm with the team. Likely candidates: `spray`, `tone`, `hand_lost`, `hand_found`.
6. **Your order of work**, and what you'd cut if time runs short.

## Step 2 (after "go"): build in this order
One commit per sub-step. Run the tests after each.

**3a. Bottle scale and grip.**
- Fix the bottle's scale, collider and attach point first.
- Then build the grip option I approved. With the fixed pose, both left and right hands need a pose. Blend into the pose over about 0.1 s when the grab starts, and back to the tracked hand on release.
- Release must feel natural: the bottle stays where it is let go, or rests on the glowing rock if it's close.
- **Hand tracking lost** while holding: freeze the bottle for up to 2 s, then return it smoothly to its place on the rock.

**3b. Press to spray.**
- Pressing the nozzle with an index fingertip (a short press past a small travel distance) sprays one puff:
  - the existing mist effect, under 300 particles
  - a small nozzle movement as visual feedback
  - a soft sound if one already exists
- Cooldown of about 0.6 s between puffs.
- The press works when the bottle is held, and also when it stands on the rock, if that's easy.
- **No accidental sprays:** grabbing, holding or putting down must never spray. Test both hands.
- Keep any existing controller-trigger spray only for development, not for participants.

**3c. Test paper.**
- A thin white paper strip, about 12 × 1 cm, on the stone slab at the template position.
- **Spraying it:** spray that reaches the strip (from roughly 20 cm or closer, aimed at it) makes it look slightly damp for the rest of the visit. A short, soft shimmer confirms it was hit.
- **Picking it up:** the strip can be picked up with a pinch, with the same release behaviour as the bottle.
- **Smell moment:** when the sprayed strip comes within about 15 cm of the head:
  1. Log `key_moment` once (object `test_paper`) through the logger method from Phase 1.
  2. Make the current tone gently stronger for a few seconds: slightly warmer light, a few more motes, a soft swell if an ambience exists.
  3. Show a short line on the panel naming the current tone's notes.
- **Re-triggering:** the moment can happen again only after the strip has been more than about 40 cm from the head for 3 s.
- **For the researcher:** the cast view must make the moment obvious, so the teammate knows when to hand over the real strip. For example, the strip glows softly while it's near the face. Nothing appears that only the researcher can see.

**3d. Same in all four worlds.**
- Bottle grip, press-to-spray, test paper and the smell moment all live in shared prefabs and the world template.
- Update `Docs/AddYourPerfume.md` so a teammate's world gets them automatically.
- Add a test that checks every world in the registry has the test paper, the slab position and the bottle spot in the same template positions.

**3e. Ghost flowers bloom where the spray lands (optional, last).** Only if I say the team agreed that every world gets one signature moment. Otherwise skip it.

## Checks
- **Tests:** add EditMode and PlayMode tests for:
  - the press detection: it sprays on a press and not on a grab, and the cooldown works
  - the test-paper states: dry → sprayed → near the face → `key_moment` logged once → re-arm rule
  - the tracking-loss return
  - the template-position check across worlds

  All old tests must stay green.
- **Simulator:** in the Meta XR Simulator, use its hand input (camera-driven hand tracking, or Look and Pinch if camera hands aren't available). Record one MP4 of the whole flow:
  1. start panel
  2. ENTER
  3. grab the bottle (show the grip close up)
  4. press to spray
  5. spray the test paper, pick it up and bring it to the face
  6. switch the tones
  7. timer end

  Take close-up screenshots of the grip with each hand. Save everything in `Docs/review/2026-12-19/phase3/`.
- **The CSV** from that run must show `grab`, `release`, `key_moment`, plus any new events I approved. Copy it into the review folder (made-up participant ID).
- **Numbers:** re-measure draw calls and triangles per tone, and make sure the new effects didn't push any view over the limits.
- **Build:** the APK builds; report its size and path.

## Done when
- [ ] Grip looks right with both hands in the simulator (close-up screenshots).
- [ ] Press-to-spray works with hands and never fires while grabbing.
- [ ] Test paper: spray → pick up → near face → `key_moment` logged once, with a visible cue on the cast.
- [ ] Everything is in the shared template and passes the four-world check.
- [ ] Tests green, the APK builds, nothing pushed.

## Report
1. Changes and commits.
2. Test results.
3. Numbers per tone.
4. Screenshots and video paths.
5. **What you could not check.** Real hand-tracking feel, grip comfort, press reliability and frame rate need a real Quest.
6. **A step-by-step checklist for my friend's Quest test on 20 Dec**, including:
   - grip with each hand
   - 10 presses to spray, counting misses and accidental sprays
   - the test paper and smell moment
   - tones
   - 72 fps in each tone (OVR Metrics overlay)
   - the CSV file on the headset
7. Open questions for the team.

Also update `Docs/STATUS_MojaveGhost.md`, `Docs/AI_Usage_Log.md`, `Docs/TestingChecklist.md` and `Docs/DataDictionary.md` (only for events I approved), and save this prompt as `Docs/prompts/phase-3.md`.
