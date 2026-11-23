# ESSENCE: Create a Fragrance. Enter Its World.

A Meta Quest 3 VR experience for the TUM seminar *Virtual Reality Applications in Marketing Research* (MGTHN0183).
Visitors choose a top, heart and base note in a perfume atelier, receive a personalised bottle with a name and a short story,
and then step into a world that interprets the perfume's character. A separate Research Mode shows one standardised perfume
either in a neutral studio or in its fragrance world and records consent-gated behavioural data on the headset.

The worlds are artistic interpretations of a fragrance's character. Nothing here claims to reproduce a smell.

![Atelier](Docs/Images/atelier_01_start.jpg)
![Cedar forest](Docs/Images/world_cedar_forest_wide.jpg)

*Editor stills rendered by `Tools/ESSENCE/Capture Previews`. They are not evidence of how the app looks or performs on a headset.*

## Status

| Area | State |
|---|---|
| Unity project, OpenXR + XR Interaction Toolkit 3.3.2, Android/Quest settings | Configured, validated headless |
| Perfume logic (9 notes, naming, story, world mapping) | Implemented, 11 EditMode tests pass |
| Atelier, bottle, 5 fragrance worlds + neutral studio | Built by editor tools, 1363 wiring checks pass |
| Full journey (demo and research) | 4 PlayMode tests pass in the Editor without a headset |
| Research logging (CSV + JSONL, consent gate, alternating conditions) | Implemented, 7 EditMode tests + 1 PlayMode test pass |
| Android APK | `Builds/Essence.apk` builds headless (55 MB, arm64, OpenXR) |
| On a real Quest 3: controls, comfort, readability, 72 fps, data retrieval | **Not tested yet. Requires Real Quest 3 Verification** |

## Quick start

1. Open the project with **Unity 6000.3.26f1** (Android module installed).
2. Open `Assets/_Project/ESSENCE/Scenes/Essence.unity` and press Play. The scene contains the XR Device Simulator for testing without a headset.
3. To regenerate everything from code: **Tools > ESSENCE > Run All (Data, Scene, Validate)**.
4. To build for the headset: **Tools > ESSENCE > Build Android APK (no install)**, or follow `Docs/QuestBuildGuide.md`.

## The `Tools/ESSENCE` menu

| Menu item | What it does |
|---|---|
| Run All (Data, Scene, Validate) | The four steps below in order |
| Create Demo Data | Notes, worlds, naming rules, catalog, audio import settings, TextMeshPro essentials |
| Build Scene (Atelier + Environments) | Rebuilds every generated object in `Essence.unity` and wires all references |
| Prepare Research Mode | Creates/validates `StudyConfiguration.asset` and prints the study summary |
| Validate Scene | Read-only wiring and consistency checks |
| Capture Previews | Renders stills to `Builds/Previews` |
| Build Android APK (no install) | Validates, then builds `Builds/Essence.apk` |

`Tools/Quest Setup` (from the Stage 2/3 course work) configures the project for Quest and built the course showroom.
Build And Run builds the showroom; ESSENCE is built only through the ESSENCE menu item above.

## Where things are

```
Assets/_Project/ESSENCE/
  Scripts/        runtime code (Data, Creation, Presentation, Flow, Research)
  Editor/         scene and data builders, validator
  ScriptableObjects/  the editable catalog: Notes/, Environments/, NamingRules, PerfumeCatalog, StudyConfiguration
  Scenes/Essence.unity
  Audio/ Materials/ Models/Generated/ Art/Textures/   generated assets
  Tests/EditMode  Tests/PlayMode
Assets/Scenes/Showroom.unity     the course Stage 1-3 scene (first ticked build scene, as Session 3 asks)
Assets/Editor/QuestSetup.cs      Quest project/rig/interaction setup from Stages 2-3
Docs/                            concept, architecture, research protocol, guides
Tools/generate_audio.py          synthesises every sound in the project
```

## Documentation

- `Docs/ExperienceConcept.md`: marketing problem, target customer, journey
- `Docs/Architecture.md`: scripts, data model, scene structure
- `Docs/SceneSetup.md`: what the builders create, by GameObject name
- `Docs/QuestBuildGuide.md`: build, install on macOS over USB, performance check
- `Docs/ResearchProtocol.md`, `Docs/Questionnaire.md`, `Docs/DataDictionary.md`: the pilot study
- `Docs/TestingChecklist.md`: what was tested, how, and what still needs a headset
- `Docs/AssetAttributions.md`, `Docs/AI_Usage_Log.md`
