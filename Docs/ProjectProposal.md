# Project proposal: Perfume Journey

**DRAFT for team review, 2026-12-17.** Written from the repository's README, the study design the team settled on
2026-12-16 (before vs. after VR), and the local branch `ughurlu/mojave-steps`. Nothing here is approved yet. The research
design is owned by all four members (**Isilay**, **Ya-chun**, **Kripa**, **Ughurlu**). Mojave Ghost is Ughurlu's.
**The README still describes the earlier design with a neutral room.**

| | |
|---|---|
| Course | Advanced Seminar Management & Marketing: Virtual Reality Applications in Marketing Research (MGTHN0183), TUM, WS 2026/27 |
| Team | Isilay, Ya-chun, Kripa, Ughurlu |
| Brand | BYREDO (independent academic project; no affiliation with or endorsement by BYREDO) |
| Platform | Meta Quest 3, Unity 6000.3.26f1, URP, OpenXR, XR Interaction Toolkit 3.3.2, XR Hands 1.7.3 |
| Repository | [aukimeyy/Parfume-Journey_VR-Seminar](https://github.com/aukimeyy/Parfume-Journey_VR-Seminar), branch `main` |

## 1. Summary

Customers can't smell a perfume online, and a list of notes says little about how it feels. We propose a VR boutique
where a participant picks up a BYREDO bottle, smells a matching **real** sample, and the room dissolves into a world
built from that fragrance's notes. The study asks whether purchase intention and the wish for a sample change from before
to after visiting the fragrance's world.

The boutique, the bottle handling and the first full fragrance world (Mojave Ghost) are built and run on a Quest 3.
A start panel (participant ID, world code, consent tick), a fixed time in the world and one data file per visit are built
and tested in the Editor, but not yet on a headset. The other fragrance worlds, the paper-strip moment and the survey in
the headset are still to do (section 9).

## 2. Customer and job

| Element | Description |
|---|---|
| Customer | Potential premium fragrance customers |
| Job | Discover and evaluate a fragrance before deciding to buy |
| Pattern | Branded event |
| Key moment | Smelling the real fragrance sample while standing in its matching virtual world |
| Measure | Purchase intention and sample request |
| Constraints | A few fragrances, simple interaction, physical scent samples, small prototype, 72 fps on Quest 3 |

## 3. Fragrances and worlds

The study uses four fragrances, each with a world code that the experimenter enters. The README names three (without
Blanche).

| Code | Fragrance | Notes (top / heart / base) | World | State |
|---|---|---|---|---|
| 2 | **Mojave Ghost** (Ughurlu) | Ambrette, naseberry / magnolia, sandalwood, violet / cedarwood, magnolia, musk, vetiver | Mojave dry wash: dawn, midday, sunset | Built, slot 1 |
| 4 | **Rose of No Man's Land Absolu** | Pink pepper, saffron, blackcurrant / black raspberry, peony, rose / black amber, papyrus, patchouli | Rose garden, deep pink and red, soft dramatic light | Not started; branch `Rose-of-No-Man's-Land-kripa` exists, no commits yet |
| 1 | **Alto Astral** | Aldehyde, coconut water / incense, jasmine, milky musk / sandalwood, cashmere wood, salted amber | Tropical world, warm sun, bright colours | Not started |
| 3 | **Blanche** | Aldehydes, white rose, pink pepper / peony, neroli, violet / blonde woods, musk, sandalwood | Sunlit white linen | Not started |

**To confirm by the team:** which teammate builds which fragrance. The codes 1, 3 and 4 use the bottle slots 2, 3 and 4.

## 4. Marketing value driver

**Multisensory congruence.** A world built from a fragrance's notes should make the scent more meaningful, memorable
and emotionally engaging, which should raise purchase intention and the wish to request a sample.

## 5. Research question and hypothesis

**Research question.** How does congruence between a virtual environment and a physical fragrance influence
consumers' purchase intention and sample request behaviour?

**H1 (wording to confirm by the team).** After visiting the scent-congruent world and smelling the real sample, consumers
report a higher purchase intention and are more likely to want a sample than before.

VR does not transmit scent. The scent comes only from the physical sample; the world is an artistic interpretation of
the notes.

## 6. Experimental design

**Before vs. after VR, within subjects** (team decision of 2026-12-16). Every participant answers the same questions before
and after one visit. There is no neutral room.

| | Role |
|---|---|
| Time of measurement (before / after VR) | Independent variable |
| Fragrance world (code 1 to 4) | Control variable: each participant sees one world |
| Room, standing spot, bottle spot, interactions, script, time in the world (4 minutes) | The same in all four worlds |

**Dependent variables**

| DV | Measure | Values |
|---|---|---|
| DV1 Purchase intention | "I would consider purchasing this fragrance." | 7-point Likert, 1 = strongly disagree, 7 = strongly agree |
| DV2 Sample request | Choice at the end of the experience, logged by the app | 1 = yes, 0 = no |

**Proposed procedure** (to agree as a team):

1. Pre-survey in Qualtrics with the participant ID; consent form signed on paper.
2. Headset charged, boundary set, app open at the start panel, physical samples ready and coded.
3. The experimenter enters the ID and the world code, ticks the consent line and starts. The participant arrives in the
   showroom and gets to know the controls.
4. The participant picks up the assigned bottle and presses **ENTER**. The experimenter hands over the paper strip with
   the matching scent at the key moment.
5. After 4 minutes in the world the visit ends by itself. The post-survey follows in the headset.
6. Wipe the headset, air out the sample, then the next participant.

**Open design choices:** sample size, how the world codes are assigned, and how the paper strip is handed over and aired
out.

## 7. Experience as built

0. **Start panel:** the experimenter enters the ID from the pre-survey (one letter and two numbers, such as P01), chooses
   the world code, and confirms both on a check screen with a tick for the signed consent form.
1. **Boutique:** a round, warm off-white room with one long white table. Four bottles stand on clear risers; only the
   assigned one can be picked up. Mojave Ghost has four ingredient coasters and a spec card; the other three slots are
   empty bottles.
2. **Pick up:** grip (controller) or pinch / fist (hands). A card with the name and **ENTER** appears.
3. **Enter:** the room dissolves into the fragrance world over 1.6 s. The participant stays where they are, and the
   bottle stays in their hand.
4. **Tones:** a panel on the left switches between **TOP**, **HEART** and **BASE**. For Mojave Ghost these are dawn,
   midday and sunset, and each tone brings its own ingredients, light and sound.
5. **Spray and cap:** the trigger sprays a mist, and the cap comes off with the other hand.
6. **Put down:** the bottle rests on a glowing rock and the world stays.
7. **Back:** only **Back to the boutique** leaves the world, and the bottle floats back to its place. The time in the world
   stands still meanwhile, and only the same world can be entered again.
8. **End:** after 4 minutes in the world an end panel appears. The survey will take its place.

## 8. Stage 6 feature: hand tracking

Participants can pick up and inspect the bottles with their own hands, without controllers.

| Planned (README) | Built |
|---|---|
| Meta Hand Tracking building block and Meta XR Core SDK | Unity **XR Hands** with the XR Interaction Toolkit, so no Meta XR Core SDK package is needed |
| Keep the existing XR Origin | Kept: one XR Origin carrying both controllers and hands |
| Grab at least one bottle with hands | Pinch or fist grab on the assigned bottle; poke the ENTER, tone and Back buttons; point and pinch to teleport |
| Log tracking loss and recovery | **Not built yet** |

Spraying needs a controller trigger, and hands can't snap turn.

## 9. Status (2026-12-17)

**Done and checked**

- Group baseline on `main`: boutique, four bottle slots, the Mojave Ghost world, a world template, and a guide for
  teammates (`Docs/AddYourPerfume.md`).
- Start panel with world codes and consent tick, one world loaded at a time, 4 minutes in the world, one data file per
  visit (`Docs/DataDictionary.md`). All four codes run the same code and pass the same automated visit. The start panel and
  the first log are Kripa's (2026-12-17). This is on a local branch, not on `main` yet.
- Automated checks: see `Docs/TestingChecklist.md`, 2026-12-17.
- On a Quest 3 (2026-12-10 and 2026-12-14, nobody wearing it) an **earlier** version started, ran focused at 72 of 72 fps
  with an app GPU time of about 3 ms per frame, and logged no Unity errors.

**Still open**

| Work | Owner |
|---|---|
| Rose of No Man's Land, Alto Astral and the fourth slot: bottle, world, notes | Slot owners (to confirm) |
| Paper-strip moment (`key_moment` in the data file) | All four |
| Post-survey panels in the headset, including the sample request | All four |
| Headset check of the whole visit and the data file | All four |
| Logging hand-tracking loss and recovery | All four |
| Headset checks with a person wearing it: grab with controllers and hands, ENTER, tones, Back, comfort of the dissolve, readable text, sound, frame rate inside the worlds | All four; Mojave Ghost: Ughurlu |
| Listen to and approve the generated sounds; review the panel texts | All four; perfume sounds: Ughurlu |
| Ethics and data-protection steps, consent wording | All four |
| Instructor approval of the research design | All four |

## 10. Scope

**In scope:** a BYREDO-inspired boutique, four fragrance worlds, physical scent samples, grabbing with
hands, the purchase-intention item, and sample request logging.

**Out of scope:** checkout, multiplayer, avatars, a large catalogue, personalisation.

## 11. Risks and limitations

- **Small sample:** results are descriptive. Don't report them as established effects.
- **No comparison group:** a change from before to after can also come from the novelty of VR, from smelling the sample, or
  from answering the same questions twice. The design can't tell these apart from the effect of the world.
- **Visuals and sound change together,** so their effects can't be separated.
- **Sample handling:** scent lingers. Samples need to be coded, dosed and aired out the same way for everyone.
- **Single-item purchase intention** is not a validated scale.
- **Frame rate inside teammates' worlds:** the scan flags heavy worlds (over 150 draw calls or 150k triangles), but
  each one still has to be measured on the headset.

## 12. References

- BYREDO: Mojave Ghost, Rose of No Man's Land Absolu, Alto Astral, Blanche (product pages)
- TUM MGTHN0183: Session 5 "The Marketing Experience"; Lab "Brand Your Prototype" (Stage 4); Session 7
  "Performance, Optimization and Deployment"
- Meta: [Hand tracking overview](https://developers.meta.com/vr/documentation/unity/unity-handtracking-overview/)
- Project docs: `README.md`, `Docs/ProjectGuide.md`, `Docs/STATUS_MojaveGhost.md`, `Docs/TestingChecklist.md`,
  `Docs/perf/session7.md`, `Docs/AI_Usage_Log.md`
