# Phase 2: the bottle fix and the Mojave world

## Context
Read `CLAUDE.md` and `Docs/STATUS_MojaveGhost.md` first. Phase 0 and Phase 1 are done: Core scene, world registry, start panel, one-world loading and the logger. This session is **Phase 2 (step 2)**: fix the bottle, then turn the Mojave Ghost world into a realistic Mojave desert. The dry run is on **21 Dec 2026**; the plan is to finish this phase on 18 Dec. I have no Quest; a friend tests the APK later.

## Goal
1. **Fix the bottle turning partly invisible** at some angles. Add moving liquid inside the bottle only if time allows.
2. Rebuild the Mojave Ghost world as a **real Mojave**:
   - a rocky high desert in muted beige, grey-brown and dark-rock colours (not golden Sahara dunes)
   - three tones: dawn (TOP), midday (HEART), sunset (BASE)
   - a stone slab next to the participant with a still life of each tone's ingredients

**Out of scope:** hand grip, press-to-spray, test paper and smell gesture (Phase 3); footsteps, ambience, voiceover; the other three worlds. Note problems you see there, but don't fix them.

## The world, as decided
- **Fragrance notes:**
  - Top (dawn): ambrette, naseberry
  - Heart (midday): magnolia, sandalwood, violet
  - Base (sunset): cedarwood, musk, vetiver
  Use exactly these, in panel texts too.
- **Mood, from Byredo's description:** vast, rugged, resilient, serene, elegant. Only the most resilient flowers bloom in the arid landscape. A real place with a quiet, elevated mood, not fantasy.
- **Where the participant stands:** on a low, flat sandstone ledge at the edge of a dry wash.
  - In front: gravel, cobbles and flat desert pavement, with soft sand only in the wash.
  - Far away: the wash leads towards dark volcanic mountains, about 1 km off.
  - Behind: a small rock face, so it never feels exposed.
  - Plants spaced far apart like the real desert:
    - creosote everywhere
    - 2–3 Joshua trees on the left
    - a few Mojave yuccas, cholla and barrel cacti
    - junipers on the far ridge
    - clumps of galleta grass
    - spring flowers in the wash (ghost flowers, desert lily, purple sand verbena)
- **Stone slab:** at table height next to the participant, where the glowing rock and bottle already are. It shows a still life that changes with the tone:
  - **Dawn:** ambrette seed pods and two halved naseberries, dew on the stone. Light: cold blue, pink mountain tops, long soft shadows. Ghost flowers closed.
  - **Midday:** one open magnolia flower, a piece of pale sandalwood, a small bunch of violets. Light: high sun, deep blue sky, short shadows, faint heat shimmer. Flowers open, sand verbena between the rocks.
  - **Sunset:** a cedar branch, a bundle of vetiver roots, and a small dish with a soft warm glow for musk. Light: gold to amber, orange-red mountains, long shadows. Junipers in silhouette, grass moving in the wind.
- **Same layout as the other worlds:** standing spot, bottle spot, panel positions and the end-of-visit panel position stay exactly where the shared world template puts them (see `Docs/AddYourPerfume.md`). Only the surroundings change.
- **Tones are switched by hand** on the existing TOP / HEART / BASE panel. Keep that. Changes between tones blend over 2–3 s, with no sudden brightness jumps.
- **Nothing may block the gaze ray** between the participant's eyes and the bottle: no particles, haze, slab objects or plants in that line. Effects go on layers the gaze ray ignores.

## Step 1: inspect, plan, wait
Report, and change nothing until I say "go":
1. **The bottle bug:** your diagnosis of why the bottle turns partly invisible. Use the Frame Debugger, and check:
   - material render queue and transparency
   - ZWrite and back-face culling
   - sorting between the glass, liquid and label
   - near-clip
   - the shader's stereo / single-pass instanced support
   Include the fix you propose.
2. **How the world is built today:** scenes, objects, lighting, sky, the tone system, and the numbers from `Docs/perf/` after Phase 1.
3. **Your lighting plan.** The rules are at most one realtime light and no realtime shadows, except perhaps on the held bottle. Choose an approach for three tones and explain the trade-offs. For example: bake indirect light and ambient occlusion once, then change a shadowless sun, the sky, fog and ambient colour per tone; or bake three lighting setups. Check what Unity 6000.3 supports with URP on Android before you choose.
4. **Your sky plan:** the three Poly Haven skies below as cubemaps, and how you blend them between tones cheaply (for example a sky shader that blends two cubemaps).
5. **The asset list** with sizes after slimming, and which items you'll model yourself.
6. **Tools:** whether Blender is installed and runs headless (`blender -b --python`). If not, stop and tell me.
7. **Your order of work** and where you would cut if time runs short. My cut order: ghost-flower extras first, then scanned assets (replaced by simple shapes), then the moving liquid. The bottle fix, ground, rocks, sky, light and the slab still life always stay.

## Step 2 (after "go"): build in this order
One commit per sub-step. Run the tests after each.

**2a. Bottle fix.** Fix the cause you found, add a test or a recorded check for it, and take before/after screenshots from the angles where it broke. If the bottle's scale doesn't match the real 100 ml bottle, note it for Phase 3 but don't change the grip here.

**2b. Moving liquid (only if 2a took less than about two hours).**
- A cheap URP shader: a fill level that stays level when the bottle tilts, with a small wobble when it moves.
- It must support single-pass instanced / multiview stereo.
- One draw call, no opaque or depth texture.

