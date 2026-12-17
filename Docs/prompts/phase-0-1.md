# Phase 0 + 1: setup, baseline, and loading one world at a time

## Context
Read `CLAUDE.md` first; it has the project rules, budgets, scene rules and logging format. This session covers **Phase 0 (setup and baseline)** and **Phase 1 (step 1: one world at a time)** for the Mojave Ghost world. The dry run is on **21 Dec 2026**, so keep changes small, safe and tested. I don't have a Quest; a friend will test the APK on one later.

## Goal
- **Phase 0:** a clean branch, a filled-in `CLAUDE.md` folder map, a list of the tools available on this Mac, and baseline numbers and recordings of the current Mojave Ghost world.
- **Phase 1:** the experimenter types a participant ID and a world code (1–4); only that world is preloaded during the showroom tutorial; ENTER dissolves into it; the showroom is unloaded; the CSV logger keeps running through the whole session.

**Out of scope for this session:** the environment and its assets (Phase 2), the bottle bug and liquid (Phase 2), hand grip / press-to-spray / test paper (Phase 3), the post-survey panels, sound and voiceover. Don't start them, even if you see problems; list them in the report instead.

## Step 1: inspect, plan, wait
Read the docs listed in `CLAUDE.md` and the code. Then report, and **change nothing until I say "go"**:

