# Phase 5: make the Mojave Ghost world look and sound real

You are the lead technical artist on Perfume Journey VR (Unity 6000.3, URP, Quest 3). The interactions work. The world around them is still weak. This phase changes **the world only**: light, ground, distance, plants, ghost flowers, sound.

Read first: `CLAUDE.md`, the top of `Docs/STATUS_MojaveGhost.md`, `Docs/art/LookTarget.md`, `Docs/art/AgentRules.md`. Save this prompt as `Docs/prompts/phase-5-world-quality.md`.

## Rules for this phase

- **Project:** `/Volumes/ssdmain/unity/tryout`. **Branch:** start from the **local** `ughurlu/mojave-steps` (at or after `d47045e`, 22 Dec). It is newer than anything online: it holds `journey/mojave-Interactions` plus 14 local commits. Never reset it to an online branch. Create `ughurlu/mojave-world-quality` from it. This replaces the branch name in `CLAUDE.md` for this phase. The team repo is the remote `journey`, not `origin`. Never push unless I ask.
- **Uncommitted files:** 66 changed materials (65 of them in `Assets/_Project/ESSENCE`) and one PDF were lying around on 22 Dec. They are not part of this work: don't commit, revert or delete them.
- **Everything heavy stays on the SSD.** The Mac's own drive is nearly full.
  - Raw assets: `Art/Incoming/`. Blender files, renders and scripts' output: `Art/Work/`. APKs: `Builds/`.
  - Start Blender and long scripts with `TMPDIR=/Volumes/ssdmain/unity/_cache/tmp`, and set Blender's render output and cache paths to `Art/Work/`.
  - In Phase 5.0, check where Unity keeps its global and lighting caches. If they are on the Mac's drive, tell me the size and how to move them to `/Volumes/ssdmain/unity/_cache/`. Change nothing global without my yes.
  - Before each Blender or Unity job, check that `/Volumes/ssdmain` is mounted. If not, stop.
- **Do not change** the interactions, cards, tone panel, bottle, still life, logging, timings, standing spot, slab or strip position. The study needs them the same in all four worlds.
- **One phase at a time.** Plan it, wait for my "go", build it, show me before/after stills, stop. Commit per sub-step.
- **Scenes come from the editor scripts** (`PerfumeSetup.Mojave.cs`, `PerfumeSetup.MojaveLand.cs`, `scatter_rules.json`, menu 5a). Extend them; don't hand-edit scenes.
- **Look at your own pictures.** After each change run `Tools/unity_batch.sh review Capture_Bookmarks <folder>`, open the images, and compare them with `Docs/art/reference/`. Fix what you see before showing me. At most 3 rounds per phase, then show me the best one.
- **Independent review.** Before each stop, give the stills to the `art-reviewer` agent. The one who builds doesn't grade.
- **Say what you couldn't check.** Editor stills prove nothing about Quest frame rate or colours.

**Skills:** use these if installed; if one is missing, tell me and carry on.
- Unity plugin, `using-unity`: read its `unity-pipeline` (driving the open Editor), `craft-game-floors` (only the scene-lighting, game-audio and visual-scorecard parts; keep our art direction) and `optimize-audio`.
- Meta VR plugin: `hz-quest-verify-first` before any Quest claim, `hz-unity-code-review` for shaders and rendering, `hz-perfetto-debug` when a headset is connected, `hz-xr-simulator-control` for simulator video.
- Blender: keep using headless Blender with scripts in `Tools/Blender/`. It is repeatable and already works.
- Repo agents in `.claude/agents/`: `blender-environment`, `blender-flora`, `shader-artist`, `sound-designer`, `art-reviewer`. Their files already point to this project folder.

## Build from separate parts, then assemble

Every plant, rock, ground texture and sound is its own asset. The world is assembled from them by script. The other three worlds will be built the same way, so make this reusable:

- **Input:** `Art/Incoming/<world>/` with `models/`, `textures/`, `sounds/`, `references/` and `sources.csv` (file, link, author, licence, what it is for). Teammates fill this folder; they don't open the Unity scenes. Reject any file without a clear licence and list it for me.
- **Prepare each asset alone:** real-world scale, pivot at the foot, fewer triangles, LODs, 1-2K textures, and one preview picture. I approve the previews before anything is placed.
- **Assemble by script:** a placement file per world (like `scatter_rules.json`) says what goes where, how many, and in which groups. Swapping one asset must not mean rebuilding the rest.
- **Merge only at the end:** the builder combines the placed parts per area, as it does now, to keep draw calls low. The separate originals stay the source.
- **Light everything together:** shadows, contact shading and colour are baked after assembly, or the parts look pasted in.
- In Phase 5.7, document this in `AddYourPerfume.md` and prove it by assembling a small test patch in the template world from an example folder. Remove the patch afterwards.

