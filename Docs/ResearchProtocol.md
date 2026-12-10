# Research protocol (pilot)

Draft for instructor review. The team decides the final design, wording and procedure.

## Research question

Does immersive, personalised fragrance storytelling improve consumers' ability to imagine a perfume's scent character and
increase perceived product understanding, compared with a neutral VR presentation of the same perfume?

**Working hypothesis.** Participants who see the perfume in its fragrance world (B) report higher scent imagery and
perceived understanding than participants who see it in the neutral studio (A).

The study measures what participants say they can imagine and understand. It does not measure smell perception.

## Design

Between-subjects, one factor with two levels, 8 to 12 participants.

| | Condition A: Neutral Product Presentation | Condition B: Immersive Fragrance Storytelling |
|---|---|---|
| Space | Plain grey studio, no scenery, no particles, no ambience | The perfume's fragrance world with its accents and ambience |
| Perfume | The same standardised perfume | The same standardised perfume |
| Bottle, size, label | Identical | Identical |
| Perfume card (Story, Notes) | Identical text | Identical text |
| Note information stands | Identical (three) | Identical (three) |
| Controls, timing, instructions | Identical | Identical |

**What is manipulated:** only the presentation space (visual atmosphere and environmental sound).

**How the app keeps everything else the same:** both conditions use the same `World Stage` object (floor, display, card, stands,
controls). The condition only decides whether `Neutral Studio` or the fragrance world is switched on around it. The
doorway text ("Today's perfume is ready" / "View the perfume") is the same in both conditions. The Demo-only *World* tab
is hidden in Research Mode.

**Standardised perfume.** Bergamot + Jasmine + Cedarwood = "Golden Grove", world *Sunlit Citrus Grove*
(set in `StudyConfiguration.asset`). Free creation is disabled in Research Mode, because different formulas per
participant would add variation unrelated to the manipulation.

**Assignment.** `Alternate` (default): consenting participants get A, B, A, B, ... The count is stored on the headset, so
it survives restarts. `Random`, `AlwaysNeutral` and `AlwaysImmersive` are available. Participants who decline consent are
not counted.

## Measures

| Construct | Source |
|---|---|
| Scent imagery, perceived understanding, evaluation confidence, engagement, trial interest, purchase consideration | Questionnaire, 7-point items (see `Questionnaire.md`) |
| Previous VR experience, open impression | Questionnaire |
| Time in the presentation space, time at the display | App log |
| Bottle grabs, info-stand activations | App log |
| Head-direction dwell on the product | App log. A proxy for visual attention, **not eye tracking** |
| Completion status, interruptions | App log |

## Procedure

1. **Before the participant arrives:** headset charged, guardian set, app open on the welcome screen, paper questionnaire
   or form ready with a field for the session code.
2. **Explain the task** verbally and hand over the written information sheet approved by the team.
3. **Consent:** the researcher presses *Research session*. The participant reads the consent panel in VR and chooses
   *I agree* or *I do not agree*. Declining returns to the welcome screen and records nothing.
   The in-app screen supports, but does not replace, whatever consent procedure the university requires.
4. **Familiarisation (same for everyone):** the four tutorial steps. It cannot be skipped in Research Mode.
5. **Evaluation:** the stations close, the standardised perfume appears, the participant goes to the doorway and chooses
   *View the perfume*. In the presentation space they may pick up the bottle, read the card and select the stands.
   *Finish* becomes available after 30 s; after 150 s the panel asks them to finish. Both times are configurable.
6. **End:** the panel shows the session code. The participant takes off the headset.
7. **Questionnaire:** completed outside VR; the researcher writes the session code on it.
8. **Reset:** *Next participant* on the panel, wipe the headset and controllers, check battery.

## Controls and known limitations

- **Novelty of VR** is addressed only by the shared tutorial; it is not eliminated.
- **Small sample:** 8 to 12 participants allow descriptive reporting only.
- **Researcher is not blind** to the condition (it is visible on a cast and in the log).
- **Sound differs with the condition by design:** condition B has ambience, A has none. The effect of visuals and audio
  cannot be separated in this design.
- **One perfume, one world:** results cannot be generalised to other recipes or worlds.
- **Self-report items are not a validated scale.**
- **Head-direction dwell** over-counts when the product is merely in front of the head and under-counts side glances.
- **Device verification pending:** the procedure has been exercised in the Unity Editor, not yet on a Quest 3.

## Data handling

- Nothing is written before *I agree*. The session code is random (`SYYMMDD-XXXX`); no name, e-mail, demographic field,
  audio, camera image or position trace is stored.
- Data stays on the headset until a researcher copies it by USB (see `QuestBuildGuide.md`). No network use.
- The link between a person and a session code exists only on the paper questionnaire the team keeps.
- The team is responsible for retention, deletion and any ethics or data-protection approval.

## Summarising the pilot

Report per condition: n, mean and standard deviation of each item (median for skewed items), completion rate, and the
distribution of the behavioural measures. Describe differences in plain language and state their size. With this sample
size, do not report differences as statistically established effects.
