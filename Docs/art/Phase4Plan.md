# Phase 4 wave plan (written 2026-12-18 05:40, before "go")

Spec: `Docs/prompts/phase-4-polish.md`. How it runs: `Docs/prompts/phase-4-parallel.md`. Agent rules: `Docs/art/AgentRules.md`,
agents in `.claude/agents/`. Fallback build: `Builds/PerfumeTryout_phase3_fallback.apk` (Phase 3, 109.0 MB, not in git).

## Machine

MacBook Air M2, 8 cores, **8 GB memory**, macOS 26.2. Internal disk 24 GB free; the project's SSD 1.8 TB free. Blender 5.3
headless works (Python 3.13 with numpy). System `python3` 3.9 without numpy or Pillow; no ffmpeg, sox or ImageMagick (`sips`
and `afconvert` exist). Unity 6000.3.26f1 in batch mode.

Memory is the limit: a Unity batch run takes about 3 GB and a Blender run up to 1.5 GB. So at most 2 Blender agents at once,
and the other two agents in a wave are the light ones (research, shaders: no Blender). If the Mac starts swapping, the lead
pauses one Blender agent.

## Waves and times (wall clock; the lead works in Unity at the same time)

| Wave | Who, in parallel | What | Estimate | Ends with |
|---|---|---|---|---|
| 1 | art-researcher, blender-environment, blender-flora, shader-artist; then blender-product when a slot frees | A1/A3 references and look target (~1.5 h); C land (~4–5 h); D plants and rocks (~5–6 h); shaders (~2–3 h); E bottle and still life (~3–4 h) | 6 h | **Checkpoint 1**: look target, reference sheet, quick-win before/after, first previews |
| 1, lead | — | A2 camera bookmarks and "before" sheets (2 h); F quick wins: hide unbuilt slots, smaller tilted tone panel, softer motes kept off the eye-bottle line, label the same in every tone (3 h; the neutral hand is done in Phase 3); scatter script for `distribution.json` (1.5 h); light per tone from the look target (1 h) | 7–8 h | the lead is the bottleneck of wave 1 |
| 2 | the agents that own each problem, in parallel | import, compile shaders, bake per tone, sheets, art-reviewer, fixes; at most 3 rounds of ~3 h | 9 h | **Checkpoint 2**: after sheets next to references, reviewer's list, performance table, what is open |
| 3 | sound-designer only if there is time | full tests (plus hidden slots, label colour, gaze on the new bottle), simulator MP4, APK `dryrun-rc1` with the build number on the start panel, docs | 3 h | final report and the Quest checklist |

About 20 hours in all, with your answers at the two checkpoints. Starting at 06:00 on 18 Dec, checkpoint 1 lands around
13:00–14:00 on 18 Dec, checkpoint 2 around midday on 19 Dec, and the release candidate on the evening of 19 Dec, so your
friend can test it on 20 Dec. If wave 2 has not converged by the evening of 19 Dec, wave 3 starts with what works; if even
that is late, the friend tests the Phase 3 fallback, which already has the grip, press-to-spray and the test paper.

## Cut order (first to go)

G sound → spring flowers (D, P2) → near detail (twigs, cracks) → start-room redesign (F) → third integration round →
still-life tray/cloth (keep the items).

## Risks

- **Usage:** four agents at once spend the plan's usage quickly (the last session hit the limit). If a limit hits, the lead
  stops starting agents and reports which were running and what each had finished.
- **Memory:** 8 GB with Unity and two Blender runs is tight; see above.
- **Scenes:** only the lead edits scenes, so agent output waits for the lead; the lead keeps Unity work in small commits.
- **Nothing can be checked on a Quest** before the friend's test: frame rate, colours on the display and comfort stay open.