## The asset kit

I collected the raw assets in `Art/Incoming/mojave/`, with `sources.csv` listing link, author and licence for every item. `Art/` is ignored by Git; keep it that way. Older downloads are in `/Volumes/ssdmain/unity/mojave-sources/` (Poly Haven rocks, NPS plant photos).

In Phase 5.0:

- Check that every file opens, and tell me what is missing.
- Use the kit first. If you need something else, ask me before downloading it.
- `tools/` can fetch everything again except the six Freesound files.

## What is wrong now

Judged from `Docs/review/2026-12-19/phase4/wave2_final/` and the simulator stills in `Docs/review/2026-12-21/`. Check each point yourself before fixing it.

1. **The ghost flower is missing from its own world.** Nothing grows within 6.15 m of the visitor, and the flowers in the wash are specks. This is the biggest story problem.
2. **The ground is one big grey gravel sheet.** It fills almost half the view, tiles visibly, and looks like road aggregate. It turns into smooth, bare sand at a visible line.
3. **The middle distance is empty.** Shrubs are dark, cabbage-shaped cut-outs, evenly spaced on bare sand. In `midday_cinder-cones_joshua-yucca.jpg` low grey and gold shrubs cover most of the ground.
4. **The mountains look like folded curtains:** soft vertical streaks, no rock, ridges or gullies.
5. **Dawn and sunset are too alike and too dark.** The sunset sky has no sunset in it.
6. **The slab** looks smeared on its sides, and its undercut makes it seem to hover.
7. **Every sound is synthesised:** 12-second mono loops at 22 kHz. There are no footsteps.

Average colours I sampled from the front view, against `LookTarget.md`:

| Tone | Area | Now | Target |
|---|---|---|---|
| Dawn | horizon | `#A9ABB9` grey | `#F2B48A` peach |
| Dawn | near ground | `#49404C` very dark | `#A89484` |
| Midday | near ground | `#807060` | `#C8B08C` |
| Sunset | horizon | `#D2C8C9` near white | `#F08A3C` amber |
| Sunset | near ground | `#463132` very dark | `#C9925E` where lit |

The targets were judged by eye, so treat them as a direction, not exact values.

## Phase 5.0: baseline

1. Create the branch and capture "before" stills for all tones and views.
2. Write a small script that samples the areas in the table from the stills, so colour is measured each round.
3. **Find the real performance room.** Our limits (150 draw calls, 150k triangles) are self-imposed. Meta's guide gives 1.3–1.8 million triangles and at least 200–300 draw calls for Quest 3: https://developers.meta.com/vr/documentation/unity/unity-perf/ (page dated October 2024). We are at about 55–65 draw calls and 138–141k triangles, and the repo has no Quest frame time.
   - First fix the known hand error in `STATUS_MojaveGhost.md` ("Fix before measuring frame rate"): it throws 4 errors per frame and would spoil the measurement.
   - If a Quest is connected, record frame time in each tone.
   - If not, prepare an APK and a 5-minute measuring checklist for me.
   - Work to **500k triangles and 150 draw calls per view**. Ughurlu decided this on 22 Dec; it replaces the 150k triangle limit in `CLAUDE.md` for this phase. An earlier build ran fine on a Quest, but without FPS numbers, so this is still unmeasured. Don't wait for a measurement.
   - It is a ceiling, not a goal. Spend it where the visitor looks: ghost flowers, plants and ground within 15 m.
   - Overlapping cut-out leaves can cost more than triangles. Keep leaf cards tight to the leaves, avoid stacking many layers in one view, and report the overdraw.
   - **Make detail adjustable:** one density setting for shrubs, grass and small stones with three levels (full, medium, low), so a slow Quest result is fixed by rebuilding at a lower level, not by redoing work. The ghost flowers stay the same at every level.
   - After Phase 5.4, build an APK and stop for a Quest test. Below 72 fps: go down one level and test again.

**Stop:** baseline stills, numbers, plan.

## Phase 5.1: light, sky and colour

Do this first. It changes every surface, so later work must be judged under it.

