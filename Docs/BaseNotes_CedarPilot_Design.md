# Base notes: cedar pilot (design draft)

Status: draft, not implemented. Date: 2026-12-20. Branch: mojave-Interactions (work here, not pushed).

## Agreed
- Grab: closed-hand grab, the same as the bottle. Test paper and cap stay with pinch.
- Keep: picking up an ingredient keeps its effect for the rest of the visit. Putting it back does not undo it.
- Stacking: the effects of the three base ingredients add up.
- Hint: a card and a sound prompt the test-paper step, but only after all three base ingredients have been picked up.
- Worlds: each ingredient's response is stored in its PerfumeProfile. All four worlds use the same mechanism with their own content.
- Senses: light, fog, particles and sound, all in one pass. Start with cedar only.
- Logging: add a `hint_shown` event; update Docs/DataDictionary.md and the CSV event list in the same change.

## Current state (checked in code)
- The sunset still life (cedar, vetiver, musk dish) is baked into one mesh per tone (`PerfumeSetup.Mojave.cs`, `StillLifeMesh`). There are no separate objects, so nothing can be picked up.
- Only the bottle, the cap and the test paper have grab interactables.
- Base notes in the profile: Cedarwood, Musk, Vetiver (`PerfumeSetup.Profiles.cs`).

## Cedar pilot needs
1. Split cedar out of the still-life mesh into its own GameObject, with the same look and position at sunset.
2. Give it an XRGrabInteractable on the closed-hand grab (same layer rules as the bottle).
3. On pick-up: store the ingredient as picked up for this visit (session state, logged as `grab`).
4. Response (from profile data):
   - Light: the sunset key light cools a little, and the shadows get slightly more contrast. Target: desert, cool, neutral and sharp.
   - Fog: a little clearer and cooler.
   - Particles: none, or a few very fine dust motes (optional).
   - Sound: one short, clean tone, not covering the ambience.
5. Picking it up again does not retrigger the response, but it can be held again.

## Open
- Exact numbers for the response: tune from Editor stills.
- The closed-hand grab must exist first (bottle and ingredients share it).
- After the split, check that the still-life build does not draw cedar twice.

## Order
1. Closed-hand grab for the bottle and cedar (Editor test).
2. Split cedar, grab, visit-level state, EditMode tests.
3. Cedar response (light, fog, sound), Editor stills.
4. Vetiver and musk, then the three-ingredient hint (separate step).

## Verification
- Editor: EditMode and PlayMode tests; stills under Docs/review/2026-12-20/.
- Quest: cannot be checked on the Mac. A friend needs to test the APK.
