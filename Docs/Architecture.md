# Architecture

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
