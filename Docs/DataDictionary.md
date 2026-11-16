# Data dictionary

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