1. **Repo state:** current branch, whether it's clean, the latest `main` commit, and recent commits or branches from teammates that touch a start panel, world codes, scene loading or logging (`git log --all --oneline -30`, `git branch -a`). Other people may be working on the same thing; tell me before you build anything they've already started.
2. **Tools on this Mac**, with versions, or "missing":
   - Unity 6000.3.26f1 (the project's version; if it's missing, stop and tell me, don't upgrade the project)
   - Android Build Support
   - Meta XR Simulator (Mac ARM)
   - the `metavr` CLI
   - Unity MCP (connected or not)
   - Blender
   - Git LFS
   Don't install anything yet; list what you'd install and why.
3. **How it works today:** the six scenes in the build, how the showroom switches to a world now, what the dissolve does, where the XR rig lives, how many bottles the showroom has and what each does, and what already exists from the earlier ESSENCE concept (consent gate, session codes, A/B assignment, CSV logging in `Docs/ResearchProtocol.md` and `Docs/DataDictionary.md`) that can be reused.
4. **Your plan for Phase 0 and Phase 1**, step by step, with the files you will create or change and the tests you will add.
5. **Questions for me.** At least these:
   - In the showroom, should only the assigned bottle lead into its world, with the other three bottles only on display, or something else?
   - Should "Back to the boutique" stay, for example only in a demo mode?

## Step 2 (after "go"): Phase 0, setup and baseline
1. Create `ughurlu/mojave-steps` from the latest `main`.
2. Add `CLAUDE.md` to the repo root (I'll give you the file), fill in its **Folder map** from the real repo, and commit.
3. Save this prompt as `Docs/prompts/phase-0-1.md` and commit.
4. Run all EditMode and PlayMode tests and the silent-bug scan, and record the results.
5. **Baseline numbers for the current Mojave Ghost world.** Write an editor or Play-mode script that places the camera at the participant's standing spot and, for each tone (dawn / TOP, midday / HEART, sunset / BASE), looks in four directions. For each view, record draw calls (batches), SetPass calls, triangles and vertices; use Unity's rendering statistics in the Editor (check the exact API, for example `UnityEditor.UnityStats`, in the installed version). Also record the scene's total texture memory and the APK size. Write it all to `Docs/perf/baseline_2026-12-17.md` as a table, and mark every view over the team's warning levels (150 draw calls, 150k triangles).
6. **Baseline recording.** If the Meta XR Simulator is available, run the app in it and record one MP4 of the current flow: showroom, pick up the Mojave Ghost bottle, ENTER, dissolve, each tone, back. Also take a screenshot per tone. Save them in `Docs/review/2026-12-17/baseline/`. If the simulator isn't available, take Game-view screenshots from the Editor instead and say so.
7. Commit, then **stop and report** the baseline before starting Phase 1.

## Step 3 (after my "go" on the baseline): Phase 1, one world at a time
Build these in order, with one commit each, and run the tests after each.

**1a. Core scene.** A `Core` scene, first in the build list after any boot scene, holding:
- the XR Origin with hand tracking (and controllers for development)
- the EventSystem / XR UI input
- `SessionManager`, `WorldLoader`, `SessionLogger` and the dissolve effect

Core has **no lighting data**: no lights, no lightmaps, no skybox it relies on. Move the rig out of the showroom and world scenes; they must not contain a rig, camera, EventSystem or AudioListener.

**1b. World registry.** A `WorldRegistry` ScriptableObject, one entry per world code: code, fragrance name, world scene, and whether the world is in this build.
- Codes: 1 Alto Astral, 2 Mojave Ghost, 3 Blanche, 4 Rose of No Man's Land.
- Adding a world must not need any code change.
- If a code's world isn't built yet, the start panel shows a clear message ("World 3 is not in this build yet") and does not start the session.

**1c. Start panel.** A panel in Core that the experimenter uses with hands (poke buttons):
- participant ID (for example `P07`)
- world code (1–4)
- a confirm step that shows both before starting

Reuse the ESSENCE session-code and consent parts if they fit; tell me what you reused. Confirming writes `session_start` to the log and loads the showroom.

**1d. Loading.**
- When the session starts, load the showroom additively, then **preload the assigned world** in the background with scene activation held back, during the tutorial.
- Only one load runs at a time. If a load is already running, queue the next one instead of starting it.
- **On ENTER:**
  1. Activate the world while the dissolve runs.
  2. Make it the active scene, so its sky, fog and ambient light apply.
  3. Rebuild the light-probe data (check the right `LightProbes` call in the installed version).
  4. Unload the showroom.
  5. Unload unused assets.
- Keep the bottle in the participant's hand through the switch, and don't let it fall before the world's ground exists.
- **Shader warm-up:** warm up the world's shaders during the tutorial with a `ShaderVariantCollection` (or another method you confirm in the 6000.3 docs), so the first frames of the world don't stutter. Spread heavy `Awake`/`Start` work over several frames. Don't use the experimental `GraphicsStateCollection` yet; just note in the report whether it would help later.
- **Time in the world:** a configurable timer, default **240 s**. When it runs out, write `world_end` and show a simple "end of visit" placeholder panel. The survey panels come later from the team.

**1e. Logger.** `SessionLogger` lives in Core and follows the format in `CLAUDE.md`:
- `P<ID>_W<code>.csv` with columns `time,event,object,value`
- events `session_start, world_start, gaze, grab, release, key_moment, world_end, session_end`
- gaze at 2 Hz from the head camera, hitting the bottle's collider and ignoring effect layers
- grab and release taken from the bottle's grab events
- invariant culture, frequent flushing, and a flush on app pause and quit

Add a public method to log `key_moment` (Phase 3 will call it). If the earlier ESSENCE logger fits, extend it instead of writing a new one, and keep `Docs/DataDictionary.md` in step.

**1f. Tests.** Add tests for at least:
- registry codes, an unknown code, and a world that's missing from the build
- the CSV file name and line format (invariant culture)
- a full Play-mode session: start, showroom, ENTER, world, timer end. It must check that never more than one world scene is loaded, that the world is the active scene after loading, and that the CSV contains `session_start`, `world_start`, at least one `gaze` line and `world_end`
- a check over every world scene in the registry: no XR rig, camera, EventSystem or AudioListener inside

**1g. Check without a Quest.**
- Run the full flow in the Meta XR Simulator and record one MP4: start panel, showroom, ENTER, dissolve, each tone, timer end. Take screenshots of the start panel, the dissolve halfway, and each tone.
- Save them in `Docs/review/2026-12-17/phase1/`.
- Re-measure draw calls and triangles as in Phase 0, and write the numbers next to the baseline.
- Copy one CSV from the simulator session into `Docs/review/2026-12-17/phase1/` (made-up ID, not a real participant).

**1h. Build.** Build the Android APK with the existing build settings. Check that all needed scenes are in it, and report its size and path. Don't install it anywhere.

**1i. Docs.** Update these, then commit:
- `Docs/STATUS_MojaveGhost.md`
- `Docs/AddYourPerfume.md`: how a world plugs into the registry, what a world scene must not contain, and the budgets
- `Docs/AI_Usage_Log.md`
- `Docs/TestingChecklist.md`: the new Quest checks

## Done when
- [ ] All old tests and all new tests pass, and the silent-bug scan passes.
- [ ] A full session runs in the simulator from the start panel to the timer end, with only one world loaded at any time.
- [ ] The CSV from that session has the right name, columns and events.
- [ ] Draw calls and triangles per tone are recorded before and after.
- [ ] The APK builds.
- [ ] Nothing was pushed and nothing was committed to `main`.

## Report (at the end)
1. What changed: files and commits, one line each.
2. Test results: before and after.
3. The numbers table: baseline vs. after Phase 1.
4. The screenshots and videos you made, with paths.
5. **What you could not check**, especially anything that only a real Quest can show (frame rate, hand-tracking feel, comfort of the dissolve).
6. A short checklist for my friend with the Quest: what to look at, in order.
7. Anything you noticed that belongs to Phase 2 or 3 (for example the bottle turning partly invisible), without fixing it.
