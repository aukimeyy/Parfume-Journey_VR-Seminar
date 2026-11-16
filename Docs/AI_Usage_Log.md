# AI usage log

This log is meant to be quoted in the seminar report. The "Reviewed by the team" column is for the team to fill in:
at the time of writing, no human had reviewed or headset-tested the generated work.

## Tool

Claude Code (model Claude Fable 5.2, Anthropic) running in the desktop app on the project folder, on 2026-11-16.
It read and wrote project files and ran Unity 6000.3.26f1 in batch mode. It had no headset and never saw the app in VR.

## Session 1: Quest configuration and Stage 3 interactions

| Prompt (summary) | What the AI produced | How the AI checked it | Reviewed by the team |
|---|---|---|---|
| Configure the project for Quest 3 with OpenXR + XRI 3 and add Stage 3 interactions | `Assets/Editor/QuestSetup.cs` (settings, rig, interactions, scan, build), `Assets/Scripts/HoverFeedback.cs`, placeholder `Showroom.unity`, placeholder click/pick-up sounds | Batch-mode runs with log review; 50-item scene scan; headless Android build of `Builds/Showroom.apk` succeeded | _to be filled in_ |

Notable points: the project contained no showroom, so a placeholder was built with the user's agreement.
Package versions were taken from the Editor's own recommended-version list. Type and member names were checked against
`Library/PackageCache` before use. A mistake was caught and fixed during the session: the first version added the
Teleport layer to the (inactive) gaze interactor. The MSAA Fallback setting was found to be *Downgrade* and set to *Upgrade*.

## Session 2: ESSENCE

| Area | What the AI produced | How the AI checked it | Reviewed by the team |
|---|---|---|---|
| Concept to architecture | Component breakdown, state machine, research-condition design that shares one stage | n/a (design) | _to be filled in_ |
| Data and logic | ScriptableObject types, nine notes with texts/colours/weights, naming rules, story templates, world mapping | 11 EditMode tests on the real catalog asset | _to be filled in_ |
| Runtime scripts | 27 C# files in `Assets/_Project/ESSENCE/Scripts` | Compiles; 4 PlayMode tests drive the real scene | _to be filled in_ |
| Scene and art | Editor builders that generate the atelier, bottle, five worlds, neutral studio, UI, all meshes/materials/textures | 1363 automated wiring checks; editor stills inspected by the AI | _to be filled in_ |
| Audio | `Tools/generate_audio.py` and 15 synthesised clips | Files generated and imported; **not listened to** | _to be filled in_ |
| Research Mode | Consent gate, session manager, logger, exporter, condition assignment, attention proxy, study configuration | 7 EditMode tests; 1 PlayMode test with two simulated participants | _to be filled in_ |
| Documentation | README and everything in `Docs/` | Written from the implemented behaviour | _to be filled in_ |

All texts shown to participants (note descriptions, stories, tutorial, **consent text**) were written by the AI and need
human approval. The consent text is marked DRAFT in the app.

## Problems the AI found in its own work and fixed

| Problem | How it was found | Fix |
|---|---|---|
| Catalog reference became empty after opening the scene (assets unloaded) | Validator reported 0 vials | Load the catalog after opening the scene |
| All baked scenery meshes were invisible | Preview still of the citrus grove was empty | Choose the mesh index format before combining |
| First preview still was washed out with a blue doorway | Compared stills | First-render artifact; added a warm-up render |
| Vials stayed locked during the Demo tutorial, so its last step could not be completed | PlayMode onboarding test timed out | Unlock the stations when the tutorial starts |
| Reflections on dark glass looked like bright panels | Preview still | Darker fixed reflection cubemap, lower smoothness |

## What has NOT been verified

- Anything on a real Quest 3: installation, controller input, text legibility, comfort, audio, frame rate, study-file location.
- How the experience feels: pacing, clarity of the tutorial, whether the worlds read as intended.
- The sound design (never listened to).
- Legal and ethical adequacy of the consent procedure and data handling.
- Any research result. No participant data exists; none was fabricated.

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
