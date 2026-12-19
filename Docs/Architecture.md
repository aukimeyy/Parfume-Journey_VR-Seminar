# Architecture and runtime code guide

This guide is for the team members who review, revise and own the runtime code. Part 1 covers the perfume tryout (the
group's main project), part 2 ESSENCE. Read the classes in the order given; each entry says what to check before you
change it.

# Part 1: perfume tryout

Runtime code is the assembly `Perfume.Runtime` (namespace `Perfume`) in `Assets/Scripts/Perfume`. Editor tooling is
`Assets/Editor/PerfumeSetup*.cs` (menu **Tools > Perfume Tryout**); tests are in `Assets/Tests/Perfume` and
`Assets/Tests/Performance`.

## Reading order

| # | Class | What it does | Check before changing |
|---|---|---|---|
| 1 | `PerfumeProfile`, `PerfumeShelf` | Data per perfume: notes, world scene and three `WorldLayer`s, bottle prefab, ingredients, spec card. The shelf lists the bottles on the table, in order | `top`/`heart`/`@base` (`MoodLayer`) are a fallback: used only when a profile has no world, and for the spray colour pulse in the boutique |
| 2 | `WorldRegistry` | The study's worlds: code, fragrance name, scene, and whether the world is in this build | A bottle belongs to the entry with the same scene path as its profile. Codes must not change once data is collected |
| 3 | `SessionManager` | One visit from the start panel to the end: checks, log file, showroom, the 240 s in the world, post-survey | Leaving the world, by Back or because the time is up, ends the visit. `world_start` and `world_end` are written once |
| 4 | `WorldLoader` | Loads and unloads scenes, one at a time; holds the assigned world back until ENTER | A held-back load blocks every other load in Unity, so it must be activated or dropped first |
| 5 | `PerfumeWorldManager` | The way from the showroom to the world and back, with the dissolve | Never two worlds. Only materials using the Perfume shaders dissolve |
| 6 | `Showroom` | The showroom scene's side: what dissolves, its lights, mood and bottles | Starts hidden; the world manager shows it |
| 7 | `PerfumeSession` | The bottle's side of a visit: grab, **Enter**, tone choice, **Back**, the rock | Only the assigned bottle can be taken. Putting it down in a world must not leave the world (team decision of 2026-12-07) |
| 8 | `ParticipantIdPanel`, `PerfumeMenu`, `PostSurveyPanel` (questions: `PostSurveyItems`, rows: `SurveyRow`) | Start panel (ID); ENTER prompt and tone panel; post-survey and end of the visit | Positions are fixed offsets from the head (`PanelPlacement`) |
| 9 | `SessionLogger`, `GazeSampler` | The session's CSV file; where the head points, twice a second | The format is in `DataDictionary.md`; change both together |
| 10 | `WorldRig` | Root of a world scene: blends sky, sun, fog, ambient, particles and sound per tone; spawn groups Top/Heart/Base | World scenes share the boutique's origin; the rock is at (0, 0.96, 0.85) in every world and is static |
| 11 | `PerfumeBottle`, `PerfumeCap` | Grab, glow, spray, float back to the table socket or to the world's rock; the removable cap | The cap ignores the bottle's colliders (`IgnoreBottleColliders`), also after a bottle is shown again |
| 12 | `MoodController`, `MoodBlending`, `MoodMaterials` | Colours, light, fog, particles and sound of the boutique | Writes fog and ambient light only while its scene is the active one |
| 13 | `SpecCardView`, `QuestFoveation` | Fills the spec card from the profile at start; turns on foveated rendering on the headset | Nothing special |

## Scenes and the order of a visit

```
Core (always loaded: rig, hands, UI input, session, loader, log, panels; no lighting)
 start panel: ID
   -> + Showroom (PerfumeRoom)             assigned world loads in the background, held back
   -> ENTER: + world, dissolve, - Showroom                        the 240 s count from here
        -> Back, or time up: + Showroom, dissolve, - world        the visit ends (world_end)
             -> post-survey in the boutique -> Finish -> Core starts again for the next visitor
```

- **The bottle.** The assigned bottle moves into Core when the showroom loads, so it stays in the hand when the showroom
  goes. When the showroom comes back, the new copy in it is removed and its riser becomes the bottle's home.
- **Lighting.** The showroom or world that is showing is the *active scene*, so its fog and ambient light apply. The
  switch happens in the middle of the dissolve, when the haze is thickest. Light probes are rebuilt afterwards.
- **Play in the showroom** (`PerfumeRoom`) opens Core instead, because a visit starts there.

## Assumptions that are easy to break

- **Shader groups.** Perfume materials carry `_Group`: 0 boutique, 1 world, 2/3/4 top/heart/base, 9 never. A teammate's
  object only fades in with its tone after **Prepare World Materials** has given it a Perfume material.
- **Physics layers.** Since Session 7 only the Default and Ignore Raycast layers collide with each other. Objects on other
  layers pass through everything.
- **Build identity.** While the perfume build profile is active, `PerfumeBuildIdentity` swaps the product name and
  application id for the build and restores them afterwards.
- **Generated files.** `Core.unity`, `PerfumeRoom.unity`, the world scenes and the prefabs are written by the builders.
  Hand edits to the boutique are lost on the next **6 Build Entrance**, those to Core on the next **6a Build Core**.
- **World scenes in the Editor and in the build.** In Play mode `WorldLoader` loads a scene by its path, so it works
  without the perfume build profile being active. A build only contains the scenes in that profile: Core, the showroom and
  the registry's worlds ticked **In Build**. **6c Update Build Scene List** writes the list, **7 Scan for Silent Bugs**
  checks it.
- **Fog in world scenes.** Unity leaves fog modes out of a build that no scene uses in its saved lighting settings. Every
  world scene therefore has linear fog switched on (**5c Apply World Lighting Settings**), although the script sets it too.
- **Risers.** Each table riser (socket) accepts only its own bottle, and none while a world is showing, so a drop inside
  a world always goes to the rock (`PerfumeBottle.RiserTakes`).

# Part 2: ESSENCE

Everything ESSENCE-specific lives in `Assets/_Project/ESSENCE`. Runtime code is in the assembly `Essence.Runtime`
(namespace `Essence`), editor tooling in `Essence.Editor`, tests in `Essence.Tests.EditMode` and `Essence.Tests.PlayMode`.

## Design rules

- **Data is in ScriptableObjects, not in code.** Note names, descriptions, colours, story clauses, world weights, naming
  words and study settings can all be edited in the Inspector.
- **Logic is separate from the scene.** Naming, story, validation and world choice are plain static classes with no
  `MonoBehaviour`, so they run in EditMode tests.
- **Components talk through C# events.** The composer does not know the UI; the flow controller subscribes to events and
  is the only class that knows the order of the journey.
- **No singletons, no `Find` at runtime.** Every reference is a serialized field assigned by the scene builder and checked
  by `Tools/ESSENCE/Validate Scene`.
- **Nothing is instantiated at runtime.** Worlds and accents are pre-built objects that are switched on and off.
- **The tracked head pose is never animated.** Moving between spaces is fade, teleport through the rig's own
  `TeleportationProvider`, fade.

## Data (`Scripts/Data`)

| Type | Role |
|---|---|
| `PerfumeNoteDefinition` | One note: id, name, layer, family, description, impression word, story clause, colours, light tint, accent tag, select cue, world influences |
| `EnvironmentProfile` | One space: sky, sun, ambient, fog, ambience clip, mood line, story opening. `isNeutral` marks the atelier and the neutral studio |
| `PerfumeNamingRules` | First word per top+heart pair, second word per base note, optional overrides |
| `PerfumeCatalog` | The nine notes, the five fragrance worlds (order breaks ties), naming rules, layer weights |
| `PerfumeRecipe` / `CreatedPerfume` | The three chosen notes / the recipe plus name, impression, story, world and accent tags |
| `StudyConfiguration` | Study id, standardised recipe, assignment mode, evaluation times, consent text, attention-proxy settings, data folder |

## Logic (`Scripts/Creation/PerfumeServices.cs`)

- `PerfumeRecipeValidator.Validate`: complete and each note in its own layer, otherwise a readable message.
- `PerfumeNamingService.GetName`: override, else "first word + second word", else the fallback name.
- `PerfumeStoryService.GetImpression / GetStory`: built from the notes' own words, so the text always matches the recipe.
- `EnvironmentResolver.Score / Resolve`: sum of `influence weight x layer weight` per world; highest wins; deterministic.
- `PerfumeFactory.Create`: validates and assembles a `CreatedPerfume`.

## Scene components

| Component | Responsibility |
|---|---|
| `PerfumeComposer` | Current selections, lock state, `SelectionChanged` / `LockChanged`, `TryCreate` |
| `IngredientSample` | A vial (`XRGrabInteractable`): pick up = choose the note, hover highlight, selection ring, cue, returns home on release |
| `FormulaPanel` | Shows top/heart/base, impression, last note's description, messages |
| `PerfumeAtelierController` | Section read-outs, creation moment, perfume card, doorway lock/unlock, `PerfumeReady` |
| `PerfumeBottle` | Tints liquid and accents, shows the name, reports grabs, returns to its socket if left elsewhere |
| `FragranceStoryPresenter` | Perfume card with Story / Notes / (Demo only) World tabs; also shows single notes |
| `NoteInfoPoint` | A stand per note layer (`XRSimpleInteractable`) that opens that note on the card |
| `FragranceEnvironmentController` | Shows exactly one space; applies its `EnvironmentProfile`; crossfades ambience |
| `EnvironmentPresetView` | Per world: switches the `Accent_<tag>` groups, tints particles and the three note stones |
| `EnvironmentTransitionController` + `ScreenFader` | Fade, teleport, fade |
| `OnboardingController` | Welcome panel and the four tutorial steps |
| `ExperienceCompletionController` | Return / Finish / Restart panel and the research evaluation timer |
| `ExperienceFlowController` | The state machine: Welcome, Consent, Onboarding, Creating, PerfumeReady, InPresentation, Complete |
| `EssenceAudio` | The short feedback sounds |

## Research (`Scripts/Research`)

| Type | Responsibility |
|---|---|
| `ResearchConsentController` | Shows the consent text; raises `ConsentGiven` / `ConsentDeclined`. It records nothing itself |
| `StudySessionManager` | Session id, condition, counters, timing; starts the logger only in `BeginSession`, which the flow calls after consent |
| `ExperimentConditionController` | Chooses A or B (alternate, random, fixed) and keeps the count on disk |
| `InteractionEventLogger` | JSON Lines event file; does nothing until `Begin` |
| `SessionSummaryExporter` | One CSV row per finished session; never overwrites a file with a different header |
| `ProductAttentionTracker` | Head-direction dwell and time at the display, as totals only. A proxy, not eye tracking |

## State machine

```
Welcome --Begin--> Onboarding --done/skip--> Creating --Create--> PerfumeReady --Enter--> InPresentation --Finish--> Complete
   |                                                              ^                      |  (Demo: Return)          |
   +--Research session--> Consent --agree--> Onboarding --done--> (standardised perfume)                      Restart
                             +--decline--> Welcome (nothing recorded)
```

In Research Mode the stations close after the tutorial, the pre-defined perfume is presented, the doorway text is neutral
("Today's perfume is ready"), and the presentation space is the neutral studio (A) or the fragrance world (B).
The stage with the display, card, info stands and controls is the same object in both conditions.

## What was reused from Stages 1 to 3

- `XR Origin (XR Rig)` from XRI Starter Assets, with its Near-Far, Poke and Teleport interactors, snap turn and haptics.
- The single `XR Interaction Manager` and the `EventSystem` with `XR UI Input Module`.
- `Floor` with its `Teleportation Area` (now with the stone material).
- `Table`, `Product_1..3`, `ProductSocket`, `InfoPanelCanvas`: grouped as `Stage 3 Practice Table` and used by the tutorial's grab step.
- `XR Device Simulator (REMOVE BEFORE BUILD)`, tagged `EditorOnly`, plus the build-time guard in `QuestSetup.cs`.
- XRI interaction layers: `Socket` (1) and `Teleport` (31) from Stage 3; ESSENCE adds `Bottle` (2).

## Reading order and things to check

1. `PerfumeServices.cs` (naming, story, validation, world choice): pure functions with EditMode tests; start here.
2. `ExperienceFlowController`: the only class that knows the order of the journey. The state machine above is the map.
3. `StudySessionManager`, `StudyData.cs` (`InteractionEventLogger`, `SessionSummaryExporter`, `ExperimentConditionController`),
   `ResearchConsentController`, `ProductAttentionTracker`: everything that decides what is recorded.

Before a study, the team should check in particular:

- Session codes and file names use **UTC** dates (`S<yyMMdd>-XXXX`), which can differ from the local date around midnight.
- The A/B alternation is a count in `assignment_state.txt` in the data folder on the headset. Uninstalling the app or
  deleting that folder resets it, so the next participant gets condition A again; a failed write only logs a warning.
- `SessionSummaryExporter` never overwrites a `sessions.csv` with a different header; it writes a timestamped new file instead.
- Condition B has ambience and condition A has none (a confound named in `ResearchProtocol.md`).