**2c. Blockout.** Build the layout with simple shapes first:
- ledge, wash, rock face, mountain silhouettes, plant positions, slab
- standing spot, bottle spot and panels from the template

Take screenshots from the standing spot in four directions, then **stop and show me** before adding real assets.

**2d. Assets: download and slim.**
- **Poly Haven (CC0).** Use the public API at `https://api.polyhaven.com` (look up the file endpoints in its docs). Download to a folder outside `Assets/` at 1K–2K for textures and 1K for models:
  - **Skies:**
    - dawn: `klippad_dawn_1` or `klippad_sunrise_1` (pick whichever looks better)
    - midday: `goegap`
    - sunset: `rogland_sunset`
    The sun direction in each sky must match the light direction you use for that tone.
  - **Ground:** `gravelly_sand`, `sandy_gravel_02`, `mud_cracked_dry_03`, `sand_03`
  - **Cliffs and mountains:** `cliff_side`, `rock_face`, `tiger_rock`
  - **Rocks:** `namaqualand_boulder_02` to `namaqualand_boulder_06`, `namaqualand_boulders_01`, `namaqualand_cliff_01`, `namaqualand_cliff_02`, `namaqualand_rocks_01`, `namaqualand_stones_01`, `rock_boulder_dry`
  - **Dry wood:** `bark_debris_01`, `dead_quiver_branch_01`, `dead_quiver_branch_02`
  - **Distant filler shrubs** as creosote stand-ins: `searsia_lucida`, `wild_rooibos_bush`. These are South African plants, so use them only far away.
- **Slim every model in Blender, headless:**
  1. Decimate to the budget.
  2. Bake the original's detail into a normal map.
  3. Make 2–3 LODs.
  4. Export FBX.
- **Textures:** ASTC, 1–2K, mipmaps on.
- **Storage:** big files go into Git LFS. Keep the originals outside `Assets/`.
- **Credits:** record each asset in the credits file with its licence, plus a "Powered by Poly Haven" credit for the API.

**2e. Mojave plants built in Blender from public-domain photos.**
- **Plants to build:** Joshua tree, Mojave yucca, cholla, barrel cactus, creosote, ghost flower, desert lily, sand verbena.
- **Photo source:** use only photos from NPS NPGallery (`npgallery.nps.gov`, for example the Mojave National Preserve "Joshua Trees" album) whose page says **"Public domain: Full Granting Rights"**. Skip anything marked copyrighted or with partial rights. Save each photo's URL and licence line in the credits file.
- **Up close (within about 15 m):** a simple model with photo-based textures.
  - Joshua tree: low-poly trunk and branches, with leaf clusters as alpha-cutout cards.
  - Cacti: low-poly forms with a photo texture.
- **Far away:** flat photo cut-outs on crossed quads. Remove the background (for example with a sky-colour key, or the `rembg` Python package if it installs), and check the cut-out edges in a screenshot.
- **Check each plant:** a screenshot next to its reference photo, in your report.

**2f. Ingredient still life** for the slab, modelled in Blender at real size:
- ambrette pods
- naseberry halves
- magnolia flower
- sandalwood piece
- violets
- cedar branch
- vetiver roots
- a small dish with a soft emissive glow for musk

Under 5k triangles each, one shared texture atlas if possible. The slab shows the set for the current tone and cross-fades with the tone change.

**2g. Light and sky per tone.** Build the lighting plan I approved, with the three skies, fog and ambient colour per tone. Rebuild the light-probe data. Check the world is the active scene after loading, so its settings apply.

**2h. Life, kept cheap.**
- Wind sway on grass and shrubs in the vertex shader.
- Pollen or dust motes: one particle system, at most 300 particles, unlit.
- Optional light rays at dawn and sunset as soft cards.
- No screen-space effects.

**2i. Ghost flowers (optional, last).** Only if everything else is done. They're closed at dawn and open at midday. Leave the "bloom where the spray lands" effect for Phase 3, and only if the team says every world gets a signature moment.

## Checks
- **Numbers:** after each of 2c, 2d–2f and 2g, re-measure draw calls, SetPass calls and triangles from the standing spot, in four directions per tone. Add them to a new `Docs/perf/phase2.md` next to the Phase 1 numbers. Any view over 150 draw calls or 150k triangles gets fixed before you continue: LODs, merging, atlases, cull distances, or fewer objects.
- **Look:** record one MP4 in the Meta XR Simulator (start panel, ENTER, dissolve, each tone, end), plus a screenshot per tone in four directions. Save them in `Docs/review/2026-12-18/phase2/`.
- **Tests:** all tests green, plus a check that no object sits between the standing spot and the bottle on a layer the gaze ray hits.
- **Build:** the APK builds; report its size. If it grew by more than 50 MB, find out why.

## Done when
- [ ] The bottle no longer disappears from any angle (before/after screenshots).
- [ ] The world matches the description above in all three tones, in the same layout as the template.
- [ ] Every view is within the draw-call and triangle limits.
- [ ] Every asset has a licence entry in the credits file.
- [ ] Tests green, the APK builds, nothing pushed.

## Report
1. Changes and commits.
2. Before/after numbers.
3. Screenshots and video paths.
4. **What you could not check** (Quest frame rate, comfort, how the colours look in the headset).
5. What you cut and why.
6. A checklist for my friend with the Quest.
7. Anything for Phase 3.

Also update `Docs/STATUS_MojaveGhost.md`, `Docs/AI_Usage_Log.md`, and `Docs/AddYourPerfume.md` (asset pipeline and budgets, so teammates can repeat it for their worlds), and save this prompt as `Docs/prompts/phase-2.md`.
