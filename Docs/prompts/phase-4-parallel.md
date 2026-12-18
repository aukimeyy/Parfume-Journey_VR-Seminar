# Phase 4 with subagents: run the polish pass in parallel

## Context
Read `CLAUDE.md` first. The **spec** for this pass is the polish prompt: if `Docs/prompts/phase-4-polish.md` is missing, save the polish prompt I give you there first. It lists what to build (sub-phases A–H), the problems found in the review video, priorities (P1/P2/P3) and budgets.

**This prompt changes only how the work is run.** You become the **lead and integrator**, and specialist **subagents** do the asset and shader work **at the same time**, so the pass fits before my friend's Quest test on **20 Dec**.

## Why the work is split this way
Unity is the bottleneck: one project can only be open in one Unity instance, and scene files merge badly. This Mac is a MacBook Air, so CPU, memory and heat are limited. So:
- **Only you (the lead) open Unity, edit scenes, bake lighting, run tests, build, and commit to Git.**
- **Subagents never open Unity and never run Git.** They work outside `Assets/` and hand over finished files.
- **Running at once:** at most **4 subagents**, and at most **2 headless Blender processes**. If the Mac gets slow or hot, run fewer.
- **Folders:** each subagent writes only into its own folder, so nobody overwrites anyone:
  - `Art/Incoming/<agent-name>/` for deliverables
  - `Art/Work/<agent-name>/` for source and scratch files
- **Manifest:** every delivery comes with `Art/Incoming/<agent-name>/manifest.json`, listing per file:
  - file name and type
  - triangle count per LOD
  - texture sizes
  - where it goes in the scene
  - source URL and licence
  - known issues

## Step 1: set up the team (then stop)
1. Check what this Mac can run: Blender version and headless run (`blender -b --python`), free disk space, RAM, Python and pip packages. Report it.
2. Create these subagents as files in `.claude/agents/`. Each gets a name, a one-line description and only the tools it needs. Copy the rules in its bullet list into its instructions, and tell every one of them to read `CLAUDE.md` and the spec section it owns.

**`art-researcher`** (sub-phase A1, A3). Tools: web search, web fetch, Read, Write, Bash (only for downloads and image resizing).
- Builds `Docs/art/reference/` from NPS NPGallery photos marked "Public domain: Full Granting Rights". Saves the URL and licence line of each photo in `Docs/art/reference/SOURCES.md`.
- Writes `Docs/art/LookTarget.md` exactly as the spec describes (per tone: sun direction, palette, fog, ambient, mood; plus the front-view composition).
- Describes the real Mojave Ghost bottle's proportions, glass, cap and label from the brand's own product pages, in words only.
- Never downloads copyrighted brand images into the repo.

**`blender-environment`** (sub-phase C). Tools: Read, Write, Bash.
- Builds in headless Blender:
  - three layers of rounded volcanic Mojave ranges, with long slopes (bajadas) and no seam with the ground
  - a gently undulating terrain mesh around the standing spot, with vertex colours for 3 texture layers (desert pavement, gravel, wash sand)
  - the meandering wash with eroded banks
- Bakes textures and makes LODs. Exports FBX with a manifest.
- Downloads the Poly Haven ground and cliff textures it needs through the public API, at 1–2K.
- Renders a preview PNG of each asset from the participant's viewpoint (1.6 m eye height at the standing spot; coordinates come from the lead).

**`blender-flora`** (sub-phase D). Tools: Read, Write, Bash, web fetch.
- Builds:
  - Mojave yucca (rosette of stiff blue-green sword leaves, with a skirt of dead leaves)
  - 3–4 creosote variants
  - cholla, barrel cactus, galleta grass clumps
  - ghost flower, desert lily and sand verbena drifts
  - 4–6 varied Joshua trees, based on the existing one
  - far-away cut-out cards for each plant
- Slims the Poly Haven boulders and stones (decimate, normal-map bake, 2–3 LODs).
- Textures from Poly Haven or public-domain NPS photos only, with the licence in the manifest.
- Delivers a placement-rules file (`distribution.json`) for the lead's scatter script: spacing per species, clustering, density near the wash vs. on the plain, sink depth for rocks.
- Renders a preview sheet comparing each plant with its reference photo.

**`blender-product`** (sub-phase E, models only). Tools: Read, Write, Bash.
- Remodels the bottle at real 100 ml size from the researcher's description: glass body with a thick base, liquid volume, cap, and a label mesh with a crisp white label texture.
- Builds the still-life items at real scale, under 5k triangles each, on one shared texture atlas:
  - ambrette pods, halved naseberries
  - magnolia flower, split sandalwood, a small bunch of violets
  - cedar branch, vetiver root bundle, a stone dish for musk
  - a stone tray or linen cloth to arrange them on
- Delivers one arrangement layout (positions) per tone that fits the slab, plus preview renders.

