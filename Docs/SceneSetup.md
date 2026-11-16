# Scene setup

`Assets/_Project/ESSENCE/Scenes/Essence.unity` is generated. You should not need to wire anything by hand:
run **Tools > ESSENCE > Build Scene (Atelier + Environments)** and then **Validate Scene**.

The first build copies `Assets/Scenes/Showroom.unity` (the course scene, which stays untouched). Every later build deletes
only the generated roots listed below and recreates them, so there are never duplicates.

## Hierarchy

| Root GameObject | Generated | Contents |
|---|---|---|
| `XR Origin (XR Rig)` | no (Stage 2) | Starts at (0, 0, -4.6). `ESSENCE Screen Fader` is added under `Main Camera` |
| `XR Interaction Manager`, `EventSystem`, `Directional Light`, `Floor` | no | Reused. The light is the "sun" that `Environments` drives |
| `XR Device Simulator (REMOVE BEFORE BUILD)` | no | Editor testing only, tag `EditorOnly` |
| `Stage 3 Practice Table` | grouped once | `Table`, `Product_1..3`, `ProductSocket`, `InfoPanelCanvas` |
| `ESSENCE Atelier` | yes | `Room`, `Creation Stations`, `Welcome Area`, `Doorway`, `Doorway Panel`, anchors, spot lights |
| `ESSENCE Bottle` | yes | The personalised bottle (`PerfumeBottle`, `XRGrabInteractable`, `Rigidbody`, `BoxCollider`) |
| `ESSENCE Presentation` | yes | At (0, 0, 100): `World Stage` and `Worlds` |
| `ESSENCE Systems` | yes | All controllers and audio sources |

### `ESSENCE Atelier / Creation Stations`

- `Section Top`, `Section Heart`, `Section Base`: console, `Accent Line`, `Section Sign` canvas (Title, Subtitle, Status),
  three `Slot <Note>` (Selection Ring, Name, Select Puff) and three `Vial <Note>`.
- `Your Fragrance`: `Pedestal`, `Bottle Socket` (`XRSocketInteractor`, interaction layer Bottle), `Creation Light`,
  `Creation Sparkle`, `Formula Panel`, `Perfume Card`.
- `Station Guide`: the tutorial's second read-out.

### `ESSENCE Presentation`

- `World Stage` (shared by every space and both research conditions): `Plaza`, `Presentation Floor` (invisible
  `Teleportation Area`), `Display Pedestal`, `Display Socket`, `Anchor Arrival`, `Presentation Card`,
  `Info Point Top/Heart/Base`, `Controls Panel`.
- `Worlds`: `Neutral Studio`, `Sunlit Citrus Grove`, `Botanical Dream Garden`, `Misty Cedar Forest`,
  `Golden Amber Twilight`, `Coastal Haze`. Each fragrance world has nine `Accent_<tag>` groups, three `Note Stone`
  objects and an `Atmosphere` particle system.

### `ESSENCE Systems`

`Audio` (`EssenceAudio`), `Perfume Composer`, `Atelier Controller`, `Onboarding`, `Environments`, `Experience Flow`,
`Ambience`, `Transition`, `Product Attention (head-direction proxy)`, `Study Session`.

## Things you may want to change

| Goal | Where |
|---|---|
| Text, colours or world weights of a note | `ScriptableObjects/Notes/<note>.asset` |
| A world's sky, light, fog or ambience | `ScriptableObjects/Environments/<world>.asset` |
| Perfume names | `ScriptableObjects/NamingRules.asset` |
| Study perfume, timings, consent text, assignment | `ScriptableObjects/StudyConfiguration.asset` (never overwritten by the tools) |
| Layout, materials, scenery | `Editor/EssenceAtelierBuilder.cs`, `Editor/EssenceWorldBuilder.cs`, then rebuild |

`Create Demo Data` overwrites the note, world, naming and catalog assets with the values in `EssenceDataBuilder.cs`.
If the team edits those assets in the Inspector, copy the changes into that file or stop running that menu item.
Manual edits to generated scene objects are lost on the next `Build Scene`.

## Interaction layers (XRI, not Unity layers)

| Index | Name | Used by |
|---|---|---|
| 0 | Default | Near-Far interactors, vials, bottle, practice products, info points |
| 1 | Socket | `ProductSocket` and `Product_1` (Stage 3) |
| 2 | Bottle | `ESSENCE Bottle`, `Bottle Socket`, `Display Socket` |
| 31 | Teleport | Teleport interactors, `Floor`, `Presentation Floor` |

## Manual steps that remain

- None for the scene itself.
- Before a device build the course asks you to delete `XR Device Simulator (REMOVE BEFORE BUILD)`. The build already
  strips it (tag `EditorOnly` plus `QuestSetupBuildGuard`), but deleting it matches the course checklist.
