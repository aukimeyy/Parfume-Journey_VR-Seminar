# Data dictionary

Part 1 is the study (the perfume tryout app). Part 2 is the earlier ESSENCE concept, kept for reference.

# Part 1: perfume tryout

One CSV file per visit, written by `SessionLogger`. The folder is the app's data folder, on the Quest
`/sdcard/Android/data/com.tum.mgthn0183.perfumetryout/files/`. **Uninstalling the app deletes this folder: copy the
files off the headset first.**

**File name:** `P<ID>_W<code>.csv`, for example `P07_W2.csv`. A second visit with the same ID and code becomes
`P07_W2_2.csv`; nothing is ever overwritten. IDs starting with `T` (T01) are test runs, not participants.
World codes: 1 Alto Astral, 2 Mojave Ghost, 3 Blanche, 4 Rose of No Man's Land.

**Columns:** `time,event,object,value,detail`. Numbers always use a dot, whatever the headset's language.

- `time`: seconds since `session_start`, 3 decimals. The clock keeps running through scene changes. Taking the headset off
  pauses the app and writes no row; what the clock does during the pause has not been checked on a Quest. A gap in the `gaze` rows
  (normally one every 0.5 s) shows that a pause happened.
- `object`: what the event is about, often the fragrance name.
- `value`: depends on the event, see below.
- `detail`: filled for `spray` (how it was pressed) and, since Phase 6.2 (2026-12-23), for the `grab` of an ingredient (where it
  was: `boutique` or `world`); empty in every other row. **Files from before Phase 6.1
  (2026-12-23) have only the first four columns.** Those four did not change, so old and new files can be joined: read the
  missing `detail` as "not known".

| `event` | When | `object` | `value` |
|---|---|---|---|
| `session_start` | "Yes, start" on the start panel | Fragrance of the world in this build | Start time in UTC, ISO 8601 |
| `gaze` | Twice a second, from the showroom until the visitor leaves the world | Fragrance of the visitor's bottle | 1 if the head points at the bottle, else 0 |
| `grab`, `release` | The bottle is picked up, let go. `grab` also when an ingredient is picked up from the still life, every time; it has no `release`. Since 2026-12-20 the cedar (base tone only); since 2026-12-21 the naseberry (top tone only), which is two halves: a pick-up of either half writes `Naseberry`, the row does not say which half; and the magnolia (heart tone only): a pick-up of the bud or of the open flower writes `Magnolia`, the row does not say which. Since Phase 6.2 (2026-12-23) every ingredient can be picked up, in the world and on the table in the boutique before ENTER; `detail` says where: `world` or `boutique`. **To count pick-ups in the world, keep only the rows with `world`** (a `boutique` row can also come after `world_end`, when someone picks something up from the table again); files from before Phase 6.2 have only world pick-ups, with an empty `detail` | Fragrance, or the ingredient. World: `Ambrette`, `Naseberry` (top), `Sandalwood`, `Violet`, `Magnolia` (heart), `Vetiver`, `Cedar`, `Musk` (base). Boutique: `Naseberry`, `Violet`, `Magnolia`, `Cedar` | Seconds held so far in this round; empty for an ingredient |
| `enter`, `leave` | ENTER pressed; the world is left, by "Back to the boutique" or because the time is up | Fragrance | Seconds held so far |
| `world_start` | The world is completely there for the first time (after the dissolve) | Fragrance | empty |
| `tone_change` | Another tone was chosen on the side panel. Every entry starts on Top, which is not logged | Fragrance | `Top`, `Heart` or `Base` |
| `rest` | The bottle sits on the rock in the world | Fragrance | Seconds held so far |
| `return` | The bottle is back on its place in the showroom | Fragrance | Seconds held so far |
| `spray` | One puff: the bottle's top was pressed with the cap off, by a fingertip of the other hand (bottle held or resting on the rock) or, since Phase 6.1 (2026-12-23), by the index finger of the hand that holds it. `detail` says which: `other_hand` or `one_hand`. During development it can also be `controller` (a trigger) or `thumb` (switched off); neither belongs in a participant's file. Since Phase 6.0 (2026-12-23) a press on the cap does nothing and writes no row; before that it wrote a `spray` row. At most one per 0.6 s; never in the 0.5 s after a grab or release | Fragrance | Seconds held so far |
| `key_moment` | The visitor holds the sprayed test paper at the nose: the virtual strip is in a hand, a puff reached it earlier, and it is within 15 cm of the head. Written once; again only after the strip was more than 40 cm from the head for 3 s in a row | `test_paper` | empty |
| `world_end` | The visitor left the world: "Back to the boutique" was pressed, or the time was up and the app took them back (a running smell or an opening flower may finish first, 5 s at most). Since 2026-12-21 every hand lets go at that moment, so if the bottle was in a hand a `release` row follows right after `world_end` (same second) | Fragrance | Seconds spent inside the world |
| `survey_start` | The post-survey opened in the boutique, about 2 s after `world_end` | empty | empty |
| `answer` | NEXT was pressed: one line per question of that table. If someone goes back and changes an answer, it gets another line and **the last line counts** | Question code, e.g. `pi_1` | 1–7, symptoms 0–3 |
| `survey_end` | All 20 questions are answered | empty | empty |
| `session_end` | The file is closed | empty | `finished` (Finish pressed) or `app_closed` (app closed before that) |

