# Testing checklist

Last run: 2026-11-23, Unity 6000.3.26f1, macOS. A Quest 3 was connected for installing only; nothing below was verified on it.

Legend: **PASS (auto)** = automated test or check passed in the Editor. **PASS (build)** = verified by a headless build.
**DEVICE** = Requires Real Quest 3 Verification; not tested.

"Grab" in the PlayMode tests means a select through the scene's `XR Interaction Manager` with an XRI interactor,
which raises the same events as a controller grab. It does not exercise controller input, ray aiming or physics feel.

## Automated suites

| Suite | Result |
|---|---|
| EditMode: `PerfumeLogicTests` (11) | 11 passed |
| EditMode: `StudyDataTests` (7) | 7 passed |
| PlayMode: `JourneyTests` (4) | 4 passed |
| `Tools/ESSENCE/Validate Scene` | 1391 of 1391 checks passed (includes the hand-tracking checks) |
| `Tools/Quest Setup/4 Verify Scene` on `Showroom.unity` (Stage 2 and 3, Session 3 decks) | 52 of 52 checks passed (rig has hands; showroom is the first ticked build scene) |
| OpenXR Project Validation, Android | 0 errors; 1 warning (SSAO on the desktop `PC_Renderer`, which Android's Mobile quality level does not use) |
| Headless Android build of the course showroom, `Builds/Showroom.apk` | Succeeded (55 MB, arm64-v8a, OpenXR loader, declares hand tracking) |
| Headless Android build of ESSENCE, `Builds/Essence.apk` | Succeeded (57 MB, `com.tum.mgthn0183.essence`, arm64-v8a, OpenXR loader, 0 errors); manifest declares `oculus.software.handtracking` (not required) and `com.oculus.permission.HAND_TRACKING` |

## Required test cases

| # | Test case | Status | Evidence |
|---|---|---|---|
| 1 | Project opens without new compile errors | PASS (auto) | All batch runs compile with 0 errors |
| 2 | Existing XR rig preserved | PASS (auto) | Validator: exactly one XR Origin, one Interaction Manager, one EventSystem; `DemoJourney` |
| 3 | User can teleport | DEVICE | Teleportation Areas with colliders on the Teleport layer are checked; the transition uses the rig's Teleportation Provider in `DemoJourney`. Thumbstick teleport itself is untested |
| 4 | Snap turning works | DEVICE | Snap Turn Provider present at 45 degrees (Stage 3 scan). Untested on device |
| 5 | Existing product grabbing still works | PASS (auto) / DEVICE | `Onboarding` test grabs a Stage 3 product; controller grab untested |
| 6 | Ingredient displays respond to interaction | PASS (auto) / DEVICE | Vial select events drive selection in all PlayMode tests; hover highlight unseen |
| 7 | Each ingredient can be selected | PASS (auto) | Validator: one vial per note; the PlayMode tests select all nine notes through their vials; logic tests cover all 27 recipes |
| 8 | Selected ingredients are visibly indicated | DEVICE | Ring, section sign and formula panel are wired (validator); appearance not viewed at runtime |
| 9 | A selection can be changed | PASS (auto) | `DemoJourney`: bergamot replaced by pink pepper |
| 10 | Incomplete recipes cannot be confirmed | PASS (auto) | `Validator_RejectsIncompleteRecipes`, `DemoJourney` |
| 11 | Complete recipes can be confirmed | PASS (auto) | `DemoJourney`, `DifferentRecipes` |
| 12 | Bottle updates based on the recipe | PASS (auto) / DEVICE | Bottle holds the created perfume; colours and label not viewed at runtime |
| 13 | Description matches the chosen notes | PASS (auto) | `Story_IsBuiltFromTheChosenNotes` (all 27 recipes) |
| 14 | Environment selection is deterministic | PASS (auto) | `World_IsDeterministic_AndNeverNeutral`, `World_FollowsTheDominantNotes`, `World_EveryFragranceWorldIsReachable` |
| 15 | Transition is user initiated and comfortable | PASS (auto) / DEVICE | Rig does not move until `EnterPresentation` is called; fade + teleport only. Comfort needs a headset |
| 16 | Bottle can be inspected in its environment | PASS (auto) / DEVICE | Bottle is on the display socket and can be selected there |
| 17 | User can return or finish | PASS (auto) | `DemoJourney` |
| 18 | Restart leaves no stale state | PASS (auto) | `DemoJourney` end: no perfume, no selections, bottle reset, rig back in the atelier |
| 19 | Demo Mode works independently of Research Mode | PASS (auto) | Demo creates no study folder; after research sessions Demo writes nothing more |
| 20 | Research Mode assigns and records a condition | PASS (auto) | `Research` test: A then B, written to `sessions.csv` |
| 21 | Conditions share product information and interactions | PASS (auto) | Same recipe, same card title, same three stands, same controls in both conditions; one shared stage object |
| 22 | Consent gating prevents unauthorised logging | PASS (auto) | `Logger_WritesNothingBeforeConsent`; declining leaves no folder |
| 23 | Research sessions produce correctly formatted data | PASS (auto) | CSV column count and values, JSONL line format checked |
| 24 | Logs contain no unwanted identifying information | PASS (auto) | `Summary_HasNoIdentifyingColumns`; only ids listed in `DataDictionary.md` are written. Human review of a real file recommended |
| 25 | Missing references do not crash | PARTIAL | All components null-check their references and the validator finds unassigned fields; not fuzz-tested |
| 26 | Project can be built for Android | PASS (build) | See the suite table |
| 27 | Device performance | DEVICE | Not measured. Target 72 fps; procedure in `QuestBuildGuide.md` |

## Course showroom on a Quest 3 (2026-11-23)

Session 3 finish line, measured with the headset connected over USB:

| Check | Result |
|---|---|
| Build in the open Editor (`Showroom.unity` only) | Succeeded, 0 errors |
| Install and launch on Quest 3 (Horizon OS, Android 14) | Installed; app process started; OpenXR runtime loaded |
| Frame rate, standing in the showroom, 20 s of VrApi log | 72-73 / 72 fps, 0 stale frames, app time about 3.9 ms, GPU about 36 % |
| Frame rate while the tester interacted (20 s) | 72-73 / 72 fps, 2 stale frames, app time 4.9-6.7 ms, GPU about 50 %. Whether a product was held the whole time is not confirmed |
| A teammate grabs, teleports, presses the button, sockets a product | Reported working by the tester in the headset on 2026-11-23 (grab, teleport, button, socket). The recording shows the ray hover highlight; the other actions are not visible in it |
| 20 s cast recording for the report | `Builds/Recordings/Stage3_cast_2026-11-23.mp4` (git-ignored), recorded with `adb screenrecord`: raw two-eye lens view, and the image stops changing after about 7 s. Remote recording through MetaCam is refused on this headset. For the report, record a cast in MQDH or with the headset's Camera app |

## Device-only checks still open

- [ ] Install `Builds/Essence.apk`, launch from Unknown Sources
- [ ] Ray press, grip grab (near and far), teleport, snap turn with real controllers
- [ ] Text is readable on every panel from where the user stands; the vial labels can be read without bending
- [ ] Vial and bottle heights are comfortable; the bottle label is readable when held
- [ ] Hover highlight, selection ring, creation light and doorway glow look as intended
- [ ] Fade transition feels comfortable; arrival position and facing are right
- [ ] Each of the five worlds and the neutral studio: appearance, ambience level, 72 fps
- [ ] Haptics on hover and select
- [ ] Research session end to end; pull `EssenceStudy` with adb and open the files
- [ ] Taking the headset off mid-session: `interruptions` increases and the session continues

## Known issues and limits

- Visual quality was judged from editor stills only. Scenery is stylised geometry generated from code; there are no
  textures beyond subtle grain and stone tiles.
- All audio is synthesised and has not been listened to. Levels may need adjusting; replace with licensed recordings for a final version.
- The only font is LiberationSans.
- The Starter Assets rig still has its Jump, Gravity and Climb providers. Continuous move is disabled.
- Hands: pinch-to-select, pinch-grab, poke and teleporting to the three floor rings are configured but untested on a headset; hands cannot snap turn.
- A bottle left anywhere but its display returns there after 3 seconds, so it cannot be set down elsewhere.
- In Research Mode an app kill while paused leaves an event file without a summary row.
- `Create Demo Data` overwrites Inspector edits to notes, worlds and naming rules (not the study configuration).
- OpenXR Project Validation shows one warning: an SSAO renderer feature on the desktop `PC_Renderer`, which Android does not use.
- The consent text is a draft and must be approved by the team.
