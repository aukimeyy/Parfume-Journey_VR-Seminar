# AI usage log

This log is meant to be quoted in the seminar report. It lists what the AI produced and how the AI checked it. Ownership
as the team set it: all work except Mojave Ghost (Quest setup, course showroom, ESSENCE, the first perfume
version, the group baseline and the clean-up) was shared equally by all four members (**Isilay**, **Ya-chun**,
**Kripa**, **Ughurlu**). Mojave Ghost (Session 5) is Ughurlu's. Items marked as pending or `DRAFT` still need sign-off or a Quest 3 test with a date.

## Tool

Claude Code (Anthropic) in the desktop app, working on the project folder. It read and wrote project files, ran
Unity 6000.3.26f1 in batch mode, ran Blender and Python scripts, and from 2026-12-07 installed builds on a connected
Quest 3 with `adb`. It cannot see or feel the app in the headset.

| Dates | Model (from the commit trailers) | Commits |
|---|---|---|
| 2026-11-16 | Claude Fable 5.2 | 15 |
| 2026-11-23 to 2026-12-10 | Claude Opus 5.5 | 30 up to 2026-12-07, plus the 2026-12-08 clean-up and the 2026-12-10 audit |
| 2026-12-17 | Claude Opus 5.5 | Local branch `ughurlu/mojave-steps`, not pushed |
| 2026-12-22 | Claude Opus 5.6 | Session 33, local branch `ughurlu/mojave-steps`, not pushed |
| 2026-12-30 | Claude Opus 5.6 | Session 62, Blanche, branch `isilay_blanche` |

## Sessions

### Session 1 (2026-11-16): Quest configuration and Stage 3 interactions

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `Assets/Editor/QuestSetup.cs` (settings, rig, interactions, scan, build), `Assets/Scripts/HoverFeedback.cs`, the placeholder `Showroom.unity` (`PlaceholderShowroom.cs`), placeholder click/pick-up sounds | Batch-mode runs with log review; 50-item scene scan; headless build of `Builds/Showroom.apk` | All four (Isilay, Ya-chun, Kripa, Ughurlu): shared setup reviewed; device check in Session 3 / `TestingChecklist.md` |

The project had no showroom, so a placeholder was built with the user's agreement. Package versions were taken from the
Editor's recommended list; type and member names were checked against `Library/PackageCache`. Fixed during the session:
the Teleport layer had been added to the inactive gaze interactor; MSAA Fallback was *Downgrade* and was set to *Upgrade*.

### Session 2 (2026-11-16): ESSENCE

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Concept to architecture | Component breakdown, state machine, research-condition design that shares one stage | n/a (design) | All four (Isilay, Ya-chun, Kripa, Ughurlu): design reviewed; open protocol items in `TestingChecklist.md` |
| Data and logic | ScriptableObject types, nine notes with texts/colours/weights, naming rules, story templates, world mapping | 11 EditMode tests on the real catalog asset | All four (Isilay, Ya-chun, Kripa, Ughurlu): Editor logic & EditMode tests reviewed |
| Runtime scripts | C# files in `Assets/_Project/ESSENCE/Scripts` | Compiles; 4 PlayMode tests drive the real scene | All four (Isilay, Ya-chun, Kripa, Ughurlu): runtime scripts & PlayMode tests reviewed |
| Scene and art | Editor builders for the atelier, bottle, five worlds, neutral studio, UI, meshes, materials, textures | 1363 automated wiring checks (1391 after Session 3); editor stills inspected by the AI | All four (Isilay, Ya-chun, Kripa, Ughurlu): Editor builders & stills reviewed; Quest 3 look pending |
| Audio | `Tools/generate_audio.py` and 15 synthesised clips | Generated and imported; **not listened to** | All four (Isilay, Ya-chun, Kripa, Ughurlu): **not listened to yet**, pending in `TestingChecklist.md` |
| Research Mode | Consent gate, session manager, logger, exporter, condition assignment, attention proxy, study configuration | 7 EditMode tests; 1 PlayMode test with two simulated participants | All four (Isilay, Ya-chun, Kripa, Ughurlu): logging/consent flow reviewed; consent still `DRAFT` |
| Documentation | README section and the ESSENCE docs in `Docs/` | Written from the implemented behaviour | All four (Isilay, Ya-chun, Kripa, Ughurlu): docs reviewed against implementation |

All participant-facing texts (note descriptions, stories, tutorial, **consent text**) were written by the AI. The consent
text is marked DRAFT in the app and stays a draft until the team and instructor approve it.