Question codes of the post-survey, in order (wording: `PostSurveyItems.cs` and `Docs/Questionnaire.md`): `pi_1`–`pi_3` purchase
intention, `fit`, `ing_like`, `wtb_1`–`wtb_3` willingness to buy online, `att_1`–`att_3` attitude to BYREDO, `ipq_g1`, `ipq_sp`,
`ipq_inv`, `ipq_real` presence, `sym_post_1`–`sym_post_5` symptoms (0 none, 1 slight, 2 moderate, 3 severe).

Good to know for the analysis:

- **The time in the world** is 240 s, the same for every world (`World Seconds` on `SessionManager`). Since Phase 6.0
  (2026-12-23), if a smell or an opening flower is running at 240 s, it may finish first, 5 s at most. Pressing "Back to
  the boutique" ends it earlier, and there is no way back in. So the time differs between participants: use the value of
  `world_end`. 240 to about 245 means the full time; less means the visitor pressed Back.
- **`gaze` is where the head points, not eye tracking.** It is one thin ray from the middle of the view, so looking at
  the bottle out of the corner of the eye counts as 0. The cap counts as the bottle only while it is on it (since
  2026-12-20): looking at a cap that was taken off and lies on the table or rock is 0.
- **No `session_end`** means the app was stopped from outside (closed from the Quest menu, empty battery, or killed while the headset was off).
  In the Quest test of December 2026 this was so in 7 of 11 files. End each visit with FINISH (RESEARCHER).
  Everything up to that moment is in the file.
- **If the file cannot be created** (storage full), the start panel says so and the visit does not start.
- **Consent is not in this file.** It is given in the Qualtrics pre-survey; the ID links the two.
- **No `survey_end`** means the survey was not finished; the answers up to the last NEXT are there.
- The files hold no names, voice, camera images or IP addresses.

# Part 2: ESSENCE (earlier concept)

Folder: `<persistentDataPath>/EssenceStudy/` (configurable in `StudyConfiguration.dataFolderName`).
Files are only created in Research Mode, after the participant has chosen *I agree*.

| File | Content |
|---|---|
| `sessions.csv` | One row per session that ended (finished or aborted) |
| `events_<session_id>.jsonl` | One JSON object per line, in time order |
| `assignment_state.txt` | Number of consenting participants so far (drives A/B alternation) |
| `sessions_<date>_<time>.csv` | Only if an older `sessions.csv` with different columns exists; the old file is left untouched |

## `sessions.csv`

| Column | Type | Meaning |
|---|---|---|
| `session_id` | text | Random pseudonymous code, `SYYMMDD-XXXX` (UTC date + 4 hex digits). Checked against existing files to avoid duplicates |
| `study_id` | text | `StudyConfiguration.studyId` |
| `app_version` | text | `Application.version` |
| `condition` | text | `NeutralPresentation` (A) or `ImmersiveStorytelling` (B) |
| `consent` | text | Always `given`; sessions without consent are not recorded |
| `started_utc`, `ended_utc` | ISO 8601 | Consent given / session closed |
| `duration_s` | seconds | `ended_utc - started_utc` |
| `completion_status` | text | `completed` (Finish pressed) or `aborted` (reset or app quit before Finish) |
| `perfume_recipe` | text | Note ids, e.g. `bergamot+jasmine+cedarwood` |
| `perfume_name` | text | Name of the perfume shown (product name, not a person) |
| `presented_space` | text | `neutral_studio` or the world id, e.g. `citrus_grove` |
| `time_in_presentation_s` | seconds | From arrival in the presentation space to the end of the session |
| `time_at_display_s` | seconds | Time the head was within `displayRadiusMeters` (default 1.5 m) of the display, horizontally |
| `head_dwell_on_product_s` | seconds | Time the bottle was within `dwellAngleDegrees` (default 15 degrees) of the head's forward direction and closer than 4 m. **Head-direction proxy, not eye tracking** |
| `bottle_grabs` | count | Times the bottle was picked up by a hand or ray (sockets excluded) |
| `ingredient_interactions` | count | Times a vial was picked up (tutorial practice in Research Mode) |
| `info_point_activations` | count | Times a note stand was selected |
| `interruptions` | count | Times the app was paused, e.g. headset taken off |
| `event_count` | count | Lines written to the event file |
| `write_errors` | count | Failed writes to the event file; anything above 0 means the event file is incomplete |

Both attention measures are sampled every 0.1 s and stored as totals. No position or orientation trace is saved.

## `events_<session_id>.jsonl`

Every line: `{"session_id", "t_utc", "t_s", "event", "detail", "state"}`.
`t_s` is seconds since consent; `state` is the journey state when relevant.

| `event` | `detail` |
|---|---|
| `session_started` | Condition |
| `state_changed` | New state: `Onboarding`, `Creating`, `PerfumeReady`, `InPresentation`, `Complete`, `Welcome` |
| `onboarding_step` | `Point`, `Grab`, `Teleport`, `Ingredient`, `Done` |
| `ingredient_picked_up` | Note id |
| `note_selected` | Note id, or `cleared:<layer>` |
| `creation_rejected` | Validation message (Demo flow only) |
| `perfume_ready` | Recipe id |
| `presentation_started` | Space id |
| `bottle_grabbed` | empty |
| `info_point_activated` | Note id |
| `app_paused` / `app_resumed` | empty |
| `session_ended` | Completion status |

## Edge cases

- **Declined consent:** no file, no row, the assignment count does not advance.
- **Demo Mode:** nothing is written.
- **App killed while paused:** the event file exists up to that point but there is no row in `sessions.csv`.
  Treat such a session as incomplete.
- **Storage errors:** the app keeps running; errors are counted in `write_errors` and logged to the device log.
