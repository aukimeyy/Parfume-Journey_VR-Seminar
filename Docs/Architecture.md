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
| 2 | `PerfumeSession` | The visit: grab, **Enter**, tone choice, **Back**; hides the other bottles in a world; sends the bottle back to the table after leaving | Putting the bottle down in a world must not leave it (team decision of 2026-12-07). `Logged` is an in-memory event only; nothing is written to disk |
| 3 | `PerfumeMenu` | The Enter prompt in front of the visitor and the tone panel at the side | Exactly three tone buttons; positions are fixed offsets from the head |
| 4 | `PerfumeWorldManager` | Loads one world scene additively, dissolves the boutique out and the world in, and back; preloads on hover | Only one world at a time. Only materials using the Perfume shaders dissolve |
| 5 | `WorldRig` | Root of a world scene: blends sky, sun, fog, ambient, particles and sound per tone; spawn groups Top/Heart/Base | World scenes share the boutique's origin; the rock is at (0, 0.96, 0.85) in every world and is static |
| 6 | `PerfumeBottle`, `PerfumeCap` | Grab, glow, spray, float back to the table socket or to the world's rock; the removable cap | The cap ignores the bottle's colliders (`IgnoreBottleColliders`), also after a bottle is shown again |
| 7 | `MoodController`, `MoodBlending`, `MoodMaterials`, `MoodInfoPanel` | Room colours, light, fog, particles and sound for perfumes without a world | Allocates nothing per frame; material copies are made once |
| 8 | `SpecCardView`, `QuestFoveation` | Fills the spec card from the profile at start; turns on foveated rendering on the headset | Nothing special |

## Assumptions that are easy to break

- **Shader groups.** Perfume materials carry `_Group`: 0 boutique, 1 world, 2/3/4 top/heart/base, 9 never. A teammate's
  object only fades in with its tone after **Prepare World Materials** has given it a Perfume material.
- **Physics layers.** Since Session 7 only the Default and Ignore Raycast layers collide with each other. Objects on other
  layers pass through everything.
- **Build identity.** While the perfume build profile is active, `PerfumeBuildIdentity` swaps the product name and
  application id for the build and restores them afterwards.
- **Generated files.** `PerfumeRoom.unity`, the world scenes and the prefabs are written by the builders. Hand edits to
  the boutique are lost on the next **6 Build Entrance**.
- **World scenes in the Editor and in the build.** In Play mode `PerfumeWorldManager` loads a world by its path, so it
  works without the perfume build profile being active. A build only contains the worlds listed in that profile;
  **7 Scan for Silent Bugs** checks that every bottle's world is listed.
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
