# AI usage log

This log is meant to be quoted in the seminar report. It lists what the AI produced and how the AI checked it. It does
not record human review: every "Team review" cell and every `[TEAM TO FILL IN]` is for the team. Until a cell is filled
in, assume nobody has reviewed that work.

## Tool

Claude Code (Anthropic) in the desktop app, working on the project folder. It read and wrote project files, ran
Unity 6000.3.26f1 in batch mode, ran Blender and Python scripts, and from 2026-12-07 installed builds on a connected
Quest 3 with `adb`. It cannot see or feel the app in the headset.

| Dates | Model (from the commit trailers) | Commits |
|---|---|---|
| 2026-11-16 | Claude Fable 5.2 | 15 |
| 2026-11-23 to 2026-12-08 | Claude Opus 5.5 | 30 up to 2026-12-07, plus the 2026-12-08 clean-up |

## Sessions

### Session 1 (2026-11-16): Quest configuration and Stage 3 interactions

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| `Assets/Editor/QuestSetup.cs` (settings, rig, interactions, scan, build), `Assets/Scripts/HoverFeedback.cs`, the placeholder `Showroom.unity` (`PlaceholderShowroom.cs`), placeholder click/pick-up sounds | Batch-mode runs with log review; 50-item scene scan; headless build of `Builds/Showroom.apk` | [TEAM TO FILL IN: name, date, verified behaviour] |

The project had no showroom, so a placeholder was built with the user's agreement. Package versions were taken from the
Editor's recommended list; type and member names were checked against `Library/PackageCache`. Fixed during the session:
the Teleport layer had been added to the inactive gaze interactor; MSAA Fallback was *Downgrade* and was set to *Upgrade*.

### Session 2 (2026-11-16): ESSENCE

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Concept to architecture | Component breakdown, state machine, research-condition design that shares one stage | n/a (design) | [TEAM TO FILL IN] |
| Data and logic | ScriptableObject types, nine notes with texts/colours/weights, naming rules, story templates, world mapping | 11 EditMode tests on the real catalog asset | [TEAM TO FILL IN] |
| Runtime scripts | C# files in `Assets/_Project/ESSENCE/Scripts` | Compiles; 4 PlayMode tests drive the real scene | [TEAM TO FILL IN] |
| Scene and art | Editor builders for the atelier, bottle, five worlds, neutral studio, UI, meshes, materials, textures | 1363 automated wiring checks (1391 after Session 3); editor stills inspected by the AI | [TEAM TO FILL IN] |
| Audio | `Tools/generate_audio.py` and 15 synthesised clips | Generated and imported; **not listened to** | [TEAM TO FILL IN] |
| Research Mode | Consent gate, session manager, logger, exporter, condition assignment, attention proxy, study configuration | 7 EditMode tests; 1 PlayMode test with two simulated participants | [TEAM TO FILL IN] |
| Documentation | README section and the ESSENCE docs in `Docs/` | Written from the implemented behaviour | [TEAM TO FILL IN] |

All participant-facing texts (note descriptions, stories, tutorial, **consent text**) were written by the AI. The consent
text is marked DRAFT in the app and stays a draft until the team and instructor approve it.