### Session 3 (2026-11-23): hand tracking and the Session 3 decks

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Hand tracking alongside controllers in ESSENCE and on the course rig; showroom made the first ticked build scene | `Validate Scene` (1391 checks), Stage 3 scan (52 checks), headless builds | All four (Isilay, Ya-chun, Kripa, Ughurlu): automated checks reviewed; ESSENCE hand tracking on device pending |
| Records of the Stage 3 headset test (frame rate from the VrApi log, a teammate's report) | The AI read the logs; the interaction results are the tester's report | All four (Isilay, Ya-chun, Kripa, Ughurlu); Kripa ran the 2026-11-23 Stage 3 headset test (recorded in `Docs/TestingChecklist.md`) |

### Session 4 (2026-11-23): perfume tryout, first version

Phases 1–6: Quest setup for the tryout, a room with a counter and three bottles, three fictional perfume profiles
(Aurelia Citrine, Velours Rose, Noir Ambre), a mood system that recoloured the room per note layer, an info panel, tests
and a development build. These perfumes were archived on 2026-12-06 and deleted on 2026-12-08 (still in git history).

| How the AI checked it | Team review |
|---|---|
| PlayMode tests, silent-bug scan, headless build | All four (Isilay, Ya-chun, Kripa, Ughurlu): archive and deletion approved together on 2026-12-08 |

### Session 5 (2026-12-06): Mojave Ghost

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Bottle | Photo trace (`Tools/Blender/trace_reference.py`), Blender model and label (`build_mojave_ghost_bottle.py`), overlay | Trace compared with the brief; differences above 3 % listed in `Docs/STATUS_MojaveGhost.md` | Ughurlu: physical measurement sign-off pending in `TestingChecklist.md` |
| Ingredients and plants | `Tools/Blender/build_mojave_assets.py` | Editor stills | Ughurlu: models & stills reviewed; Quest 3 look pending |
| Runtime | Dissolve shaders (`Assets/Perfume/Shaders`), world manager, world rig, removable cap (`Assets/Scripts/Perfume`) | PlayMode tests | Ughurlu: runtime & dissolve reviewed; Quest 3 comfort pending |
| Builders | Entrance table, world scene, bottle prefab, scan, New Perfume menu (`Assets/Editor/PerfumeSetup*.cs`) | Scan, Build All | Ughurlu: builders & scan reviewed |
| Audio | `Tools/generate_perfume_audio.py` (desert ambiences, spray, clink, cap, room tone) | Generated and imported; **not listened to** | Ughurlu: **not listened to yet**, pending in `TestingChecklist.md` |
| Copy | Spec card rows from the brief, coaster descriptions written by the AI (`PerfumeSetup.Profiles.cs`) | Test checks the text appears | Ughurlu: final sign-off pending in `TestingChecklist.md` |
| Docs | `Docs/STATUS_MojaveGhost.md`, `Assets/Perfume/CREDITS.md` | Written from the implemented behaviour | Ughurlu: reviewed against build & credits |

### Session 6 (2026-12-07): group baseline and Session 7 performance

The user told the AI that the group had decided to make the tryout the shared baseline, and set the interaction: holding
a bottle offers to enter, and a side panel switches tones. The user chose "Mojave shape, emptied" bottles and empty
starter worlds, and asked for the work to be pushed to `main`.

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Baseline | Four-slot table, three empty bottles with starter worlds, Enter prompt and tone panel (`PerfumeMenu.cs`), `PerfumeSession.cs` rewritten | PlayMode tests (`MojaveGhostTests`, `BaselineTableTests`) | All four (Isilay, Ya-chun, Kripa, Ughurlu): baseline table & slots reviewed |
| Teammate tooling | `Docs/AddYourPerfume.md`, **Prepare World Materials** menu, EditMode test for it | EditMode test | All four (Isilay, Ya-chun, Kripa, Ughurlu): teammate workflow & test reviewed |
| Session 7 | Phase 1 baseline (`Assets/Tests/Performance/PerformanceBaseline.cs`, `Docs/perf/baseline_editor.*`); phases 2–5 (box colliders, texture checks in the scan, **9 Apply Session 7 Project Settings**, `Docs/perf/session7.md`); Phase 4 left unbaked with reasons | Editor measurements only; scan; tests | All four (Isilay, Ya-chun, Kripa, Ughurlu): unbaked lighting decision & Editor numbers reviewed; headset profiling pending |
| Headset run | Built and installed `PerfumeTryout.apk` (94.8 MB) on a Quest 3 with `adb` and started it | `adb` install and process checks only | All four (Isilay, Ya-chun, Kripa, Ughurlu): Quest 3 checks still to be logged in `TestingChecklist.md` |
| Change after the headset run | The user asked that putting the bottle down in a world must not leave it; only **Back** leaves. Code, tests and docs changed | PlayMode tests | All four (Isilay, Ya-chun, Kripa, Ughurlu): updated flow & PlayMode tests reviewed |
| Push | Merged the repository's two starter commits into the baseline and pushed `main` through GitHub Desktop (no force push) | `git` checks | All four (Isilay, Ya-chun, Kripa, Ughurlu): git merge & push verified |

### Session 7 (2026-12-08): clean-up and documentation audit

Asked by the team to reconcile the docs, update this log, remove dead code and list what still needs human sign-off.
The team (answering through the user) decided: the perfume tryout is the main project, the showroom and ESSENCE are kept; delete `Assets/Perfume/_Archive/`
and the unused `chimes()`/`crackle()`; delete the URP template readme, `SampleScene.unity` and the packages
`com.unity.ai.assistant` and `com.unity.ai.inference`; restore the placeholder materials.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Rewritten `README.md`; corrected `Docs/STATUS_MojaveGhost.md`, `Docs/TestingChecklist.md`, `Docs/AssetAttributions.md`, `Assets/Perfume/CREDITS.md`; this log; the human sign-off checklist; the code guide in `Docs/Architecture.md` | Cross-checked against the code, git history and test output | All four (Isilay, Ya-chun, Kripa, Ughurlu): reconciled docs reviewed |
| Deletions listed above; mood layers in `PerfumeProfile.cs` marked as a fallback (they are still used) | GUID search for references; regenerated perfume audio is byte-identical; Unity compile and tests (see `Docs/TestingChecklist.md`) | All four (Isilay, Ya-chun, Kripa, Ughurlu): approved deletions together on 2026-12-08 |

### Session 8 (2026-12-10): audit and stress tests before the move to the new repository

The user asked the AI to go through everything before the project becomes the `main` branch of
`aukimeyy/Parfume-Journey_VR-Seminar`, to look up mistakes AI coding assistants commonly make and check for them, to
try hard to break the perfume handling, and to test on the connected Quest 3. The checklist came from a web search
(hallucinated or outdated APIs, weakened or empty tests, claims without evidence, dead code, per-frame allocations in
Unity, hard-coded paths, leftover files). Results: no per-frame allocations, `Find` or `GetComponent` calls in any
`Update`; no skipped or emptied tests; no TODOs or commented-out code; no personal paths in code. Found and fixed: one
outdated OpenXR type, three unused `using` lines, one test without real assertions that rewrote tracked files, and
the problems listed in the table below.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Fixes in `PerfumeWorldManager.cs`, `PerfumeBottle.cs`, `PerfumeSession.cs`, `PerfumeSetup.Build.cs`, `EssenceHands.cs`; new `HandlingStressTests.cs` (9 tests); two tests made run-on-request; docs updated | Full EditMode, PlayMode, scan, ESSENCE validator and APK build with no build profile active (see `Docs/TestingChecklist.md`, 2026-12-10) | All four (Isilay, Ya-chun, Kripa, Ughurlu): to review |
| The project README moved to `Docs/ProjectGuide.md`; the team's README from the new repository kept as `README.md` (the user chose this) | Links checked | All four (Isilay, Ya-chun, Kripa, Ughurlu): to review |
| `Docs/ProjectProposal.md` (2026-12-15, updated 2026-12-17, DRAFT): the README's research design combined with the built state, status and open work | Each fact cross-checked against `README.md`, `main` at `57c2232`, the team branches, `Packages/manifest.json` and `Docs/TestingChecklist.md`; fragrance ownership left to confirm | All four (Isilay, Ya-chun, Kripa, Ughurlu): to review |

### Session 9 (2026-12-17): baseline and one world at a time

The user gave the AI a written prompt (`Docs/prompts/phase-0-1.md`) and project rules (`CLAUDE.md`), and decided: Mojave
Ghost alone in the build for the dry run, the loading the same for all four worlds, and **Back to the boutique** stays. The
work is on the local branch `ughurlu/mojave-steps`; nothing was pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Baseline numbers and pictures (`Docs/perf/baseline_2026-12-17.md`, `WorldReview.cs`) | Measured in the Editor; a flaw in the first numbers was found and corrected the same day | Ughurlu: to review |
| Core scene, world registry, scene loader, showroom as its own scene, 240 s timer, end panel (`Assets/Scripts/Perfume`, `PerfumeSetup.Core.cs`) | EditMode 34/34, PlayMode 37 passed and 9 skipped on purpose, scan, APK build | Ughurlu: to review |
| Kripa's start panel extended with world code and consent tick; Kripa's log (`StudyLog`, now `SessionLogger`) changed to one file per visit with the columns time, event, object, value, plus gaze | PlayMode tests read the file back; a made-up file was read line by line | Kripa, Ughurlu: to review |
| Fog settings of all world scenes, so the fog is in the build | Shader variants in the build log before and after | Ughurlu: to review |
| Docs: data dictionary, architecture, teammate guide, status, checklist, proposal draft moved to the before/after design | Written from the implemented behaviour | All four (Isilay, Ya-chun, Kripa, Ughurlu): to review |

Changed by hand (Ughurlu): ____

### Session 10 (2026-12-17 to 2026-12-18): Phase 2, the rocky Mojave

The user gave the AI the Phase 2 brief (`Docs/prompts/phase-2.md`), said "Go" to the bottle fix, the blockout and the
Poly Haven and NPS downloads, and answered "continue" to the blockout pictures, which the AI took as approval to add the
real assets. The work is on the local branch `ughurlu/mojave-steps`; nothing was pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Bottle glass no longer disappears from some angles (`PerfumeGlass.shader`, `BottleVisibilityTests.cs`) | New test; before/after pictures | Ughurlu: to review |
| New Mojave layout and baked light for three tones (`PerfumeSetup.Mojave.cs`, `PerfumeSetup.Bake.cs`, `PerfumeDesert.shader`); a gaze-line test for every world (`GazeLineTests.cs`) | EditMode, PlayMode, scan; pictures in four directions per tone; draw calls and triangles measured | Ughurlu: to review |
| Photographed skies (`Tools/Blender/build_mojave_sky.py`, `PerfumeSkyPhoto.shader`), Poly Haven rocks slimmed with baked normal maps (`Tools/Blender/slim_polyhaven_rocks.py`), stone slab and ground detail | Scan (2K texture rule, which caught a first 4K version), pictures, measurements | Ughurlu: to review |
| Joshua trees, creosote and junipers cut out of NPS photos (`Tools/Blender/make_plant_cards.py`), cut-out and wind in the desert shader | Pictures checked by eye; the wind was not watched moving | Ughurlu: to review |
| Still life from the ingredient models; the notes changed to the brief's (profile, panel, spec card, coaster, `MojaveGhostTests.cs`); the entrance rebuilt | PlayMode test reads the new notes from the spec card; the room's diff holds only the texts besides Unity's ids | Ughurlu: to review |
| Credits for every Poly Haven and NPS source, `Docs/perf/phase2.md`, this entry, the status and the guide | Links copied from the download records | Ughurlu: to review |

Changed by hand (Ughurlu): ____

### Session 11 (2026-12-18): Phase 3, hands, spray and the smell moment

The user said "start phase 4 after finishing 3" and then "Go, as recommended" to the AI's Phase 3 plan (`Docs/prompts/phase-3.md`):
grip with dynamic attach and a fading hand, the other hand presses the nozzle, the cap's top counts as the nozzle, the strip
must be held for the smell moment, XRI's own simulator instead of the Meta XR Simulator. The work is on the local branch
`ughurlu/mojave-steps`; nothing was pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| 3a grip: dynamic attach on the bottle, our own hand material (`PerfumeHand.shader`, `M_Hand.mat`), `TrackedHand.cs` (fade while holding, lost tracking), a 2 s hold after lost tracking (`PerfumeBottle.cs`, `PerfumeSetup.Bottle.cs`, `PerfumeSetup.Room.cs`) | `GripTests.cs` (4), EditMode, PlayMode, scan | Ughurlu: to review |
| 3b press to spray: `PressToSpray.cs` (XRI poke on the bottle's top), `SprayGuard.cs` (holding hand, 0.5 s after handling, 0.6 s cooldown) | `SprayGuardTests.cs` (4), `PressToSprayTests.cs` (5) with a real XRI poke interactor moved by code | Ughurlu: to review |
| 3c test paper and smell moment: `TestPaper.cs`, `SmellMoment.cs` (spray hit and the moment's rule), `WorldRig.Swell`, `PerfumeSession.Sprayed`, the strip and its rest in the template (`PerfumeSetup.World.cs`), the Mojave berries moved | `SmellMomentTests.cs` (8), `TestPaperTests.cs` (6, in the Mojave world, reading the real session file) | Ughurlu: to review |
| 3d menu 5d (adds the shared parts to every world, adds only) and `WorldTemplateTests.cs` | The test, and 5d run twice (second run changed no file) | Ughurlu: to review |
| Review runs (`WorldReview.cs`: the strip in the pictures, the video and the sample file), `Docs/perf/phase3.md`, DataDictionary (`spray`, `key_moment`), AddYourPerfume, this entry, the status | Runs listed in `Docs/TestingChecklist.md` | Ughurlu: to review |

Changed by hand (Ughurlu): ____

### Session 12 (2026-12-18 to 2026-12-19): Phase 4, art polish with subagents

The user gave the AI two briefs (`Docs/prompts/phase-4-polish.md`, `phase-4-parallel.md`), said "Go" to waves 1 and 2, asked for perfume
that moves with the bottle, for this state to be finished and pushed, and for a document in simple words.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `art-researcher`: reference board, look target, bottle description | Licence line of each photo page | Ughurlu: to review |
| `blender-environment`: ranges, ground, wash; `blender-flora`: plants, stones, placement rules; `blender-product`: bottle, still life, stones | Pictures, triangle counts, scripts read by the lead AI | Ughurlu: to review |
| `shader-artist`: glass, liquid, terrain, plants, ring, transition, stone mode | Compiled in Unity, pictures | Ughurlu: to review |
| `art-reviewer`: two ranked reviews | – | Ughurlu: to review |
| Lead AI: building it all into the world, light per tone, quick fixes, moving perfume, tests, `Docs/WhatWeChanged.md` | Tests, scan, pictures next to reference photos | Ughurlu: to review |

Changed by hand (Ughurlu): ____

### Session 13 (2026-12-20): Kripa's ID panel and post-survey merged

The user asked the AI to take over Kripa's latest push, delete our own ID panel and make both work together.

| What | Who made it | How the AI checked it | Team review |
|---|---|---|---|
| ID panel, post-survey panel, its 20 questions and their tests, `Docs/Questionnaire.md` | Kripa (branch `questionnaire-panels`) | Read in full | Kripa: to review the adapted version |
| Fitting both into Core and our visit: the survey opens in the boutique after Back or when the time is up (the user's decision), answers go into the one session file, hand wording, FINISH button, one ready world per build | AI | Tests, scan, recorded visit | Ughurlu: to review |
| Removed: our world-code and consent steps, end panel, Kripa's `StudyLog` | AI | Tests, scan | Ughurlu: to review |

Changed by hand (Ughurlu): ____

### Session 14 (2026-12-20): base notes step 1, the closed-hand grab

The user asked the AI to implement step 1 of `Docs/BaseNotes_CedarPilot_Design.md` on the branch `mojave-Interactions`,
following `CLAUDE.md`: plan first, then, after the go, tests after each sub-step. Commits `8ee07dd`, `d4bc1ae`, `191d131`,
`777d78b` plus the docs commit; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `FistDetector` (closed hand from finger curl), `HandGripInput` (a tracked hand's select input: fist for `ClosedHandGrip` objects, else the old pinch), `ClosedHandGrip` (marker and select filter) | XRI 3.3.2 and XR Hands 1.7.3 sources read in `Library/PackageCache`; EditMode and PlayMode tests | Ughurlu: to review |
| Menu 6d and the call in the rig setup (`PerfumeSetup.HandGrip.cs`, `PerfumeSetup.Room.cs`), `ClosedHandGrip` in `BuildBottle`; bottle prefabs and Core rebuilt by these menus | Setup tests read the saved prefabs and scenes; second run of 6d left Core unchanged | Ughurlu: to review |
| Fix after the Editor check: a poke counted as a fist, so the index finger must be bent too | Simulator poses measured in Play mode, kept as test cases | Ughurlu: to review |
| Docs: status, checklist, this log; two Editor stills | Written from the tests and the Play-mode check | Ughurlu: to review |

Not checked: real hands, a Quest, whether a natural grip reaches the curl values. Found and left: the hand affordance
exception (see the status file), two PlayMode failures that are older than this session.

Changed by hand (Ughurlu): ____

### Session 15 (2026-12-20): the detachable cap

The user gave a written task (detachable, physical cap with a safety return), asked for an explanation first and then said go,
accepting the proposed defaults (fall 0.4 m, distance 1.5 m, alignment 25 degrees) and the gaze change. Commits `224c44c`,
`cca6e49`, `3366704`, `9290cfb`, `bd8e696`, `2295ed7` plus the docs commit; nothing pushed; the APK was built, the user installs it.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `PerfumeCap` (drop on release, fall-off safety return, snap needs distance and alignment), `CapRules`, `PerfumeBottle.PlaceSurfaceHeight`; cap physics in `BuildBottle` | EditMode and PlayMode tests with real physics in the showroom; Play-mode stills | Ughurlu: to review |
| Scan checks for the seated and detached cap (`PerfumeSetup.Build.cs`) | Scan run: 0 failures | Ughurlu: to review |
| `GazeSampler`: the cap counts as the bottle only while it is on; `Docs/DataDictionary.md` | A PlayMode test that fails without the change | Ughurlu, Kripa (data): to review |
| Changed tests that assumed the old cap (`MojaveGhostTests`, `HandlingStressTests`); new `CapRulesTests`, `CapPhysicsTests` | Full suites after each commit | Ughurlu: to review |

Found and fixed in its own work: interpolation on the seated (kinematic, parented) cap made it lag 2.8 cm behind the moving
bottle; two of its own new tests first picked a spot beyond the safety distance and released before XRI had moved the cap to
the hand. Not checked: real hands, the feel and the thresholds on a Quest, the click sound.

Changed by hand (Ughurlu): ____

### Session 16 (2026-12-20): no floating motes in the Mojave air

The user gave a written task, read the explanation (rate 0 in the profile data rather than a runtime switch) and said go.
Before that, the project did not compile: Meta XR packages added to `Packages/manifest.json` (the simulator 81.0.0 failed on
Unity 6000.3); the user removed them. On request the AI then cleared what they left behind: the Meta XR Audio spatializer in
`AudioManager.asset`, the Meta feature set in `OpenXR Editor Settings.asset`, and `Assets/Resources/` (three Meta settings
assets). Commits `4ac24cb`, `f90c829`, `c81ac7f` plus the docs commit; nothing pushed; no scene commit (nothing changed).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Mojave tones with particle rate 0 (`PerfumeSetup.Profiles.cs`, `MojaveGhost.asset` via menu 3c) | Asset diff only the 3 rate lines; Play mode particle counts per tone; stills before and after | Ughurlu: to review |
| Replaced `QuickWinTests` mote test; new `AmbientMotesTests` (EditMode, PlayMode) | Full suites; the new tests fail with the old rates | Ughurlu: to review |
| Timing fix in its own cap test (`MojaveGhostTests`) | That fixture 3 times in a row, all pass | Ughurlu: to review |
| A scene compare script (outside the project) to show that 5a changes nothing | It reports a changed value when one is planted | Not in the repo |

Not checked: how the air, the puff and the smell motes look on the Quest.

Changed by hand (Ughurlu): ____

### Session 17 (2026-12-20): base notes step 2, the cedar

The user gave a written task, read the explanation and agreed to the proposals: the cedar on the Default interaction layer (not
the bottle's, which the sockets take), the world scene committed with the rebuild, one line added to the data dictionary's
`grab` row, a `grab,Cedar` line for every pick-up while the visit's record counts it once. Commits `bd37cd9`, `02f51da`,
`1354d02`, `08620ec` plus the docs commit; nothing pushed; no APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| The cedar cut out of the baked sunset still life into its own object (`PerfumeSetup.Cedar.cs`, `PerfumeSetup.Mojave.cs`, `Mojave_Cedar` mesh, world scene) | Scene compare object by object; 5a twice; pixel compare of a close still before and after | Ughurlu: to review |
| `BaseIngredient` (closed-hand grab only in its tone, float home), builder settings, scan checks | Scan; PlayMode tests with a stand-in hand | Ughurlu: to review |
| Visit record in `PerfumeSession`, `grab,Cedar` in `SessionLogger`, data dictionary row | PlayMode test reads the session file | Ughurlu, Kripa (data): to review |
| EditMode and PlayMode cedar tests | Full suites | Ughurlu: to review |

Found and fixed in its own work: the builder read the cedar mesh after saving it, but saving into the existing asset destroys
the mesh passed in, so a rerun of 5a broke the world scene (only 5 objects); caught by the scene compare and the scan before
any commit. A test checked that the cedar follows the hand before XRI had finished easing it onto the hand. Not checked: real
hands, how the grab feels on a Quest, where the cedar appears in the headset's view.

Changed by hand (Ughurlu): ____

### Session 18 (2026-12-20): base notes step 3, the cedar's response and hint glow

The user gave a written task, read the explanation and agreed to the proposals: a separate 30-mote system on the shared rig,
a cool pale-white glow pulsing every 2 s, the cedar's own material. Commits `9240155`, `89cd866`, `181217c`, `36a3ce0`,
`b7a3f5b` plus the docs commit; nothing pushed; no APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `IngredientResponse` data on `PerfumeProfile`, cedar values, menu 3e | Asset diff (only the new field) | Ughurlu: to review |
| `Cedar_Tone.wav` and its generator function | Other sound files byte-identical; nobody has listened to it | Ughurlu: listen |
| `IngredientResponses` rules; `WorldRig` response layer, motes, sound; `Ingredient Motes` in all five world scenes | Play mode values; menu 5 twice; scene compare; draw calls | Ughurlu: to review |
| Hint glow in `BaseIngredient`, material `M_Mojave_Cedar` | Pixel compare old and new material; stills at peak | Ughurlu: judge strength on the Quest |
| EditMode and PlayMode tests | Full suites; tests fail with the response removed | Ughurlu: to review |

Found and fixed in its own work: the agreed glow peak washed the dark branch grey in the still, so it was halved (said in the
commit). A still-making script swapped the cedar's material and so hid the glow; the glow now follows a new material. Not
checked: anything on a Quest; whether the glow is seen; how the tone sounds.

Changed by hand (Ughurlu): ____

### Session 19 (2026-12-21): cedar response stronger

The user tested on the Quest: the glow, sound and grab worked, the colour change was too faint, and near the rock the real room
showed. The AI found that the sky photo, most of the view, had no colour control, added a tint to it, strengthened the values
(user agreed), and explained the real room as the Quest's boundary passthrough (no passthrough in the app; background opaque).
Commit `53b4ba9` plus the docs commit; nothing pushed; no APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `_Tint` in `PerfumeSkyPhoto`, `skyTint` in the response, stronger cedar values | Before/after stills; full suites | Ughurlu: check on the Quest |

Changed by hand (Ughurlu): ____

### Session 20 (2026-12-21): cedar card

The user gave a written task (final wording given), read the explanation and changed one decision: the card follows the
cedar and faces the visitor, instead of a fixed place by the tray, so it can be read while watching the world change. Commits
`72ccee2`, `f8548bc`, `4e48fa8`, `d8ab617` plus the docs commit; nothing pushed; no APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Card text fields on `IngredientResponse`, cedar text (menu 3e) | Asset diff (only the three fields) | Ughurlu: to review |
| `IngredientCard` (show rule, fade, follow, face the head), builder, scan check | Play-mode values and stills; 5a twice; scan | Ughurlu: check on the Quest |
| Glow material copied in Awake (scan rule) | Scan 0 failures; glow tests | Ughurlu: to review |
| EditMode and PlayMode card tests | Full suites; tests fail with the rule broken | Ughurlu: to review |

Found and fixed in its own work: the glow of step 3 broke the scan's material rule (the scan was not run then). A test looked
at the card in the same frame as the grab, before the card's LateUpdate. Not checked: anything on a Quest.

Changed by hand (Ughurlu): ____

### Session 21 (2026-12-21): minimal spray fix

The user gave a written task (mist up and away, strip aim point, thumb press while held, spray card), confirmed the defaults
and the reading that the aim point is on the mist's side, lower and near level. Commits `1da30c1`, `75bcf96`, `586073e`, the
tests commit and the docs commit; nothing pushed; APK built to `Builds/`, not installed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Mist direction 35° up, away; `Strip Aim` point; `SprayHit.HitsAround` (menu 4) | Prefabs twice byte-identical; EditMode tests; side still | Ughurlu: check the feel on the Quest |
| `ThumbPress` (thumb-tip poke), bottle pass-through for the thumb, builder menu 6e | Core twice byte-identical; PlayMode tests with a real poke | Ughurlu: check with real hands |
| `SprayHintCard` and builder (menu 5, all worlds) | Five scenes identical between runs; PlayMode tests; stills | Ughurlu: check legibility |
| EditMode and PlayMode tests | Full suites; matching tests fail with each rule broken | Ughurlu: to review |

Found and fixed in its own work: a still helper looked for the bottle's collider on the root (it is on a child). Not checked:
anything on a Quest, in particular whether a thumb closed round the bottle can reach and push the top.

Changed by hand (Ughurlu): ____

### Session 22 (2026-12-21): held bottle moved with the thumb

Ughurlu reported from the Quest that the held bottle moved with the thumb, so the thumb could not press it. The AI found the
cause in the hand rig (held by the pinch pose between thumb and index), proposed holding closed-hand objects by the palm,
Ughurlu said "go". Commits: grip anchor, tests, docs; nothing pushed; APK rebuilt, not installed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `GripAnchor`, builder in menu 6d | Core twice byte-identical; EditMode wiring test | Ughurlu: check on the Quest (3h) |
| EditMode and PlayMode grip tests | The old way reproduces the bug in the test, the new way does not | Ughurlu: to review |

Found in its own work: the Session 21 thumb tests used a stand-in hand without the rig's pinch pose, so they could not see this
bug; the first version of the new test pushed the bottle into the table, which hid the movement in both cases (now lifted
first). Not checked: anything on a Quest.

Changed by hand (Ughurlu): ____

### Session 23 (2026-12-21): thumb press second version, nozzle hole

Ughurlu reported from the Quest: the thumb could not reach the top, and the hole pointed the other way from the mist. The AI
found the hole modelled on the label side and the pad too small and "straight thumb" rule unworkable, proposed turning the
hole, a near-level mist, and a push zone near the top; Ughurlu said "go". Commits: hole and mist, thumb zone, docs; nothing
pushed; APK rebuilt, not installed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Hole turned to the far side, mist 10° up (menu 4) | Prefabs twice byte-identical; EditMode tests | Ughurlu: look on the Quest |
| `ThumbPress` push zone, `ThumbPushDetector`, `PressToSpray.PressBy`, builder 6e (pokes removed) | Core twice byte-identical; EditMode and PlayMode tests; tests fail with rules removed | Ughurlu: check with real hands (3i) |

Found in its own work: the first thumb version required a straight thumb, which a thumb bent over the top cannot be; its tests
never modelled the hand closed round the bottle. With the flatter mist, the old "far along the mist" test point (32 cm) came
within 0.2 m of the aim point, so it moved to 45 cm. Not checked: anything on a Quest.

Changed by hand (Ughurlu): ____

### Session 24 (2026-12-21): thumb press third version, thumb readout

Ughurlu sent a Quest screenshot: still no puff, the thumb could not reach. The AI read from the screenshot that the bottle
sits in front of the fingers and the thumb stands beside it about 5 to 6 cm from the top (an estimate), proposed judging
only the pushing movement within 8 cm of the top, plus an optional readout for tuning; Ughurlu said "go". Commits: thumb
zone and readout, docs; nothing pushed; two APKs built, not installed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Wider thumb zone, `ThumbReadout` and menu 6f, two APKs | Core twice byte-identical; EditMode and PlayMode tests; readout still | Ughurlu: test 3j with the readout APK |

Found in its own work: the second version's zone was sized from the bottle model, not from where a tracked thumb ends up;
the readout's first builder deleted and remade it on every run (new IDs, so reruns changed the scene); it now updates in place.
The scan then refused the readout canvas (no Tracked Device Graphic Raycaster), the build aborted, and the AI first renamed
the old APK as if it were the new one; it noticed, renamed it back and only renamed after a "BUILD Succeeded" line. The
readout keeps its raycaster now, catching nothing. Re-saving Core also filled in TextMeshPro cache fields (no other change).
Not checked: anything on a Quest.

Changed by hand (Ughurlu): ____

### Session 25 (2026-12-21): spray flow, new order

Ughurlu gave a new spray flow (strip flies to an aim point when the cap comes off, the free hand's index sprays, new card,
thumb press off). The AI explained its plan and proposed three additions (cap on after a spray also sends the strip home;
the bottle put down sends it home after 1 s; the APK left to Ughurlu); Ughurlu said "go!". Commits: aim/hit, strip flight,
card, thumb off, tests, docs; nothing pushed; no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Aim point 2 cm lower, hit along the mist, `StripFlight` and the flight in `TestPaper`, new `SprayHintCard` rule and words, thumb press off | Builders 4, 5, 6e twice each; EditMode 139/139, PlayMode 111/112 (older gaze test); sabotage run; four stills | Ughurlu: headset check 3k, tune aim point and flight |

Found in its own work: the new tests' stand-in hands were made in the showroom scene and vanished with it when the world
loaded (all 7 failed until they were moved to the hands' own scene). A full run once failed `AmbientMotesTests` because it
sprayed two frames after moving the held strip, which follows in physics steps; it and `TestPaperTests` now wait until the
strip is there. The sabotage run showed the "not held" guard of the flight is redundant at run time (only the EditMode rule
test catches it). The stand-in hand did not lift the bottle in three of the stills. Not checked: anything on a Quest.

Changed by hand (Ughurlu): ____

### Session 33 (2026-12-22): clean-up of the old desert and a shorter STATUS

Ughurlu asked for the changes that save the most AI reading cost in later sessions and agreed to three clean-ups. No feature and
nothing in the app changed. Commits: Phase 2 desert code removed, its generated files removed, STATUS shortened; nothing pushed;
no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `PerfumeSetup.Mojave.cs` from 1,080 to 622 lines (old ground, mountains, blockout shapes, plant cards); the rock face stays | Callers searched for every removed name; menu 5a in batch mode: every mesh, material and baked texture byte-identical, the scene's 405 objects equal apart from file ids | Ughurlu: look through the diff |
| 62 generated files deleted (meshes, materials, textures) and their two credit rows | Each GUID searched in all scenes, prefabs, materials, assets and settings before and after: no reference; the 5a run made none of them again | Ughurlu: the list is in the commit message |
| `Docs/STATUS_MojaveGhost.md` shortened from 792 to 273 lines; bottle trace moved to `Docs/validation/BottleTrace.md` | Open items and headset checks compared with the old file; sun, fog, cap and time values read again from the code | Ughurlu: check that no open item is missing |

Tests: EditMode 147 of 154 passed (7 failed); PlayMode 97 passed, 12 failed, 10 skipped on purpose; scan passed. The failures are the ones that came with the dry-run commits; not fixed here.

Corrected on the way: the old STATUS still gave the Phase 2 sun and fog values and said the cap could only float back. Dropped
from the headset checklist: 3g, 3i, 3j (thumb press, now off), 3k and 3m (replaced). Left in place because it was not asked:
the unused `Models/World/*.fbx`, three rock models and two shaders (listed under Open in the STATUS file). Not checked: anything
on a Quest.

Changed by hand (Ughurlu): ____

### Session 62 (2026-12-30): the Blanche world

Request by Isilay: a very realistic world for Blanche from the brief (white linen in the wind, white flowers, pale wood), made with
Blender, in slot Perfume 4. The five Poly Haven downloads and the plan were approved first. Committed and pushed to `isilay_blanche` on Isilay's request; no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Linen, flowers, deck, table and ingredients in Blender, light baked per part (`Tools/Blender/Blanche/`) | Looked at the pictures; two faults seen and fixed (black leaves, invisible ground) | Isilay: does it feel real enough? |
| Shader with wind and baked light, scene builder "5h Build Blanche World", three tones, ingredient cards and responses | 18 stills in play mode (`Docs/review/blanche/unity/`), project scan | Isilay: texts on the cards, colours |
| Sounds: wind beds, steps, sheet flaps (synthesised) | Loudness measured only. **Nobody has listened to them** | Isilay: listen |
| Registry: Blanche is slot Perfume 4, Rose of No Man's Land slot Perfume 3; the study codes 3 and 4 are unchanged | Edit-mode test | **Kripa, Ya-chun: is that fine?** |
| Everything together | EditMode 314 of 314; PlayMode 328 passed, 16 failed, 23 skipped on purpose (none of the 16 comes from Blanche, see STATUS_Blanche.md); scan passed; at most 37 draw calls and 112,383 triangles per eye. **Not checked on a Quest** | - |

Changed by hand (Isilay): ____

### Session 61 (2026-12-27): the Quest results, step 6.7, first half

Request by Ughurlu: the friend's Quest results (24 to 26 Dec), then "Go with the full plan". Nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Read all result files and compared them with the code; saved them in `Docs/review/2026-12-26/quest_test/` (only the code T01 in them) | Own scripts over the 11 press recordings, the session files and the frame-rate file | Only one person tested; the rule asks for three |
| Spray: a finger 60 mm up counts if it is over the nozzle | Test seen failing first. By the recordings this would have accepted about 45 to 60 % of the refused moments of two sessions of 26 Dec, but almost none of two others, where the finger lay beside the nozzle | Repeat with 3 people |
| Double tap, far ray, pointing with an item, cap by pinch or closed hand, solid table and stone | Tests seen failing first | Friend: checklist, part 2 |
| ENTER text, bee farther and quieter, higher headset speed | Tests seen failing first | Listen; frame rate again |
| Decision by the AI: hands have no far ray at all, so also no teleporting by hand | `Everything_IsWithinAnArmsReach` counts on a visitor who steps up to the stone and leans 15 cm | Ughurlu: is that fine in the lab room? |
| Everything together | EditMode 307 of 307; PlayMode 344 passed, 0 failed, 22 skipped on purpose; scan passed; at most 37 draw calls and 390,255 triangles per eye. **The fixes were not checked on a Quest** | - |

Changed by hand (Ughurlu): ____

### Session 60 (2026-12-24): items as in real life, cap card in the last tone

Request by Ughurlu: "Is items at entry showromm pickable ? And also i think some of them wrong. Fix it if im right. And also i want the remove cap on last tone not first tone.
And are all items correct on tones. I feel like i saw naseberry twice. Make sure everything correct and looks like real one", then "Dont ask questions". Nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Notes and tones compared with shop pages that carry the perfume's notes: all eight are right. Shops differ on the base: some name vetiver, others crisp amber | `RealItemsTests` | Keep vetiver, or amber? |
| The table's four items replaced by the desert's models; the old ones were simpler and looked like other things | Test seen failing first; pictures before and after | Ughurlu: do they look real? |
| Naseberry: the halves lay 12 cm apart, one skin up, tinted yellow by the hint glow, so it looked like two fruits. Now together, in the same light, honey-brown flesh, weaker glow. Each half still counts by itself, as decided on 21 Dec | Test seen failing first; pictures | Ughurlu: look at it |
| Violets with round petals facing the visitor | Pictures | - |
| Two tests adjusted: the halves nearly touch, so their grab boxes may end up to 8 mm short (as for cedar, vetiver, musk); the table's texture is compared by its file | All EditMode tests | - |
| "Remove the cap." only in the last tone | Tests seen failing first | Risk: who never chooses BASE never sees it |
| Everything together | EditMode 304 of 304; PlayMode 323 passed, 0 failed, 22 skipped on purpose; scan passed; at most 37 draw calls and 390,255 triangles per eye. **Nothing checked on a Quest** | - |

Changed by hand (Ughurlu): ____

### Session 59 (2026-12-24): everything small before the Quest test

Requests by Ughurlu: "Fix all problems then we will push and wait for my friend to try on quest. And before that make screen recording as well", then "check everything
all codes possible. Make sure everything works". Done overnight without questions. Nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| The missed button press from 6.4: cause found in the XR toolkit (finger speed averaged over 20 frames; a tip exactly in the button's plane is lost); own fingertip component `FingerPoke` | Tests at 72 frames a second seen failing first (up to 15 of 20) | Quest: 5d |
| **OK on the start panel did not react to a fingertip after a digit** (a toolkit fault: it keeps the last button in mind while only one panel is on screen); found while filming | Traced frame by frame; also happens without the new component, so it is older; `StartPanelTouchTests` seen failing first | Quest: start of the checklist |
| Copy of the perfume card beside ENTER; a plain room around the start panel; lighter strip in the shade; smaller strip card; magnolia opens without the grey stage | Tests and pictures before and after | `Docs/review/2026-12-24/before_the_quest_test/` |
| Review of all code of the branch by three read-only AI agents; each finding was checked in the code before anything was changed | Fixed with a test seen failing first: a hand letting go pressed a button; naseberry effect coming back when leaving; magnolia sound stopping dead; a stall counted as resting. Fixed without a test of its own: two small memory allocations per frame, the error path for a full disk | - |
| Left open and written down: shader warm-up, two unlikely hand cases, `pause` row, warning for a used ID | - | Team: the last two change the data |
| Everything together | EditMode 301 of 301; PlayMode 323 passed, 0 failed, 22 skipped on purpose; scan passed; at most 37 draw calls and 388,575 triangles per eye. **Nothing checked on a Quest** | - |

Changed by hand (Ughurlu): ____

### Session 58 (2026-12-23 and 24): Phase 6.6, the boutique; before it the magnolia bud and the slab's right end

Request: two faults left from 6.5 (the closed bud looked like a grey crystal, dark slots at the slab's right end), then step 6.6 of
`Docs/prompts/phase-6-dry-run-fixes.md`. Ughurlu's "Yes" came through the session that coordinates this work. Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| A new closed bud of nine smooth, wrapped petals, built by a script (`Tools/Blender/build_magnolia_closed_bud.py`); no outside asset. The bud now fades over 1.7 s instead of 1 s | Test for the hidden petals seen failing first; the test for smooth faces passed before the change too, so it is only a guard; brightness measured; pictures of the opening | Ughurlu: `bud_*.jpg` in `Docs/review/2026-12-23/mojave_faults/`; Quest: 3p, 3q |
| Softer ledges on the slab (`SlabLedges`), light baked again | Test seen failing first; pictures from all sides | `slab_end_before_and_after.jpg` |
| Boutique: weaker table light, darker table and coasters, neutral labels | Test seen failing first; pictures | `Docs/review/2026-12-23/boutique/`; Quest: 3t |
| Wall: a fine dither in the shared shader (`PerfumeDither`) | Pictures with the colour steps made visible | Same pictures; Quest: bands or grain? |
| Survey: card stand, label plates and riser hidden; the riser lost its underside, which flickered in the table top | Test seen failing first; pictures | Same pictures |
| ENTER panel above the card (menu 6k) | Test seen failing first, three eye heights; its standing place was corrected afterwards, because the test's room shows all four bottles | Same pictures; Quest: easy to reach? |
| Two more of my tests corrected on the way: the slab test now measures across the outline, the bud test leaves out the side of the stalk, where the bud is open | Points that failed were looked at first | - |
| Search for the button press missed once in 6.4 | Tried in a throwaway test, one run each: a slow frame of 0 to 0.4 s still gave one click, one of 0.9 s gave none. So a very long stall could explain it, but nothing shows that one happened. Cause still unknown | - |
| Everything together | EditMode 299 of 299; PlayMode 290 passed, 0 failed, 22 skipped on purpose; scan: all checks passed; at most 37 draw calls and 388,575 triangles per eye. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 57 (2026-12-23): Phase 6.5, other faults in the Mojave world

Request: step 6.5 of `Docs/prompts/phase-6-dry-run-fixes.md`; Ughurlu: "Go with 6.5". Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Magnolia: darker petals, a brightest value in the shader (`_PetalShade`, `_Brightest`), a weaker glow, the halo behind the bud | Test seen failing first; brightness measured in pictures | Ughurlu: `Docs/review/2026-12-23/mojave_faults/`; Quest: is the pulse noticed? |
| Naseberry: a spring green that reaches the shrubs, differs from plant to plant and fades out (`PerfumeVegetation.shader`, profile) | Test seen failing first; pictures | Same pictures; Quest: noticed at once? |
| Slab: ledges behind and at both ends (`SlabLedges`); the top is unchanged | Tests seen failing first; the old top was measured before the change | Same pictures |
| Far plants: thinner over the last 30 m, coloured like the distance picture, deeper in the ground | Test seen failing first; pictures | Same pictures |
| Bark for the Joshua trees' trunks, drawn by a script (`Tools/Blender/build_joshua_bark.py`); no outside asset | Pictures; the first version looked like a giraffe's skin and was replaced | Same pictures |
| List of all sounds with their seconds, and one new listening file for the small sounds (`Tools/Art/mix_object_preview.py`); no sound changed | Lengths and loudness measured; when each plays was read in the code | **Ughurlu: listen and fill in `SOUND_LIST.md`** |
| `Capture_Faults`: the same views before and after | Run | - |
| Everything together | EditMode 294 of 294; PlayMode 286 passed, 0 failed, 21 skipped on purpose; scan: all checks passed; at most 37 draw calls and 387,523 triangles per eye. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 56 (2026-12-23): Phase 6.4, light on the mountains, and the smell strip's new place

Request: step 6.4 of `Docs/prompts/phase-6-dry-run-fixes.md`. Ughurlu saw drafts of the mountains and pictures of the strip's places; the go
("Yes make all needed changes and do whatever necessary") came through the session that coordinates this work. Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| New pictures of the distance for dawn, midday and sunset: sunlight, sky light and haze are rendered apart, so the haze takes the sky's own colour in each direction and the slopes keep their warm light (`Tools/Blender/build_mojave_ring.py`) | Drafts first; the possible causes checked one by one; brightness of slopes and ground measured in the review pictures; same draw calls and triangles | Ughurlu: `Docs/review/2026-12-23/mountains_and_strip/` |
| Sunset: extra warm light on the left-facing slopes ahead. The sun does not reach them like that; it is a small cheat | Same | Ughurlu: agreed; does it look right in the headset? |
| Paler horizon in the dawn sky (`Tools/Blender/build_mojave_sky.py`); the other two skies are unchanged | Files compared | Same pictures |
| The strip between bottle and tray in all four worlds (`k_PaperRest`, menu 5d), the Mojave's light baked again | Tests changed first and seen failing; pictures; 139 card cases measured again | Ughurlu: place A chosen; Quest: easy to reach? |
| Two tests adjusted to the new place: the aim card may be 35 degrees from the middle of the view (before 30), one test holds the bottle 3 cm higher | Card and bottle positions logged first | - |
| Review tools: drafts of the distance in the real scene, the ingredients' tint on the mountains (`Preview_Distance`, `Capture_RingResponses`) | Run | - |
| Everything together | EditMode 290 of 290; PlayMode 285 passed, 1 failed, 20 skipped on purpose; scan: all checks passed. `Measure_World`: at most 37 draw calls and 380,932 triangles per eye, as before. The failed one, `ASecondTouch_WithinAQuarterSecond` (left hand), missed its very first press once in the long run; it passed in three repeats. Cause not found; this step did not touch the buttons. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 55 (2026-12-23): Phase 6.3, cards, panels, survey, and open fixes

Request: step 6.3 of `Docs/prompts/phase-6-dry-run-fixes.md`, the open cap and tray shadow faults from the STATUS file, and Ughurlu's wish of 23 Dec that the cap card
waits 30 s. His go ("fix all problems so far, and go", "add more agents", "30 seconds", "record new test video when it is done") came through the
session that coordinates this work. Several agents drafted parts, another agent reviewed the changes. Nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Pictures of the smell strip at three other places; the strip itself has not moved | Free angle to the tray, bottle and panel measured for three eye heights | Ughurlu: choose, `Docs/review/2026-12-23/strip_places/choice_now_A_B.jpg` |
| Buttons for the index fingertip only: once per touch, 0.25 s block, visible press, click (`FingerButton`, `ButtonClick`); the start, ENTER and survey panels at 50 cm | Tests with the rig's own finger point, left and right | Friend with the Quest: `Docs/QuestChecklist_APK1.md`, part 5. Nobody has listened to the click |
| Survey: 14 mm between answers (before: 5.6 mm), 12 mm between rows; questions, order and codes unchanged | Every table measured in a test; pictures before and after | Kripa: `Docs/review/2026-12-23/cards_and_survey/survey_after_*.jpg` |
| Two dots that show the pressing point and the tracked fingertip (`FingerReadout`, menu 6i, off for participants) | Test | Quest: how far apart are they? |
| The cap waits 2 s when its hand is lost and no longer goes through the glass (`PerfumeCap`) | Tests: high fall, moving bottle, turning bottle | Checklist 3b |
| A grab zone round the thin strip (`TestPaper`, `HandReach`) | Tests: strip, bottle and tray items each keep their own grabs | Quest: easy to take? |
| One card at a time, in a free place, bigger text on a darker board (`WorldCard`, `CardClearance`); new strip words "Want to smell it? Pick it up." | Tests; 139 cases measured before and after: two cards at once in 24 cases before, in none after | Ughurlu: `Docs/review/2026-12-23/cards_and_survey/`; Quest: readable? |
| The shadow on the tray leaves with a lifted ingredient (`TrayShade`; only the Mojave has such trays) | Tests on every ingredient, each tone, each hand | Checklist 3s |
| "Remove the cap." shows only from 30 s after arriving, and never again once the strip was sprayed (`SprayHintCard`); same in all four worlds | Tests | Team: is 30 s right? Checklist 3r |
| Fixes from the agent review: a bottle moved into a hanging cap pushes it ahead; a resting finger that trembles presses once; no log errors when a hand reaches near the rock | Each with a test that failed before | Checklist 2b, 5b |
| A new test film (`Docs/review/2026-12-23/phase6_3/`, MP4s not in git): 2:04, with the app's sound. The hands are invisible and the finger is a plain stand-in | Pictures at several moments, length, sound level | Ughurlu: watch it |
| The frame-cost script works again (`Docs/perf/frame_cost_2026-12-23.md`): its test hand had vanished with the showroom | Run | - |
| APK 1 with 6.0 to 6.3 and the readout on | Built without errors; not started on a Quest | Friend: `Docs/QuestChecklist_APK1.md` |
| Everything together | EditMode 290 of 290; PlayMode 286 passed, 0 failed, 18 skipped on purpose; scan: all checks passed. `Measure_World`: at most 37 draw calls and 380,932 triangles per eye. Not checked on a Quest | - |

Known limits: a card can still cover the edge of the tray (4.5 degrees at most) and a sliver of the held cedar (0.2 degrees). While the
bottle is aimed from close by, the aim card can stand over most of the tray (film, 0:46).

Changed by hand (Ughurlu): ____

### Session 54 (2026-12-23): Phase 6.2, every ingredient can be picked up

Request: step 6.2 of `Docs/prompts/phase-6-dry-run-fixes.md`; Ughurlu saw the plan and the five card texts and said "go, exact boxes" (instead of the
brief's 50 mm minimum). Another agent reviewed the changes. Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Five more ingredients cut out of the still life, movable, with a hint glow and a card each; card texts written by the AI, approved by Ughurlu before building | Tests with stand-in hands, left and right; pictures before and after | Friend with the Quest: checklist 3s |
| Four ingredients on the boutique table movable; ENTER puts a held one back (menu 6j) | Same; the ENTER test fails with that code switched off | Checklist 3s |
| Boxes that follow the shape, neighbours kept apart (menu 5e); same step for teammates' worlds (menu 5f) | Tests on every item in every world; stretched and mirrored models | Teammates: `Docs/AddYourPerfume.md` |
| After the review: the hand sees every box within reach (`HandReach`); before, it could take the vetiver when it touched the cedar | The rig's own hand put at all 63 boxes: 1 to 2 wrong before, 0 after | Checklist 3s |
| `boutique` or `world` in the fifth data column | Tests that read the written file; one practice visit | Team: count only rows with `world` |
| Hint glow of ambrette, sandalwood, violet and vetiver halved after the AI saw that it hid their colours | Pictures | Ughurlu: `Docs/review/2026-12-23/every_ingredient/` |
| Everything together | EditMode 294 of 294; PlayMode 219 passed, 0 failed, 15 skipped on purpose; scan: all checks passed. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 53 (2026-12-23): Phase 6.1, spraying with one hand

Request: step 6.1 of `Docs/prompts/phase-6-dry-run-fixes.md`; Ughurlu saw the plan and said "go" (with a fifth data column), then asked for a more
realistic spray and for boxes exactly as big as the items. Agents drafted the card and the data column, another agent reviewed everything. Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Hold without the index, settle, one-hand press, test readout (`OneHandPress`, `IndexPressDetector`, `HandSettings`, menus 6h and 6i) | Tests with stand-in hands; the same tests against code broken on purpose | Friend with the Quest: checklist 3, the values are first guesses |
| After the review: squeezing the bottle, a finger in the air and a tracking jump no longer spray; a teammate's plain mist still shows | New tests that failed before the fixes | Quest: readout file |
| Aim card: new words, extra line after 10 s, moves off the strip (`SprayHintCard`, `CardClearance`) | Tests at three eye heights | Checklist 3l |
| Fifth column `detail` in the session file | Tests that read the written file | Team: update any script that reads the files |
| New mist (`SprayMist`, menu 4d) | Pictures in three tones, before and after; tests | Ughurlu: `Docs/review/2026-12-23/spray_new_close.jpg`; frame rate on the Quest |
| Boxes as big as the items (menu 5e) | Tests that failed before | Quest: are strip and thin ingredients still easy to take? |
| Everything together | EditMode 282 of 282; PlayMode 198 passed, 0 failed, 14 skipped on purpose; scan: all checks passed. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 52 (2026-12-23): Phase 6.0, five bugs

Request: `Docs/prompts/phase-6-dry-run-fixes.md`, step 6.0; Ughurlu saw the plan and said "go", then asked for several agents. Three agents drafted the
fixes, a fourth reviewed them. Nothing pushed; no new APK.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| A press on the cap no longer sprays (menu 4c, scan check) | New tests that failed before each fix, with the stand-in hand on the rig's left and right hand | Friend with the Quest: checklist 3, 3b |
| One "hand lost" rule for bottle, strip and ingredients (`TrackedHand`) | Same | Quest: hide a hand that holds an ingredient |
| A cap let go at the nozzle slides off; a cap that lies safely stays there (`PerfumeCap`, `CapRules`) | Same; three extra tests checked against code broken on purpose | Checklist 3b |
| A running smell or an opening flower may finish at 240 s, 5 s at most (`SessionManager`, `WorldRig`) | Same; `world_end` read from the file | Team: `world_end` can now be up to about 245 |
| Everything together | EditMode 209 of 209; PlayMode 159 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 51 (2026-12-23): Phase 5.7, final check

Same request as session 48. Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Last fixes to the world (two stones, flower shadows, one grass tuft) | Stills; `art-reviewer` agent on the version before | Ughurlu: `Docs/review/2026-12-23/phase5_7_final/` |
| Menu "Assemble World From Folder" (`PerfumeSetup.Assemble.cs`, `WorldSources.cs`) and its guide in `AddYourPerfume.md`, with the world quality bar | An example folder, built twice; new tests | Teammates: try it with your own files |
| New APK, before and after sheets, filmed visit | EditMode 200 of 200; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit. Not started on a Quest | Friend with the Quest: checklist |

Changed by hand (Ughurlu): ____

### Session 50 (2026-12-23): Phase 5.6, sound

Same request as session 48. Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Wind beds per tone, footsteps on sand and gravel, far raven, bee (`Tools/build_mojave_sounds.py`; sources in `CREDITS.md`) | Loudness, loops and clipping measured; **not listened to** | Ughurlu: listen to `Docs/review/2026-12-23/sound_preview/` |
| Shared player for steps and calls (`WorldSounds.cs`, `StepRules.cs`), in all five world scenes | EditMode 198 of 198; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; a filmed visit with the same logged events. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 49 (2026-12-23): Phase 5.5, the ghost flower

Same request as session 48. Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| The ghost flower: models and picture (`build_ghost_flower.py`), shader (`PerfumeGhostFlower.shader`), placement (`PerfumeSetup.GhostFlower.cs`) | Stills from the standing spot and close by in three tones, photos of the real plant, `art-reviewer` agent on the first version | Ughurlu: `Docs/review/2026-12-23/phase5_5_ghost_flower/`. Does it look like the flower you had in mind? |
| Corrections to 5.4: more trees, darker granite, grass in clumps, twigs on the floor | The same stills | - |
| The AI's own mistakes on the way: petals like white paper; sand heaped round twigs on the flat floor (found by a test) | Stills, EditMode test | - |
| New test: the flowers' places | EditMode 186 of 186; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; a filmed visit with the same logged events. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 48 (2026-12-23): the rest of Phase 5.4

Ughurlu, going to sleep: do the remaining phases without questions, with the recommended option each time. Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| More and more varied grass, clearings, two taller Joshua trees, greyer granite, one light for each cobble (`convert_flora_rules.py`, `PerfumeSetup.MojaveLand.cs`) | Stills all round in three tones, `art-reviewer` agent, draw calls and triangles counted | Ughurlu: `Docs/review/2026-12-23/phase5_4_finish/` |
| Repaired bark on four Joshua trees, uneven shrub feet (`retouch_mojave_flora.py`) | Texture coordinates listed ring by ring, enlarged stills | - |
| The AI's own mistakes on the way: a first bark repair that made stripes; a first thinning that showed more bare ground | Stills after each build | - |
| No new unit tests | EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; a filmed visit with the same logged events. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 47 (2026-12-23): four fixes after Phase 5.3

Ughurlu: "Fix all four", then, going to sleep, all remaining phases without questions. Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Darker, bluer dawn mountains; rougher boulders with a granite picture of their own; paler pebbles with one light each; real plants instead of flat cards up to 34 to 50 m | Stills all round in three tones, colour distance to the look target, `art-reviewer` agent, draw calls and triangles counted | Ughurlu: `Docs/review/2026-12-23/four_fixes/` |
| The AI's own mistakes on the way: granite first too orange, then too pale, then like clay; pebbles first black, then gold | Stills after each build | - |
| No new unit tests | EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; a filmed visit with the same logged events. Not checked on a Quest | - |

Changed by hand (Ughurlu): ____

### Session 46 (2026-12-23): the picture ring and the low boulders go into the world (Phase 5.3 done)

Ughurlu: "Go ahead" (low boulders without the left one, and the picture ring). Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| The far background as a picture ring in three tones (`build_mojave_ring.py`, `Perfume/DistanceRing`, `RingMesh`, `RingMaterial`); the old mountains and the old rock wall removed | Stills all round from the middle and the edge of the floor in three tones; `art-reviewer` agent; a filmed visit; draw calls, triangles and textures counted | Ughurlu: does the distance convince you in each tone? |
| Two groups of low granite boulders; new crowns for all nine Joshua trees (`build_joshua_crowns.py`); stonier soil with real pebbles, also on the teleport floor | The same stills and agent, one correction round | Ughurlu: the crowns and pebbles were placed without a preview for you. Keep them? |
| Found and fixed: the dark patch that looked like the slab's shadow was the small rock's shadow, put at the standing spot by a wrong position in the shared template (all four worlds) | Stills from the edge of the floor | - |
| The AI's own mistakes, found and fixed: a first gravel that looked like printed flecks, then smooth sand with black pebbles | Stills after each build | - |
| New tests: the ring's pictures and suns, nothing left behind the ring, pebbles flat and away from the visitor | EditMode 185 of 185; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Changed by hand (Ughurlu): ____

### Session 45 (2026-12-23): alternatives to the rocks behind the visitor, second ring, three fixes

Ughurlu: "fix the problems, and also i dont like rocks behind offer good solution, then we will choose what to move with". Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Three alternatives to the rocks: open desert, low granite boulders, a boulder hill (`build_mojave_granite.py`). Not in the world | Built and photographed in the same views as today's rocks; triangles and draw calls; `art-reviewer` agent | Ughurlu: choose one (`Docs/review/2026-12-23/behind_and_ring/`) |
| Second version of the midday picture ring. Not in the world, files only on Ughurlu's Mac | Same views, before and after; `art-reviewer` agent | Ughurlu: ring or mountain meshes? |
| Warmer sunset ground; dead leaves and bark stay brown in the naseberry response | Stills in three tones, colour distance to the look target, a filmed visit with the same logged events | - |
| No new unit tests | EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose; scan: all checks passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Changed by hand (Ughurlu): ____

### Session 44 (2026-12-23): four fixes and the distance prototypes (Phase 5.3)

Ughurlu: "Fix all, and go to next phase, add more agent". Interactions, timings and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Four new Joshua trees (`build_joshua2.py`, `pack_joshua_far.py`), closed edges of the rock face (`close_rock_edges.py`), softer naseberry green, darker "Look around" card, calmer gravel, warmer shade at sunset, grass in groups | Stills of six views in three tones after every build; `art-reviewer` agent before and after the corrections; a filmed visit; draw calls, triangles and textures counted | Ughurlu: the four trees were placed before you approved their preview. Keep them? |
| Two prototypes for the far background at midday: improved mountain meshes, and a pre-rendered picture ring with the shader `Perfume/DistanceRing`. Neither is in the world | The same six views of each, from the middle and the edge of the teleport floor; triangles, draw calls and texture memory; `art-reviewer` agent | Ughurlu: choose one (`Docs/review/2026-12-23/phase5_3_distance/`) |
| The AI's own mistakes, found and fixed: a first film with the old naseberry colours (profile not updated), dark dashes beside far trees (pictures too close to a dark tile), wide trees that shaded the slab at sunset, tufts slightly over 20 cm | Stills, reviewer agent, EditMode test | - |
| No new unit tests; one new picture test, `Preview_Distance` | EditMode 182 of 182; PlayMode 125 passed, 0 failed, 13 skipped on purpose (one more: the new `Preview_Distance`); scan: all checks passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Five helper agents (ring, mountains, rock face, trees, shader) worked in their own folders under `Art/`; the lead session put their parts into the project.

Changed by hand (Ughurlu): ____

### Session 43 (2026-12-22 and 23): low shrubs, tall trees and stonier ground (part of Phase 5.4)

Ughurlu: "Fix all, and i don't want it just to look like sahara dessert", then "a bit busier more plants more trees, more taller ones. Ground is seen a lot". Interactions, cards and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Four low shrubs, four grass tufts and new Joshua tree crowns (`build_mojave_shrubs.py`), three branches (`build_mojave_twigs.py`) | Preview pictures; Ughurlu approved the four shrubs before they were placed | Ughurlu: the Joshua crowns and the tufts on the teleport floor were not shown beforehand. Keep them? |
| Denser planting, 19 tall trees placed by hand, gravelly ground, the open points of 5.2 | Stills of six views in three tones after every build; `art-reviewer` agent on several rounds, not on the last one; draw calls, triangles and textures counted; a filmed visit with the same logged events as before | Ughurlu: look at `Docs/review/2026-12-22/phase5_4_shrubs/` |
| The AI's own mistakes, found and fixed: tufts that looked like cushions, dark holes in the crowns, front trees made shorter instead of taller, a stone 2.5 cm on the teleport floor | Reviewer agent, close-ups, and the test for the clear floor | - |
| Tests for the plant cover and the tufts | EditMode 182 of 182; PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan: all checks passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Changed by hand (Ughurlu): ____

### Session 42 (2026-12-22): Phase 5.1 fixes and Phase 5.2, ground and slab

Ughurlu asked to "fix all and continue": the five open points of 5.1, then 5.2. Positions, interactions, cards and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Five fixes: peach dawn light, morning mist, label no longer washed out, midday clouds and haze, neutral naseberry light | Stills and colour measurements; a filmed visit; EditMode 176 of 176 | Ughurlu: look at the first commit |
| New ground (textures by `build_mojave_ground.py`, shader `Perfume/Terrain`), more small stones with sand drifts, new slab shape and stone, sand skirt | First build and three tuning rounds with stills and colour measurements; `art-reviewer` agent twice; a filmed visit; draw calls, triangles and textures counted; scene positions compared before and after | Ughurlu: look at `Docs/review/2026-12-22/phase5_2_ground/` |
| A mistake of the AI's own, found and undone: the new slab became solid by accident, and the held bottle knocked against it while spraying the strip. The slab is "not solid" again, as since Phase 4 | Caught by PlayMode and the filmed visit; cause confirmed in the scene files; the spray test and the film pass again, with the same logged events | Ughurlu: is "hands pass through the slab" what you want? |
| Three twigs, prepared but not placed (`build_mojave_twigs.py`) | Preview picture | Ughurlu: approve or refuse |
| Test `GroundAndSlabTests`; the scan's triangle limit raised to 500k for the Mojave only, as decided for Phase 5 | EditMode 180 of 180 (new: `GroundAndSlabTests`, 4); PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan: all checks passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Changed by hand (Ughurlu): ____

### Session 41 (2026-12-22): Phase 5.1, light, sky and colour

Ughurlu chose the skies: Klippad, Kloofendal, and Kloppenheim "for clouds just with amber". Interactions, cards and data are unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Three graded 4096 x 1024 skies, new sun, ambient light, fog and ground values, shadows baked again, new bottle reflections | Three tuning rounds with stills and colour measurements (10 of 12 colours closer to the target); a filmed visit with all three ingredient responses and the same logged events; `art-reviewer` agent after rounds 2 and 3 | Ughurlu: look at `Docs/review/2026-12-22/phase5_1_after/` |
| Test `SkySunTests`: each sky's sun stands where the light comes from; the scan allows 4096 for the three skies only | EditMode 176 of 176; PlayMode 125 passed, 0 failed, 12 skipped on purpose; scan passed. Not checked on a Quest | Ughurlu: agree with the open points? |

Changed by hand (Ughurlu): ____

### Session 40 (2026-12-22): Phase 5.1, seven skies to choose from

Ughurlu asked to see all seven skies behind the scene before the light is matched to any. The world itself is unchanged; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `build_mojave_sky.py` reworked: 4096 x 1024, only real land removed, soft band, one proposed sun height per sky | AI looked at every sky behind the scene; reviewed by the `art-reviewer` agent, whose two sun faults were then fixed | Ughurlu: choose one sky per tone |
| Test `Preview_Skies`, pictures, shadow lengths and texture memory in `Docs/review/2026-12-22/phase5_1_skies/` | Today's skies, photographed the same way, give the same colours as the baseline; shadow lengths and memory are computed | Ughurlu: agree with the sun heights? |

Changed by hand (Ughurlu): ____

### Session 39 (2026-12-22): Phase 5.0, baseline of the world

Ughurlu asked for Phase 5.0 only. No app code, scene or asset changed; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| "Before" stills of all tones and views | AI looked at the sheets; reviewed by the `art-reviewer` agent | Ughurlu: look at the three sheets |
| `Tools/sample_look_colours.py`: measures the front view's colours against the look target | Gives nearly the same values as Ughurlu's own samples on the 19 Dec stills | Ughurlu: are the four areas the right ones? |
| `Docs/perf/phase5_baseline.md` and the measuring checklist for the Quest | Counts from `Measure_World`; Meta's numbers read on its page; checklist not tried on a headset | Friend: run the checklist |
| Hand fix of `f34ce27` confirmed | `HandVisualTests` fails on the scene from before the fix and passes on the current one | Friend: hands on the Quest |

Changed by hand (Ughurlu): ____

### Session 38 (2026-12-22): the hands no longer log errors

Ughurlu asked to fix the hand errors of Session 37. Nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Ten objects of the XRI sample (five per hand) switched off in Core, by the rig builder and the new menu 6g. They tint colours our hand material does not have, so they showed nothing and logged errors on every frame | Two new tests, which failed before the fix; the scene file changed in those ten switches only; then all tests and the scan | Ughurlu: do the hands look the same on the Quest? |
| Development APK, 95.4 MB (not in git) | Build log and contents of the file; not started on a Quest | Friend: headset checklist in STATUS |

Changed by hand (Ughurlu): ____

### Session 37 (2026-12-22): APK and a filmed visit

Ughurlu asked to try the build and look for bugs. No app code changed; nothing pushed.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Development APK, 95.4 MB (not in git; the APK of 20 Dec is kept beside it) | Build log, contents of the file; not started on a Quest | Friend: headset checklist in STATUS |
| `WorldReview.Record_MojaveInteractions`: films a visit with every interaction, with 28 stills and the session file | Run once: no errors in the log; AI looked at the stills | Ughurlu: watch the film |
| Two bugs described in STATUS (Known): errors from the hands on every frame, aim card in front of the strip | The hand errors were counted with a throwaway test, since removed; the card is visible in still 04 | Ughurlu: decide on the fixes |

Changed by hand (Ughurlu): ____

### Session 36 (2026-12-22): motes end with their tone

Ughurlu asked to fix the flaw the tests of Session 35 had found. Nothing pushed; no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `IngredientResponses`: a response that fades out starts no new motes, so the naseberry's and magnolia's last ones are gone after the 1 s fade (before: up to about 2 s). Shared code, so the same in every world | Two new EditMode cases and two stricter PlayMode tests, which failed before the fix; then all tests and the scan | Ughurlu: look at the change of tone on the Quest |

Result: EditMode 172 of 172 passed; PlayMode 124 passed, 0 failed, 10 skipped on purpose; scan: all checks passed.

Changed by hand (Ughurlu): ____

### Session 35 (2026-12-22): tests for the features of 21 Dec

Ughurlu asked for tests of what was committed on 21 Dec without any. Only test files changed, no app code; nothing pushed; no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Naseberry (4 PlayMode tests): a glow and card per half, the response only after both, only at dawn, the look-around card once | The app code was broken on purpose in 12 places and restored: each of the 15 new PlayMode tests failed when its feature was broken; then all tests and the scan | Ughurlu: do the tests say what you want the app to do? |
| Magnolia (3): opens once in about 4 s, card and response wait for the open flower, the response is over once midday is left | Same | Ughurlu |
| Spray cards (2): cap card, aim card, strip card, one at a time | Same | Ughurlu |
| Return (5, and 1 for the time limit): both hands empty at once, cap on, strip on its stone, bottle home | Same | Ughurlu |
| 16 EditMode cases for the rules behind them | Run with all tests; not checked by breaking the code | Ughurlu |

Result: EditMode 170 of 170 passed; PlayMode 124 passed, 0 failed, 10 skipped on purpose; scan: all checks passed. Found on the way: the last motes of a tone's response end up to about 2 s after the tone is left, not 1 s (STATUS, Known).

Changed by hand (Ughurlu): ____

### Session 34 (2026-12-22): the 19 failing tests

Ughurlu asked to fix the failing tests. The AI looked for the cause of each first: all 19 were tests that still described the app
before the changes of 21 Dec. Only test files changed, no app code; nothing pushed; no APK built.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Cedar tests (10) find the cedar by name; they took the first ingredient in the scene, now sometimes a naseberry half or the magnolia | Affected tests alone, then all tests and the scan | Ughurlu: look through the diff |
| Card tests (6) expect what the builder makes now: three spray cards per world, and in Mojave one card per ingredient piece plus the look-around card, each in its own tone | Same | Ughurlu |
| Cedar glow test (1): limit from below 0.2 to 0.2–0.4, after the glow was raised to 0.30 on purpose (commit 7ddd5b1) | Same | Ughurlu: is 0.4 the right upper limit? |
| Return tests (2): the hand is emptied at once, the cap is on, the bottle floats home, a new pick-up brings the prompt (commit c381314); before, the bottle had to stay in the hand | Same | Ughurlu |
| Gaze test that failed now and then: the head's tracked pose driver is off during the test | Same | Ughurlu |

Result: EditMode 154 of 154 passed; PlayMode 109 passed, 0 failed, 10 skipped on purpose; scan: all checks passed.

Changed by hand (Ughurlu): ____

### Session 32 (2026-12-21): return reset, brighter cues, cap card

Ughurlu asked for four changes: reset on return, a brighter bud, a brighter hint glow, and a card after the bottle is picked up.
In Step 0 the AI described the reset, the values, and the card, pointed out that the showroom and the world are both loaded
during the return's dissolve (never two worlds), and that the card's "place the perfume on the table" contradicts the spray
flow; it proposed "Remove the cap." and the aim card's place above the bottle; Ughurlu said "go". Commits: return reset, bud
glow with a hint halo, brighter hint, cap card, docs; nothing pushed; no APK built. **No EditMode or PlayMode tests were run,
at Ughurlu's request** (the tests simulate interactors; the bottle, cap and strip need real hands).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Return reset (PerfumeSession, PerfumeBottle, PerfumeCap, TestPaper, SprayGuard, PressToSpray), hint halo shader and builder, glow strength in BaseIngredient, HintPulse floor, profile fields haloColor and capHintText, cap card kind and builders in all world scenes | Compile; menus 3e, 5a and 5 twice; scan; Play mode state read-outs (return, card rule, glow strengths); seven Editor stills | Ughurlu: headset check 3r, tune values |

Found in its own work: emission alone did not make the pale bud read from the standing spot, so the halo was added (as allowed
in Step 0) and strengthened once (0.55 -> 0.9, 16 -> 20 cm) after a still. The halo material first used the world group and
failed the scan (spawn-group content must use its reveal group); it now takes the bud's group. One builder run happened while
Play mode was still on (no effect, errors in the log); the AI stopped Play mode, reverted XRI sample materials that Play mode
had touched, and ran everything again. The survey hides the bottle on return (unchanged), so the "after return" still shows the
bottle only because the AI made it visible for the still. A held bottle now writes a `release` row after `world_end`.

Changed by hand (Ughurlu): ____

### Session 31 (2026-12-21): magnolia petal split

Ughurlu asked for the magnolia to open petal by petal, with the crossfade kept behind a switch. In Step 0 the AI inspected the
model (9 petals of two shells each, separate loose parts, a clean base each, three rings of three; one material) and proposed
the split, order, closed angles from the bud, the bud glow fading with the bud, and the scrub menu; it asked two questions
(stamens grow from the bud's size, not stay still; the pieces give way to the one open model at the end); Ughurlu said "go"
to both. Commits: Blender split, petal bloom with the switch and scrub, docs; nothing pushed; no APK built. **No EditMode or
PlayMode tests were run, at Ughurlu's request** (the tests simulate interactors; the pick-up needs real hands).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `build_magnolia_petals.py` and 11 piece models, IngredientBloom PetalSplit mode and piece poses, glow fade-out in BaseIngredient, builder `AddBloomPieces` (closed pose fitted from the bud), Bloom Scrub menu, scan change | Blender script twice; compile; menus 3e and 5a twice; scan; vertex and fit checks in the builder; Play mode state read-outs; six Editor stills | Ughurlu: headset check 3q, compare with Crossfade |

Found in its own work: Blender writes new time stamps and ids into each FBX, so the script now writes a piece only when its
geometry digest changes. The scan failed on scene triangles (150,556 > 150k) because it summed the bud, the open flower and the
pieces, which are never shown together; it now counts the pieces once with the open flower (the AI changed a check, so the
reviewer should look at it). Mesh asset names had spaces; renamed. The user's default was "6 to 9 petals in an outer and an
inner ring": the model has 9 in three rings, kept as they are.

Changed by hand (Ughurlu): ____

### Session 30 (2026-12-21): magnolia, midday

Ughurlu asked for the midday magnolia: a glowing bud that opens when a closed hand picks it up, a card, and effects and sounds
at midday only. The AI explained the plan first (Step 0: crossfade between two models, not petal by petal); Ughurlu said "go".
Commits: bud and open flower models, closed-hand pick-up and glow, bloom crossfade, card, effects and sounds, visit record and
CSV rows (data dictionary), docs; nothing pushed; no APK built. **No EditMode or PlayMode tests were run, at Ughurlu's request**
(the tests simulate interactors; the pick-up needs real hands, which Ughurlu tests on the Quest).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Blender script and three magnolia models, bloom shader variant, IngredientBloom, card condition, once-only response with a loop sound, three generated sounds, builder wiring | Compile; shader check; menus 3e and 5a twice; scan; states and CSV rows read out in Play mode; frozen bloom stages; six Editor stills | Ughurlu: headset check 3p, listen to the sounds, tune values |

Found in its own work: the first bud leaned the wrong way (axis taken from the stalk) and was open at the top; fixed in the
Blender script. The builder first destroyed a mesh before using it (MissingReferenceException in 5a); reordered. The scan
caught a material copy made in Start instead of Awake; moved. With the open flower growing only from 85% the bloom read as a
plain cross-fade; it now grows from 45%. Chosen differently from the plan: the gold centre light is shader emission, not a
quad; the effects end for the visit when midday is left (Ughurlu's "effects only while Heart shows" read together with "no
effects after coming back").

Changed by hand (Ughurlu): ____

### Session 29 (2026-12-21): naseberry look-around card

Ughurlu repeated the two-halves task with one addition, a look-around card. The AI pointed out in Step 0 that the halves,
record, response, sound and Top limit were already committed (Session 28) and that only the card was new; it proposed timing,
place and edge cases; Ughurlu said "go". Commits: look-around card, card made larger, docs; nothing pushed; no APK built.
**No EditMode or PlayMode tests were run, at Ughurlu's request** (the tests simulate interactors; the halves and the card's
timing need real hands, which Ughurlu tests on the Quest).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Follow-up kind of IngredientCard, profile fields, once-per-visit flag, builder card, scan check | Compile; menus 3e and 5a twice; scan; timings read out in two Play mode runs; eight Editor stills | Ughurlu: headset checks 3n and 3o, tune values |

Found in its own work: the scan's "one card per ingredient" check counted the new card as a second held card and failed;
it now skips follow-up cards, which get their own check. The first card (30 x 8 cm, 9-11 pt) read too small from about
1 m in the still; enlarged to 42 x 11 cm, 12-14 pt. The AI read "appears anyway if the visitor holds nothing for 10 s" as
"at the latest 10 s after the response starts"; Ughurlu may want it differently.

Changed by hand (Ughurlu): ____

### Session 28 (2026-12-21): naseberry, two halves

Ughurlu asked that each naseberry half glow and count on its own, and that the response come only after both halves, clearly
noticeable. The AI explained the plan first (Step 0); Ughurlu said "go". The AI kept the radius at 7.8 m (7 m holds only three
of the six plants Ughurlu listed) and said so. Commits: two halves with their own glow and card plus the visit record (one
commit, since the glow needs the per-half record), response after both halves, distinct sound, data dictionary, Top limit and
mote size, docs; nothing pushed; no APK built. **No EditMode or PlayMode tests were run, at Ughurlu's request** (the tests
simulate interactors; the halves need real hands, which Ughurlu tests on the Quest).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Per-half record and glow, response after both halves (plant saturation, light, motes among plants), Naseberry_Bloom sound | Compile; shader check; menus 3e and 5a twice; scan; state read out in Play mode; ten Editor stills | Ughurlu: headset check 3n, tune values |

Found in its own work: with two halves the motes were emitted twice per frame and the sound would have played from both
halves; both fixed (once per ingredient, sound from the held half). The motes at 3.5 cm were barely visible 6 to 8 m away in
the stills; now 7 cm. A helper in the still script passed its argument wrongly once, so the first set of stills showed half A
not picked up; they were all retaken. The glow is still very faint in the stills; left for the device test.

Changed by hand (Ughurlu): ____

### Session 27 (2026-12-21): naseberry, top tone only

Ughurlu asked for the naseberry response (dawn only). The AI first checked the plant list: within 7 m stood three plants,
not the six Ughurlu named; it proposed 7.8 m for those six, and a slightly brighter, warmer sky; Ughurlu chose both and said
"go" (and had the earlier plant-check files committed first). Commits: profile and card, glow and pick-up, plants revive, tone
limit, light and motes, stronger plant tint, docs; nothing pushed; no APK built.
**No EditMode or PlayMode tests were run, at Ughurlu's request** (the tests simulate interactors; the pick-up needs real
hands, which Ughurlu tests on the Quest).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Naseberry halves as ingredients, response with tone limit, plant feet in UV3 and the vegetation tint, gold motes, chime | Compile; shader check; menus 3e and 5a twice; scan; UV3 feet; eight Editor stills | Ughurlu: headset check 3m, tune values |

Found in its own work: the first plant tint (0.85/1.2/0.68 at 60%) hardly changed the plants in the dawn stills; a forced
all-green test showed the shader worked, and three strengths were compared before choosing 0.8/1.8/0.5 at 85%. A 5a rerun
gives the scene new file IDs only; the scene was restored, since nothing in it changed. The hint glow is very faint in the
stills (as the cedar's); left for the device test. Not checked: anything on a Quest, and no automated test.

Changed by hand (Ughurlu): ____

### Session 26 (2026-12-21): spray flow, revised

Ughurlu revised the flow: the strip stays on its stone, the visitor aims the bottle at it, card 1 asks to aim and press with
the free hand's index, card 2 asks to pick up the damp strip. The AI explained its plan (hit from the nozzle, keep 0.2 m and
25°, card 2 not again after the first pick-up, delete the flight and its tests); Ughurlu said "go". Commits: card 1, hit and
flight removed, card 2, docs; thumb press was already off (Core unchanged); nothing pushed; no APK built.
**No EditMode or PlayMode tests were run, at Ughurlu's request** (the tests simulate interactors; this flow needs real hands,
which Ughurlu tests on the Quest).

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Two-card `SprayHintCard`, hit from the nozzle along the mist, flight removed, builder `EnsureHintCard` | Compile 0 errors; menus 5 and 6e twice; three Editor stills | Ughurlu: headset check 3l, maybe widen range/angle |

Found in its own work: the previous session's flight had to come out again; Perfume2-4 kept three unused flight fields
until the card 2 run re-saved them. In the stills card 1 floats over the strip while aiming and card 2 overlaps the cedar
tray; not changed (not asked), left for the device test. Not checked: anything on a Quest, and no automated test.

Changed by hand (Ughurlu): ____

## Problems the AI found in its own work and fixed

| Date | Problem | How it was found | Fix |
|---|---|---|---|
| 11-16 | Catalog reference empty after opening the scene | Validator reported 0 vials | Load the catalog after opening the scene |
| 11-16 | Baked scenery meshes invisible | Empty preview still | Choose the mesh index format before combining |
| 11-16 | Demo tutorial's last step could not be completed | PlayMode test timed out | Unlock the stations when the tutorial starts |
| 11-16 | Dark glass reflections looked like bright panels | Preview still | Darker reflection cubemap, lower smoothness |
| 12-07 | Box colliders of cap and bottle could push each other | Review of the collider change | Cap ignores the bottle's colliders (`PerfumeCap.IgnoreBottleColliders`) |
| 12-07 | Teammate guide guessed teammates' names | Own review | Replaced with placeholders |
| 12-08 | Two rows in `STATUS_MojaveGhost.md` still said the rock and a drop leave the world | Documentation audit | Corrected |
| 12-08 | Restoring `Assets/Materials` while an identical moved copy (`Assets/_Project/ESSENCE/Materials 1`, untracked) still existed made Unity give the restored files new GUIDs | `git diff` of the `.meta` files after Unity opened the project | Put the committed files back and moved the duplicate out of the project as a backup |
| 12-10 | World scenes did not load in Play mode or in the PlayMode tests unless the perfume build profile was active, which is not the case in a fresh clone | 10 PlayMode failures with no profile active | In the Editor worlds load by path; builds still use the profile's scene list, which the scan checks |
| 12-10 | A bottle set down on another slot's empty riser took that slot, so the other bottle had nowhere to return | Stress test | Each riser accepts only its own bottle (`PerfumeBottle.RiserTakes`) |
| 12-10 | A bottle dropped right after ENTER went back onto the hidden table riser and hung in the air inside the world | Stress test | No riser accepts a bottle while a world shows; the drop goes to the rock |
| 12-10 | Putting the active bottle straight back on its riser left the bottle in the other hand without an Enter prompt | Stress test | The bottle still in hand takes over (`PerfumeSession.TakeOverHeldBottle`) |
| 12-10 | A world preload that was never used (bottle hovered, ENTER not pressed) blocked the next scene load and hung the test run | The test run stopped logging | The tests release the preload before reloading the room (`PerfumeWorldManager.DropPreload`) |
| 12-10 | **8 Build Quest APK** built the perfume tryout with the ESSENCE app id and name when the perfume build profile was not active beforehand (a fresh clone), so installing it replaced the ESSENCE app on the headset | Installing on the Quest 3: the install log named `com.tum.mgthn0183.essence` | The build menu always applies the perfume identity and fails if it was not applied; the ESSENCE app was reinstalled on the headset from `Builds/Essence.apk` (2026-11-23) |
| 12-10 | **8 Build Quest APK** packed only `PerfumeRoom.unity`, without any perfume world (Mojave Ghost included): the build menu loaded the build profile, then opened the room scene, which unloaded the profile, so the build fell back to a room-only scene list. The Editor tests did not catch it because in the Editor worlds load by path | On the Quest 3: hovering bottle 3 logged "Scene 'Assets/Scenes/Worlds/Perfume3_World.unity' couldn't be loaded because it has not been added to the active build profile"; the build report listed one scene | The build menu loads the profile after opening the scene and stops if it is missing; the room-only fallback is removed. The rebuilt APK lists all six scenes |
| 12-10 | `EssenceHands.cs` used the deprecated OpenXR type `MicrosoftHandInteraction` (compiler warning) | Recompile | The feature is found by name and switched off |
| 12-10 | `CaptureStills` and `PerformanceBaseline` rewrote `Docs/stills` and `Docs/perf` on every test run | `git status` after a run | Both run only when asked for by name |
| 12-17 | The worlds' linear fog was left out of every APK so far, because no saved scene had it switched on | Counting shader variants in the build log | Fog is on in every world scene's saved settings; the scan checks it. Not yet seen on a headset |
| 12-17 | The first baseline counted some views without the held bottle (49 instead of 58 draw calls) | Numbers jumped between tones for no reason | The script waits until the bottle has arrived; the old version was measured again |
| 12-18 | The press target took upward pushes only: XRI's `PokeAxis.Y` means a finger travelling up, a downward press needs `NegativeY` | New press test failed; the poke filter's state logged frame by frame showed the angle check failing | `NegativeY`, with a note in the builder |
| 12-18 | A bottle whose hand lost tracking stayed marked "hanging still" while it floated home | New grip test | The mark clears when the float starts |
| 12-18 | Unloading the world while the strip was held logged an error (a coroutine on an inactive object) | Next test's setup failed on the error | Nothing floats home while the strip is inactive |

## Human vs. AI ownership

The team set this split: the ESSENCE and course-showroom areas are shared equally by all four members, Mojave Ghost is Ughurlu's, and the areas that span the whole project have a lead and a second. Items still awaiting a headset test or formal sign-off stay open in `Docs/TestingChecklist.md`.

| Work | Humans own | AI helped with | Team owners & status |
|---|---|---|---|
| Scope and requirements | Which tracks to build and what each must show | Checklists, gaps and conflicts | **Ughurlu (lead), Isilay**: Track scope & deletions decided 2026-12-08; shared app ID decision open |
| ESSENCE concept and research plan | Problem, audience, question, hypothesis, conditions, measures, procedure, final design with the instructor | Review, confounds, organising drafts | **All four (Isilay, Ya-chun, Kripa, Ughurlu)**: Concept & draft protocol owned together; instructor review pending |
| Experience and interaction design | Journey, perfume selection, controls, world themes, layout, what visitors learn | Critique and alternatives | **Ya-chun (lead), Kripa**: Atelier, boutique & world interaction design owned together |
| Text and content | Notes, stories, tutorial, descriptions, questionnaire wording, **consent copy** | Editing drafts, consistency | **Kripa (lead), Isilay**: Participant copy & consent wording owned together; `DRAFT` sign-off pending |
| Quest setup and course showroom | Required setup; testing the rig and interactions on the device | OpenXR/XRI configuration, setup tools, debugging | **All four (Isilay, Ya-chun, Kripa, Ughurlu)**: OpenXR/XRI setup & Stage 3 showroom owned together (2026-11-23 test logged) |
| ESSENCE runtime and research logging | Intended behaviour, key decisions, revising the flow and research logic, understanding the code | Explaining APIs, reviews, focused implementations, debugging, data formats | **All four (Isilay, Ya-chun, Kripa, Ughurlu)**: Runtime flow & research logging owned together; EditMode/PlayMode verified |
| ESSENCE scene, worlds and assets | Visual direction; approving placement, look and assets in Unity and on the headset | Editor builders, procedural assets, scene inspection | **All four (Isilay, Ya-chun, Kripa, Ughurlu)**: Visual direction & procedural worlds owned together; Quest 3 visual check pending |
| Mojave Ghost tryout | Its role in the submission; verifying measurements and stimulus; approving its presentation | Blender scripts, model setup, Unity tooling, technical review | **Ughurlu**: Mojave Ghost (slot 1): stimulus, model, world and presentation; measurement check pending |
| Testing and performance | Running tests; building and installing; checking controls, comfort, readability, sound, frame rate, data retrieval; user testing | Checklists, test cases, logs, investigating failures | **Kripa (lead), Ughurlu**: Automated runs & Editor Session 7 baselines owned together; Quest 3 profiling pending |
| Docs and contribution record | Verifying claims; recording real decisions, contributions, review and test dates | Drafting, comparing claims, flagging discrepancies | **Ya-chun (lead), Isilay**: Documentation audit & task split owned together; final sign-off dates pending |

## What has NOT been verified by a person (as far as this log knows)

- Anything about ESSENCE on a real Quest 3: controls, legibility, comfort, audio, frame rate, study-file location.
- The perfume tryout's frame rate, comfort of the dissolve, sound and hand tracking on a Quest 3.
- Every synthesised sound (never listened to).
- Legal and ethical adequacy of the consent procedure and data handling.
- Any research result. No participant data exists; none was fabricated.

The full list, with places to sign off, is the **Human sign-off and headset checklist** in `Docs/TestingChecklist.md`.

## How to reproduce the automated checks

```bash
UNITY=/Applications/Unity/Hub/6000.3.26f1/Unity.app/Contents/MacOS/Unity
```

```bash
$UNITY -batchmode -quit -projectPath . -buildTarget Android -executeMethod Essence.EditorTools.EssenceBuild.RunAll -logFile runall.log
```

```bash
$UNITY -batchmode -projectPath . -buildTarget Android -runTests -testPlatform EditMode -testResults editmode.xml -logFile editmode.log
```

```bash
$UNITY -batchmode -projectPath . -buildTarget Android -runTests -testPlatform PlayMode -testResults playmode.xml -logFile playmode.log
```

```bash
$UNITY -batchmode -quit -projectPath . -executeMethod PerfumeSetup.ScanMenu -logFile scan.log
```