- **Dawn:** a clear peach band at the horizon, cool blue shadows, readable ground. Fresh, not gloomy.
- **Midday:** lighter, warmer ground, deep blue sky, crisp shadows, a few thin clouds.
- **Sunset:** amber horizon, purple-blue above, warm rim light on plants, long shadows. The kit has 2 dawn, 2 midday and 3 sunset skies. Show me each one behind the scene; I choose.
- The sun in the sky, the light direction and the baked shadows must agree.
- Raise shadow brightness with ambient light. Don't flatten contrast.
- HDR and post-processing stay off. Do colour in the sky textures, light, fog and materials.
- The ingredient responses (cedar, naseberry, magnolia) tint sun, sky and fog. They must still read on top of the new values.

**Done when:** a stranger can name the time of day from one still, and all sampled colours have clearly moved towards the target. **Stop.**

## Phase 5.2: ground and slab

- Replace the uniform gravel with **sandy desert soil**: warm sand and fine grit, gravel in patches, a few areas of cracked crust, and paler sand in the wash. The visitor should feel they stand on sand.
- Hide tiling: vary by large noise, rotate or offset the second sample, and blend by height. No visible line between areas. Stay within 5–6 texture reads.
- Add real relief within 8 m: small stones sunk 20–40%, twigs, small drifts against stones. Keep the teleport floor flat and clear.
- Use the grounds, stones and dead wood in the kit. `gravelly_sand` and `sandy_gravel_02` are the two main options; both are redder than the Mojave, so shift them towards tan. `sandy_gravel` suits the wash and `mud_cracked_dry_03` the crust.
- Slab: same position, top height and colliders. Fix the stretched sides (triplanar or new UVs), bank sand around its foot and add a contact shadow so it sits in the ground.

**Stop.**

## Phase 5.3: the distance (prototype, then decide)

This is only for the far background. Everything closer stays separate 3D parts. Real shrub cover to the horizon is too heavy as geometry. The visitor stays within 6 m of the centre, so depth beyond about 120 m hardly changes. Test the standard VR answer, a **pre-rendered distance ring**:

1. In Blender, assemble the land from 120 m outwards from the same separate assets, at full quality: dense shrub cover, eroded volcanic ranges with ridges and gullies, long slopes, and the cinder cone at its current bearing.
2. Render a 360° strip from the standing spot at 1.6 m, once per tone, with that tone's sun, a transparent sky and the Standard view transform. Use about 8192 × 1024 per tone, stored as two 4096 halves (ASTC). This is an approved exception to the 2K limit. The Mac has 8 GB, so render in slices.
3. Show it in Unity on a curved ring inside the sky. It must cross-fade with the tones, dissolve with the world and follow the same sky and fog tints as the ingredient responses.
4. Blend ring and real ground between 90 and 130 m so there is no seam. Check from the centre **and** from the edge of the teleport area.

Prototype **midday only**. Compare it with improved mountain meshes in the same view.

**Stop:** show both, with triangles, draw calls and texture memory. I choose.

## Phase 5.4: plants

- **Low shrubs are the missing layer.** Add white bursage, a grey-green mound 30–60 cm high, and dry golden grass between the larger plants. Build 3–4 variants with airy, twiggy outlines.
- Replace the far cabbage cut-outs with cards rendered from our own good shrubs. Match their brightness to the near plants.
- **Place like nature:** groups with bare gaps, denser along the wash, mixed sizes and ages, some dead plants. No even spacing. Keep the ±15° view corridor free of tall plants, but let low shrubs into it.
- Fewer dark greens: olive, sage, straw and grey.
- For twigs and structure, use the scans in the kit: `wild_rooibos_bush`, `searsia_burchellii`, `searsia_lucida`, and `grass_medium_02` cut into single tufts. They are South African plants, so match shape and colour to the real bursage and creosote photos in `references/`. No quiver trees: they don't grow in the Mojave.
- These scans are very heavy (`searsia_burchellii` has 1.4 million triangles). Never import one into Unity without reducing it.
- Gentle wind on grass, flowers and shrub tips. Trees, cacti and yucca stay still.

**Stop.**

## Phase 5.5: the ghost flower (the hero)

The perfume is named after *Mohavea confertiflora*. The visitor must notice it within 10 seconds, without being told.