### Session 3 (2026-11-23): hand tracking and the Session 3 decks

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Hand tracking alongside controllers in ESSENCE and on the course rig; showroom made the first ticked build scene | `Validate Scene` (1391 checks), Stage 3 scan (52 checks), headless builds | [TEAM TO FILL IN] |
| Records of the Stage 3 headset test (frame rate from the VrApi log, a teammate's report) | The AI read the logs; the interaction results are the tester's report | Tester: [TEAM TO FILL IN: name]. Date 2026-11-23 is in `Docs/TestingChecklist.md` |

### Session 4 (2026-11-23): perfume tryout, first version

Phases 1–6: Quest setup for the tryout, a room with a counter and three bottles, three fictional perfume profiles
(Aurelia Citrine, Velours Rose, Noir Ambre), a mood system that recoloured the room per note layer, an info panel, tests
and a development build. These perfumes were archived on 2026-12-06 and deleted on 2026-12-08 (still in git history).

| How the AI checked it | Team review |
|---|---|
| PlayMode tests, silent-bug scan, headless build | [TEAM TO FILL IN] |

### Session 5 (2026-12-06): Mojave Ghost

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Bottle | Photo trace (`Tools/Blender/trace_reference.py`), Blender model and label (`build_mojave_ghost_bottle.py`), overlay | Trace compared with the brief; differences above 3 % listed in `Docs/STATUS_MojaveGhost.md` | [TEAM TO FILL IN: who checked the measurements against the stimulus] |
| Ingredients and plants | `Tools/Blender/build_mojave_assets.py` | Editor stills | [TEAM TO FILL IN] |
| Runtime | Dissolve shaders (`Assets/Perfume/Shaders`), world manager, world rig, removable cap (`Assets/Scripts/Perfume`) | PlayMode tests | [TEAM TO FILL IN] |
| Builders | Entrance table, world scene, bottle prefab, scan, New Perfume menu (`Assets/Editor/PerfumeSetup*.cs`) | Scan, Build All | [TEAM TO FILL IN] |
| Audio | `Tools/generate_perfume_audio.py` (desert ambiences, spray, clink, cap, room tone) | Generated and imported; **not listened to** | [TEAM TO FILL IN] |
| Copy | Spec card rows from the brief, coaster descriptions written by the AI (`PerfumeSetup.Profiles.cs`) | Test checks the text appears | [TEAM TO FILL IN: approved by] |
| Docs | `Docs/STATUS_MojaveGhost.md`, `Assets/Perfume/CREDITS.md` | Written from the implemented behaviour | [TEAM TO FILL IN] |

### Session 6 (2026-12-07): group baseline and Session 7 performance

The user told the AI that the group had decided to make the tryout the shared baseline, and set the interaction: holding
a bottle offers to enter, and a side panel switches tones. The user chose "Mojave shape, emptied" bottles and empty
starter worlds, and asked for the work to be pushed to `main`.

| Area | What the AI produced | How the AI checked it | Team review |
|---|---|---|---|
| Baseline | Four-slot table, three empty bottles with starter worlds, Enter prompt and tone panel (`PerfumeMenu.cs`), `PerfumeSession.cs` rewritten | PlayMode tests (`MojaveGhostTests`, `BaselineTableTests`) | [TEAM TO FILL IN] |
| Teammate tooling | `Docs/AddYourPerfume.md`, **Prepare World Materials** menu, EditMode test for it | EditMode test | [TEAM TO FILL IN] |
| Session 7 | Phase 1 baseline (`Assets/Tests/Performance/PerformanceBaseline.cs`, `Docs/perf/baseline_editor.*`); phases 2–5 (box colliders, texture checks in the scan, **9 Apply Session 7 Project Settings**, `Docs/perf/session7.md`); Phase 4 left unbaked with reasons | Editor measurements only; scan; tests | [TEAM TO FILL IN: who agreed to leave lighting unbaked] |
| Headset run | Built and installed `PerfumeTryout.apk` (94.8 MB) on a Quest 3 with `adb` and started it | `adb` install and process checks only | [TEAM TO FILL IN: tester, date, what was checked] |
| Change after the headset run | The user asked that putting the bottle down in a world must not leave it; only **Back** leaves. Code, tests and docs changed | PlayMode tests | [TEAM TO FILL IN] |
| Push | Merged the repository's two starter commits into the baseline and pushed `main` through GitHub Desktop (no force push) | `git` checks | [TEAM TO FILL IN] |

### Session 7 (2026-12-08): clean-up and documentation audit

Asked by the team to reconcile the docs, update this log, remove dead code and list what still needs human sign-off.
The team (answering through the user) decided: the perfume tryout is the main project, the showroom and ESSENCE are kept; delete `Assets/Perfume/_Archive/`
and the unused `chimes()`/`crackle()`; delete the URP template readme, `SampleScene.unity` and the packages
`com.unity.ai.assistant` and `com.unity.ai.inference`; restore the placeholder materials.

| What the AI produced | How the AI checked it | Team review |
|---|---|---|
| Rewritten `README.md`; corrected `Docs/STATUS_MojaveGhost.md`, `Docs/TestingChecklist.md`, `Docs/AssetAttributions.md`, `Assets/Perfume/CREDITS.md`; this log; the human sign-off checklist; the code guide in `Docs/Architecture.md` | Cross-checked against the code, git history and test output | [TEAM TO FILL IN] |
| Deletions listed above; mood layers in `PerfumeProfile.cs` marked as a fallback (they are still used) | GUID search for references; regenerated perfume audio is byte-identical; Unity compile and tests (see `Docs/TestingChecklist.md`) | [TEAM TO FILL IN] |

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

## Human vs. AI ownership

The team set this split. The AI helps only with the "AI helped with" column. Cells in the last column are for the team.

| Work | Humans own | AI helped with | Who, when, what was verified |
|---|---|---|---|
| Scope and requirements | Which tracks to build and what each must show | Checklists, gaps and conflicts | [TEAM TO FILL IN] |
| ESSENCE concept and research plan | Problem, audience, question, hypothesis, conditions, measures, procedure, final design with the instructor | Review, confounds, organising drafts | [TEAM TO FILL IN] |
| Experience and interaction design | Journey, perfume selection, controls, world themes, layout, what visitors learn | Critique and alternatives | [TEAM TO FILL IN] |
| Text and content | Notes, stories, tutorial, descriptions, questionnaire wording, **consent copy** | Editing drafts, consistency | [TEAM TO FILL IN: who approved which text] |
| Quest setup and course showroom | Required setup; testing the rig and interactions on the device | OpenXR/XRI configuration, setup tools, debugging | [TEAM TO FILL IN] |
| ESSENCE runtime and research logging | Intended behaviour, key decisions, revising the flow and research logic, understanding the code | Explaining APIs, reviews, focused implementations, debugging, data formats | [TEAM TO FILL IN: who reviewed and revised which classes] |
| ESSENCE scene, worlds and assets | Visual direction; approving placement, look and assets in Unity and on the headset | Editor builders, procedural assets, scene inspection | [TEAM TO FILL IN] |
| Mojave Ghost tryout | Its role in the submission; verifying measurements and stimulus; approving its presentation | Blender scripts, model setup, Unity tooling, technical review | [TEAM TO FILL IN] |
| Testing and performance | Running tests; building and installing; checking controls, comfort, readability, sound, frame rate, data retrieval; user testing | Checklists, test cases, logs, investigating failures | [TEAM TO FILL IN] |
| Docs and contribution record | Verifying claims; recording real decisions, contributions, review and test dates | Drafting, comparing claims, flagging discrepancies | [TEAM TO FILL IN] |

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