**`shader-artist`** (shaders for B, E, F and D). Tools: Read, Write, Edit.
- Writes URP shaders as HLSL `.shader` files. Every shader must support single-pass instanced / multiview stereo (Unity's XR macros), use no opaque or depth texture grab, and draw in one pass.
- The shaders:
  1. **bottle glass:** Fresnel, reflection-probe sampling, faked refraction offset, rim glow from the sun colour
  2. **liquid:** fill level that stays level, small wobble
  3. **terrain:** 3-layer blend from vertex colours, plus a macro colour-variation texture
  4. **vegetation:** cut-out with subtle vertex wind sway, plus a version without sway
  5. **engraved ring glow** on the slab
  6. **dissolve:** soft fade through warm white, no patterns
  7. **soft mote particles**
- Checks every API and macro name against the installed URP package in `Library/PackageCache/` (read-only).
- Delivers the shaders plus a short note per shader on how to set its material. The lead compiles and tests them in Unity and sends errors back.

**`sound-designer`** (sub-phase G). Tools: Read, Write, Bash, web search, web fetch.
- Makes:
  - ambience loops per tone (dawn: still air and a distant bird; midday: dry wind and a faint insect buzz; sunset: warm wind and crickets)
  - footstep sets for gravel, wash sand and rock, 6–8 each
  - spray puff, dissolve swell, UI click
- Uses only CC0 sounds downloadable without a login, or synthesised sounds.
- Checks each file by its waveform, spectrogram and loudness: loops seamless, about −23 LUFS for ambience and −18 for one-shots, no clipping.
- Delivers WAV files with a manifest (source and licence).

**`art-reviewer`** (read-only critic). Tools: Read only.
- After each integration round, reviews the camera-bookmark contact sheets against `Docs/art/reference/` and `LookTarget.md`, as a demanding senior VR art director.
- Returns a ranked list of the 10 most visible problems, each with the view, what's wrong, and which agent should fix it.
- Never edits anything.

3. **Stop.** Show me the agent files, the machine check, and the wave plan below with time estimates. Wait for my "go".

## Step 2: wave 1, everyone in parallel (after "go")
**Subagents, started together in one batch:** `art-researcher`, `blender-environment`, `blender-flora`, `shader-artist`.
**Next batch, as soon as any of them finishes:** `blender-product`, then `sound-designer` (only if there's time; sound is P2/P3).

**You (the lead), at the same time, in Unity:**
1. Build the camera-bookmark tool (spec A2), and capture the "before" sheets for all tones.
2. Do the quick wins from spec F that need no new assets:
   - hide unbuilt bottle slots and their placeholder cards
   - tone panel smaller and below eye height, tilted, in the template position
   - motes smaller and softer, kept out of the line between the eyes and the bottle
   - neutral hand material
   - the label stays the same colour in every tone
3. Write the scatter script that reads `distribution.json` (Poisson-disk sampling with clusters, rocks sunk into the ground), so it's ready when the flora arrives.
4. Prepare the lighting setup per tone from the look target as soon as the researcher delivers it: sun direction matching each sky, distance fog, ambient, one reflection probe per tone.
5. Commit after each item. Run the tests.

**Checkpoint 1: stop and show me:**
- the look target
- the reference sheet
- before/after sheets of the quick wins
- the first previews from each Blender agent

I approve or redirect each work stream in one go.

## Step 3: wave 2, integrate and fix in rounds
1. Import each delivery from `Art/Incoming/` into `Assets/`:
   - check the manifest
   - set import settings (ASTC, mipmaps, LODs)
   - make prefabs
   - place them, using the scatter script for flora and rocks
2. Compile the shaders. Send any compile errors back to `shader-artist` and keep working while it fixes them.
3. Bake the lighting per tone. Capture the bookmark sheets.
4. Run `art-reviewer` on the sheets.
5. Send each problem to the agent that owns it. **Fix rounds run in parallel:** for example `blender-flora` fixes plant shapes while `blender-environment` fixes the mountain seam and you adjust light and fog.
6. Stop after **at most 3 rounds**, or when the reviewer's top problems are minor.
7. After every round, measure draw calls, SetPass calls, triangles and texture memory per tone and view. Any view over 150 draw calls or 150k triangles is fixed before the next round: LODs, atlases, cull distances, fewer objects.

**Checkpoint 2: stop and show me:**
- the after sheets next to the references
- the reviewer's last list
- the performance table
- what's still open

## Step 4: wave 3, finish and freeze (spec H)
1. Integrate sound if `sound-designer` delivered and there's time. Otherwise leave it for the pilot.
2. Run the full tests, including the new ones from the spec: hidden slots, label colour constant, gaze ray hits the new bottle.
3. Record one full simulator MP4.
4. Build the APK and tag it `dryrun-rc1`. Show the build number on the start panel. Keep the previous APK as a clearly named fallback.
5. Update the docs:
   - `STATUS_MojaveGhost.md`, `AI_Usage_Log.md` (list which agent made what), `TestingChecklist.md`, credits
   - `AddYourPerfume.md`: the quality bar, the agent setup and the asset pipeline, so teammates can run the same team on their worlds

**Final report:**
- what changed
- before/after sheets
- performance table
- what you could not check (Quest frame rate, colours on the Quest display, comfort)
- the checklist for my friend's Quest test

## Rules for the lead
- You are the only one who touches `Assets/`, scenes, project settings and Git. Commit after every integrated piece, never push.
- Give each subagent a self-contained task. It can't see this conversation, so tell it: the spec section, the standing-spot coordinates, budgets, output folder, and what "done" means.
- Subagents work in parallel only when their outputs don't depend on each other. Don't start an agent whose input isn't ready yet; give it a different task instead.
- If a subagent's delivery is worse than what's already in the build, don't import it. Say so and send it back once with the reviewer's notes; if it's still worse, keep the old one.
- Watch the clock. If wave 2 isn't converging by the evening of 19 Dec, stop adding and go straight to wave 3 with what works.
- Parallel agents use up the usage plan faster. If you hit a limit, tell me which agents were running and what each had finished.
- Save this prompt as `Docs/prompts/phase-4-parallel.md`.
