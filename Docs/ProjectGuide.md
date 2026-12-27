# Project guide: Perfume Journey (MGTHN0183, TUM, WS 2026/27)

Repository: [aukimeyy/Parfume-Journey_VR-Seminar](https://github.com/aukimeyy/Parfume-Journey_VR-Seminar). Its `main` branch is the
group baseline that every teammate starts from. The research design is in the repository's [README](../README.md).

A Unity 6000.3.26f1 project for the Meta Quest 3 (OpenXR, XR Interaction Toolkit 3.3.2, URP). It holds three tracks
that share one project, one XR rig setup and one set of Quest settings:

| Track | Role | Scenes | Built with | App on the headset |
|---|---|---|---|---|
| **Perfume tryout** | The group's main project and shared baseline. Each teammate fills one bottle slot. | `Assets/Scenes/Core.unity` (start here) + `PerfumeRoom.unity` + `Assets/Scenes/Worlds/*_World.unity` | **Tools > Perfume Tryout > 8 Build Quest APK**, which uses the build profile `Assets/Settings/Build Profiles/Perfume Tryout Quest.asset` and its own scene list | "Perfume Tryout", `com.tum.mgthn0183.perfumetryout` |
| **Course showroom** | Course Stages 1–3 (Quest setup, rig, grab/teleport/UI interactions) | `Assets/Scenes/Showroom.unity` | **File > Build And Run** with no build profile active (the only ticked scene in Build Settings) | "ESSENCE", `com.tum.mgthn0183.essence` |
| **ESSENCE** | Earlier concept: create a fragrance, enter its world, plus a research mode. Kept, not the main project. | `Assets/_Project/ESSENCE/Scenes/Essence.unity` | **Tools > ESSENCE > Build Android APK (no install)**, which builds only this scene | "ESSENCE", `com.tum.mgthn0183.essence` |

How the build settings fit together:

- `ProjectSettings/ProjectSettings.asset` holds the shared identity `ESSENCE` / `com.tum.mgthn0183.essence`. The
  showroom and ESSENCE both use it, so **installing one replaces the other on the headset** (open decision, see below).
- The perfume build profile overrides the scene list. While it is active, a build switches the product name and
  application id to the perfume ones and restores the shared values afterwards (`PerfumeBuildIdentity` in
  `Assets/Editor/PerfumeSetup.Build.cs`). **Tools > Perfume Tryout > Use Course Build** switches the profile off again.
- `ProjectSettings/EditorBuildSettings.asset` lists `Showroom.unity` (ticked) and `Essence.unity` (unticked).

## Perfume tryout: the group baseline

A small boutique with one long table and four perfume bottles. The first is Mojave Ghost; the other three are empty
slots for the rest of the group. Pick up a bottle and press **ENTER**: the room dissolves into that perfume's world.
A panel at your side switches between the **top**, **heart** and **base** tones. Only **Back to the boutique** takes you
back; putting the bottle down rests it on the glowing rock, and the world stays.

- **Teammates:** to fill your slot, follow [Docs/AddYourPerfume.md](AddYourPerfume.md). Never run **Build All**;
  **6 Build Entrance** is the only rebuild you need.
- Status, adjustable settings and checks: [Docs/STATUS_MojaveGhost.md](STATUS_MojaveGhost.md). Bottle trace:
  [Docs/validation/BottleTrace.md](validation/BottleTrace.md).
- Performance (Session 7): [Docs/perf/session7.md](perf/session7.md). Credits: [Assets/Perfume/CREDITS.md](../Assets/Perfume/CREDITS.md).

Still to verify by the team on a Quest 3: frame rate, comfort, sound and hand tracking (see
[Docs/TestingChecklist.md](TestingChecklist.md)).

### Try it on a Quest 3

The steps work on a Mac or a Windows PC.

#### 1. Get the app file (APK)

Pick one option.

- **Option A, no Unity needed:** ask Ughurlu to send you `PerfumeTryout.apk` (about 95 MB). APK files are not stored
  in this repo. Then go to step 2.
- **Option B, build it yourself:**
  1. Install **Unity Hub**. In Unity Hub, install the Editor version **6000.3.26f1**, and tick
     **Android Build Support** with **OpenJDK** and **Android SDK & NDK Tools**. If this version is not offered in
     Unity Hub, get it from Unity's download archive. Other versions may change the project, so use exactly this one.
  2. Install **GitHub Desktop** and sign in. If the repo is private, you need access from its owner (aukimeyy) first.
     Choose **File > Clone repository > URL** and paste
     `https://github.com/aukimeyy/Parfume-Journey_VR-Seminar.git`.
     After cloning, set **Current Branch** to **`main`**.
  3. In Unity Hub choose **Add > Add project from disk**, then pick the cloned folder. The first time you open it,
     Unity imports everything, which can take 10 to 30 minutes. You don't need Blender; the 3D models are included.
  4. In Unity choose **Tools > Perfume Tryout > 8 Build Quest APK (development)**. This switches to the right build
     settings by itself. The first build takes about 15 minutes and writes `Builds/PerfumeTryout.apk` inside the
     project folder.

#### 2. Turn on developer mode (once per headset)

You need a verified Meta developer account, and you must be 18 or older
([Meta's guide](https://developers.meta.com/vr/documentation/unity/ts-mqdh-getting-started/)).

1. On your phone, open the **Meta Horizon** app. Tap the headset icon, tap your headset, then
   **Headset Settings > Developer Mode**, and turn it on.
2. Connect the headset to the computer with a USB-C cable that carries data. A charge-only cable will not work.
3. Put on the headset. When it asks **Allow USB debugging?**, choose **Always allow from this computer**.

#### 3. Install the APK

- **Easiest:** install **Meta VR Developer Hub** for Mac or Windows from Meta's download page, and sign in. Under
  **Device Manager** the headset should show as **Active**. Then drag `PerfumeTryout.apk` onto the Developer Hub
  window.
- **Or with a command:** Unity includes `adb`, in the `PlaybackEngines/AndroidPlayer/SDK/platform-tools` folder of
  the Unity install. On Windows it is under `...\Editor\Data\PlaybackEngines\...`. Run `adb install -r PerfumeTryout.apk`.

In the headset open **Library**, switch the filter to **Unknown Sources**, and start **Perfume Tryout**.

#### 4. What to do in the headset

| What | Controller | Hands |
|---|---|---|
| Pick up a bottle or an ingredient | Grip | Reach for it and close your hand around it |
| Press ENTER, a tone or Back | Point with the other hand, trigger | Touch it with your index finger |
| Spray | Trigger while holding | Cap off, then press the nozzle with the index finger of the holding hand (or of the other hand) |
| Take the cap off | Grip with your other hand | Pinch it, or close your other hand around it |
| Move and turn | Thumbstick: teleport, 45° turn | Walk and turn yourself; nothing can be reached from afar |

Inside a world, the panel on your left has TOP, HEART and BASE. For Mojave Ghost they are dawn, midday and sunset.
If you put the bottle down or let it go, it rests on the rock in front of you (after 1 second it floats there) and you
stay in the world; pick it up again any time. To go back, press **Back to the boutique**. The bottle then returns to its
place on the table. More details are in
[Docs/STATUS_MojaveGhost.md](STATUS_MojaveGhost.md).

## Course showroom (Stages 1–3)

`Assets/Scenes/Showroom.unity`: a placeholder room with a table, three products, a button and a socket, built for the
course's Stage 2/3 tasks. **Tools > Quest Setup** configures the project for Quest, builds the rig and interactions and
verifies the scene. Its headset test of 2026-11-23 is recorded in [Docs/TestingChecklist.md](TestingChecklist.md).
The placeholder materials (`Assets/Materials/Placeholder`) and sounds (`Assets/Audio/Placeholder_*.wav`) are used by
this scene and by ESSENCE's Stage 3 practice table.

## ESSENCE (earlier concept, kept in the project)

Visitors choose a top, heart and base note in a perfume atelier, receive a bottle with a generated name and short story,
and step into a world that interprets the perfume. A separate Research Mode shows one standardised perfume either in a
neutral studio (condition A) or in its fragrance world (condition B) and records consent-gated behavioural data on the
headset. The worlds are artistic interpretations; nothing claims to reproduce a smell. The consent text, the research
protocol and the questionnaire are **drafts** awaiting team and instructor approval.

| Area | State (automated, in the Editor) |
|---|---|
| Perfume logic (9 notes, naming, story, world mapping) | 11 EditMode tests pass |
| Atelier, bottle, 5 worlds + neutral studio | `Validate Scene`: 1391 checks pass (2026-11-23, includes hand tracking) |
| Full journey (demo and research) | 4 PlayMode tests pass |
| Research logging (CSV + JSONL, consent gate, alternating conditions) | 7 EditMode tests pass |
| Android APK | `Builds/Essence.apk` builds headless (57 MB on 2026-11-23, arm64, OpenXR) |
| On a real Quest 3 | **Not tested.** See the device checks in [Docs/TestingChecklist.md](TestingChecklist.md) |

Quick start: open `Assets/_Project/ESSENCE/Scenes/Essence.unity` and press Play (the XR Device Simulator is in the
scene). **Tools > ESSENCE > Run All** regenerates data and scene and validates them; note that **Create Demo Data**
overwrites Inspector edits to notes, worlds and naming rules.

### The `Tools/ESSENCE` menu

| Menu item | What it does |
|---|---|
| Run All (Data, Scene, Validate) | The four steps below in order |
| Create Demo Data | Notes, worlds, naming rules, catalog, audio import settings, TextMeshPro essentials |
| Build Scene (Atelier + Environments) | Rebuilds every generated object in `Essence.unity` and wires all references |
| Prepare Research Mode | Creates/validates `StudyConfiguration.asset` and prints the study summary |
| Validate Scene | Read-only wiring and consistency checks |
| Capture Previews | Renders stills to `Builds/Previews` |
| Build Android APK (no install) | Validates, then builds `Builds/Essence.apk` |

### Where things are

```
Assets/Scenes/Core.unity                   perfume tryout: start panel, rig, session; open this one to play
Assets/Scenes/PerfumeRoom.unity, Worlds/   perfume tryout: boutique and one world scene per bottle
Assets/Perfume/                            perfume profiles, prefabs, shaders, models, fonts, credits
Assets/Scripts/Perfume/                    perfume runtime code (assembly Perfume.Runtime)
Assets/Editor/PerfumeSetup*.cs             perfume builders, scan and build (Tools > Perfume Tryout)
Assets/Tests/Perfume/, Assets/Tests/Performance/   perfume PlayMode/EditMode tests, Session 7 measurements
Assets/Scenes/Showroom.unity               course Stages 1-3 scene (first ticked build scene)
Assets/Editor/QuestSetup.cs, PlaceholderShowroom.cs   Quest setup and the showroom builder (Tools > Quest Setup)
Assets/_Project/ESSENCE/                   ESSENCE: Scripts, Editor, ScriptableObjects, Scenes, generated assets, Tests
Tools/generate_audio.py                    synthesises the ESSENCE sounds
Tools/generate_perfume_audio.py            synthesises the perfume sounds
Tools/Blender/                             Mojave Ghost bottle, ingredients and world plants, photo trace
Docs/                                      guides, status pages, research drafts, AI log
```

## Documentation

| Topic | File |
|---|---|
| Project proposal (draft, latest status) | `Docs/ProjectProposal.md` |
| Add your perfume (teammates) | `Docs/AddYourPerfume.md` |
| Perfume tryout status, codes, checks | `Docs/STATUS_MojaveGhost.md` |
| Bottle trace, estimates, choices | `Docs/validation/BottleTrace.md` |
| Session 7 performance | `Docs/perf/session7.md`, `Docs/perf/baseline_editor.md` |
| Testing, and the **human sign-off and headset checklist** | `Docs/TestingChecklist.md` |
| Runtime code guide (Perfume and ESSENCE) and ESSENCE architecture | `Docs/Architecture.md` |
| ESSENCE concept, scene setup, Quest build guide | `Docs/ExperienceConcept.md`, `Docs/SceneSetup.md`, `Docs/QuestBuildGuide.md` |
| ESSENCE research (drafts) | `Docs/ResearchProtocol.md`, `Docs/Questionnaire.md`, `Docs/DataDictionary.md` |
| Assets and credits | `Docs/AssetAttributions.md`, `Assets/Perfume/CREDITS.md` |
| AI use and who owns what | `Docs/AI_Usage_Log.md` |

## Open decisions for the team

- The showroom and ESSENCE share the application id `com.tum.mgthn0183.essence`, so only one of them can be installed
  at a time. Give the showroom its own id, or accept this.
- Lighting stays real-time (Session 7, Phase 4); see `Docs/perf/session7.md` for why and what a bake would need.