- **Model:** a new close-up plant, 15–45 cm. Pale cream, almost see-through cup-shaped flowers with frilled edges and small maroon spots inside, on hairy grey-green stems. The kit has 17 close-up photos in `references/ghost-flower/`. They are CC0, so you may also cut petal textures from them; candidates are marked in `sources.csv`. Get the details right: the dark red blotch and yellow centre, the spots, the ragged petal edges and the long pointed leaves. At most 3k triangles close up, with LODs.
- **Material:** petals glow softly when the sun is behind them. Use the existing petal shader. This look is what makes it a "ghost".
- **Placement:** 5–7 small clumps, 15–25 plants in all. The slab hides the ground straight ahead until about 3.1 m, so put clumps:
  - beside the slab at about x ±1.3 to 2 m, z 0.9 to 2 m (keep the tone panel side clear)
  - ahead at z 3.1 to 4.5 m
  - thinning out towards the wash, so they lead the eye there
- Keep them out of the walking area in front of the slab, away from the strip and bottle, and below the slab top.
- **Tones:** half closed at dawn, open at midday, glowing against the low sun at sunset. Visual only: no grabbing, card or log event.

**Stop.**

## Phase 5.6: sound

First run `git fetch journey` and check for an `audio/mojave-ghost` branch. If a teammate has one, stop and ask me.

The sounds are in the kit under `sounds/`. All six Freesound files are there. Check each licence on its own page again before use.

| Use | Source | Licence seen | Note |
|---|---|---|---|
| Wind bed | https://freesound.org/people/dhallcomposer/sounds/697217/ | CC0 wording | 41 s, 48 kHz, made to loop |
| Sunset crickets | https://freesound.org/people/felix.blume/sounds/166176/ | CC0 | recorded in the Mojave near Joshua Tree |
| Steps, main | https://freesound.org/people/felix.blume/sounds/705745/ | CC0 | sand and gravel path in a desert; filter out road hum |
| Steps, second take | https://freesound.org/people/felix.blume/sounds/705747/ | CC0 | same recordist |
| Steps, backup | https://freesound.org/people/derjuli/sounds/426226/ | CC0 | sandy, gravelly ground |
| Soft sand layer | https://freesound.org/people/kessir/sounds/264124/ | CC0 | made with rice; mix in quietly |
| Dawn birds | cactus wren, Gambel's quail, black-throated sparrow and mourning dove in the kit | CC0 | real desert birds from phone recordings: filter hiss, trim to single calls, no voices or traffic |
| Dawn background | https://www.nps.gov/subjects/sound/sounds-dawnchorus_bryce.htm | public domain | only 10 s, Bryce Canyon; keep faint |
| Distant raven, bee | https://www.nps.gov/subjects/sound/gallery.htm | public domain | rare single sounds |

- **Beds:** stereo, 44.1 or 48 kHz, 40 s or longer, seamless. Test by rendering three loops in a row. Cross-fade with the tone through the existing mood system.
- **Single sounds:** mono, placed in 3D, at random gaps of 15–40 s, so nothing repeats on a pattern.
- **Footsteps:**
  - Cut 8–12 clean single steps per surface (sand, gravel).
  - Play one when the head has moved about 0.65 m sideways at walking speed, and one per teleport. Nothing for leaning, nodding or crouching.
  - Never the same clip twice in a row; vary pitch and volume slightly.
  - Pick the surface from the ground under the visitor.
  - The **system goes into the shared template** for all four worlds; the clips belong to each world. Add tests for the distance, lean and teleport rules.
- **Balance:** wind quiet, steps just audible, ingredient sounds always on top. Use the same loudness targets in every world.
- `ffmpeg` and `sox` were not installed on this Mac. Ask me before installing anything.
- Keep the old sounds until I have listened to the new ones.

**Stop:** give me a 60-second preview per tone to listen to.

## Phase 5.7: check and freeze (by 12 January; pilot is 18–19 January)

- Before/after sheets for all tones and views next to the references, and a simulator video of a full visit.
- EditMode and PlayMode tests, the silent-bug scan, and menu 5a run twice with no change the second time.
- Draw calls, triangles, texture memory and APK size, before and after.
- An APK and a short headset checklist: frame rate per tone, shimmer on ground and plants, ring seam, brightness, sound balance, comfort.
- If the Quest drops below 72 fps, cut in this order: far shrub density, grass, stones, ground texture reads. Never cut the ghost flowers.
- Update `STATUS_MojaveGhost.md`, `AI_Usage_Log.md`, `CREDITS.md`, `TestingChecklist.md`. Add a "world quality bar" section to `AddYourPerfume.md`, so the other three worlds can reach the same level.

## Start now

Do Phase 5.0 only up to the plan. Tell me in at most 15 lines what you found, where you disagree with my list, and what you need from me. Then wait for "go".
