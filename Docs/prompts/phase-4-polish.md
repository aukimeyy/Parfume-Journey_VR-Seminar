# Phase 4: professional polish pass on Mojave Ghost

## Context
Read `CLAUDE.md` and `Docs/STATUS_MojaveGhost.md` first. Phases 0–3 are done and work. This pass raises the **quality to a professional level**, the way a senior VR art director and technical artist would. The world must feel like a real place and like a luxury brand experience, and the bottle must read as a premium product.

**Constraints:**
- Dry run on 21 Dec 2026. My friend tests the APK on a Quest on 20 Dec, and after that only bug fixes are allowed.
- All the rules in `CLAUDE.md` still apply: hands only, 72 fps budget, no post-processing, at most one realtime light, the same layout in all four worlds, logging must not break.

**How we work:** one sub-phase at a time, in the order below. Each sub-phase ends with **before/after screenshots from the fixed camera bookmarks** (A2). Then **stop and wait for my "go"**, because I review every step. Commit after every sub-phase. Run the tests every time.

Priorities: **P1 = must have for the dry run, P2 = if time allows, P3 = for the January pilot.** If time runs out, drop P3 first, then P2. Never leave a sub-phase half done; revert it instead.

## What the review video showed (fix all of these)
I reviewed a 42 s simulator recording of the current build. These are the problems, with timestamps:

**Start (0–7 s)**
- The ID keyboard and the world-code panel float in an empty flat grey void. A participant's first impression is "unfinished".

**Showroom (8–12 s)**
- **Lighting:** flat and shadowless. No light design on the products, no contact shadows, so objects look pasted on.
- **Placeholder cards:** "YOUR NAME / PERFUME 2 / Empty slot" are visible. Placeholder content must never reach a participant.
- **Bottles:** they look like grey-capped jars on white pucks. The table has a harsh orange edge line, and the walls are bare and untextured.

**Dissolve (13–17 s)**
- High-contrast pink, grey and white blotches cover the view, and the showroom cards stay visible through them. It looks like a rendering glitch, and large high-contrast patterns moving across the whole view are uncomfortable in VR.

**Mojave world, all tones (18–42 s)**
- **Mountains:** sharp, spiky, flat-grey, low-poly peaks with one uniform colour. They look like the Alps, not the Mojave. The real ranges are rounded, dark volcanic mountains with long gentle slopes running down to the desert floor. There's no colour fade with distance, and a hard seam where the flat ground meets the mountains.
- **Ground:**
  - a huge flat plane, evenly lit, with visible repetition
  - no desert pavement detail near the participant
  - the wash is a smooth sandy channel with no banks or cobbles
- **Rocks:** smooth blobs sitting on top of the ground instead of sunk into it. One red rock looks like a clay egg. Some black rocks look like plastic.
- **Plants:**
  - The "yuccas" look like palm trees: a green crown on a thin stick.
  - The green shrubs are identical round balls, evenly scattered like noise.
  - The flowers are bright purple and white discs that look like candy.
  - Joshua trees are the best asset but are used only once or twice.
  - Placement is uniform; real desert plants cluster along the wash and in low spots.
- **Light and colour:**
  - Dawn and sunset look almost the same (pink-purple wash).
  - Midday is a washed-out grey-beige with a plain gradient sky and no clouds.
  - There's little contrast or depth.
- **Slab still life:** primitives, not a still life. A wooden cylinder, a brown cube, a twig, a flat yellow disc for musk, and a bright white ring marker that looks like a UI target.
- **Bottle:** the glass looks milky and plastic, with no reflections. The label changes colour between tones (blue at dawn, pink at sunset), which makes the brand look inconsistent. The cap is a flat grey dome.
- **Tone panel:** large, at eye height. It blocks the horizon and half the scene, and moves between left and centre.
- **Floating motes:** too big and too white. They read as dust on the lens or UI dots, not pollen.
- **Hands:** an orange block-like shape at the bottom right, probably the hand visual or its material.
- **Sound:** the video has no audio. Check whether the build has any.

## A. Art direction first (P1)
**A1. Reference board.** Collect references in `Docs/art/reference/`. Reference images are for our eyes only and never go into the app:
- 4–6 public-domain NPS NPGallery photos per tone (Mojave National Preserve / Joshua Tree NP: dawn, midday, sunset), marked "Public domain: Full Granting Rights"
- 2–3 photos each of a Mojave dry wash with cobbles, desert pavement, creosote, Mojave yucca and the volcanic ranges (for example the Cima Dome area)
- for the bottle: describe the real Mojave Ghost bottle's proportions, glass, cap and label in words, from the brand's own product pages

**A2. Camera bookmarks.** An editor tool that places the camera at the standing spot at eye height (1.6 m) and renders 6 fixed views per tone:
1. front horizon
2. left 60°
3. right 60°
4. the slab from above at 45°
5. bottle close-up at 35 cm
6. back towards the rock face

The tool saves PNGs to `Docs/review/<date>/<subphase>/<tone>_<view>.png` and builds a side-by-side contact sheet against the matching reference. Use it after **every** sub-phase.

**A3. Look target.** Write `Docs/art/LookTarget.md`, about one page, with for each tone:
- sun elevation and direction (matching its Poly Haven sky)
- 5-colour palette in hex
- fog colour and density
- ambient colour
- what the participant should feel

Also include the composition of the front view: foreground (slab and ledge, 1–3 m), midground (wash and plants), background (mountains and sky). A clear line, like the wash, should lead the eye towards the horizon while the bottle stays the closest point of interest.

**Stop:** show me the reference sheet and the LookTarget before changing anything.

## B. Light, sky and atmosphere (P1, the biggest single gain)
- **Three tones that clearly differ:**
  - **Dawn:** cold blue shadows, soft pink-orange on the mountain tops, low sun, long soft shadows.
  - **Midday:** high sun, crisp short shadows, deep blue sky with the `goegap` HDRI (not a flat gradient), bright but not grey.
  - **Sunset:** gold to amber light, orange-red mountains, long warm shadows, purple-blue sky above.
- **Sun direction:** it must match the sun in each sky. The shadows must point away from the sun you can see.
- **Distance:** a distance fog that fades the mountains towards the sky colour of each tone, so the ranges look kilometres away. Use 2–3 layers of ridges with stronger fog further back.
- **Grounding:** baked ambient occlusion on the terrain, and contact shadows under every rock, plant and the slab. Use baked AO, or cheap soft shadow decals if baking isn't possible. Nothing may look like it floats.
- **Reflections:** one reflection probe per tone at the slab, baked and swapped or blended with the tone, so the glass reflects the right sky.
- **Budget:** still one realtime light and no post-processing. Do colour through light, sky, fog and material tints. If you think a single cheap colour-grading LUT pass is worth its cost on Quest 3, measure its GPU cost and ask me first.

## C. Terrain, wash and mountains (P1)
- **Mountains:** replace them with rounded volcanic ranges, built in Blender from noise plus erosion-style smoothing.
  - Three layers: near foothills at about 300–600 m, mid ranges, far ranges.
  - Long gentle slopes (bajadas) run down from the mountains to the desert floor, so there's no hard seam with the flat ground.
  - Dark basalt brown-grey up close, lighter and bluer far away through fog.
  - Low triangle counts, with a baked texture.
- **Ground:** gentle undulation, not perfectly flat. Texture blending with at most three layers via vertex colour:
  - desert pavement (dark, tight gravel) near and on the plain
  - looser gravel
  - pale sand only in the wash

  Add a large-scale colour variation texture to break the repetition.
- **Near detail (0–6 m around the participant):**
  - scattered pebbles and small stones as cheap meshes or decals
  - cracks
  - a few dry twigs

  This is where VR realism is judged.
- **The wash:** a meandering channel with low eroded banks (10–40 cm), cobbles along its edges, and finer sand in the bed.

## D. Rocks and vegetation (P1, with P2 noted)
- **Rocks:**
  - Use the Poly Haven boulders and stones (slimmed, with LODs).
  - Sink every rock 20–40 % into the ground and vary scale and rotation.
  - Remove the clay-egg red rock and the plastic-looking black rocks.
  - The sandstone ledge under the participant uses a matching rock texture at a sensible texel density, with no stretching.
- **Plants:**
  - **Joshua trees:** 4–6 in total, varied in shape and age, mostly in the midground on the left.
  - **Mojave yucca:** rebuild it as a low trunk with a dense rosette of stiff, sword-like blue-green leaves and a skirt of dead leaves. Not a palm.
  - **Creosote:** the most common plant. Open, airy, olive-green bushes about 1–2 m wide, spaced 3–8 m apart. Use 3–4 variants with random scale and rotation, not identical balls.
  - **Cholla and barrel cactus:** a few each, near rocks.
  - **Galleta grass:** low clumps.
  - **Spring flowers (P2 detail):** only in and along the wash, in small natural drifts. Ghost flowers (pale, creamy), desert lily (white trumpets on a stalk) and sand verbena (soft lavender-pink clusters, low to the ground). Muted, real colours, not candy-like.
- **Distribution:** clustering and spacing rules (Poisson-disk sampling with clusters), denser along the wash and in low spots, sparse on the open plain. Far plants become cheap cut-out cards.
- **Wind:** subtle vertex sway on grass, flowers and creosote tips only. Trees, cacti and yucca don't move.

## E. The bottle and the still life (P1, the core of the study)
**The bottle:**
- Match its proportions, cap shape and finish to the description in A1, at real size (100 ml).
- **Glass:**
  - a clear glass shader with Fresnel edges
  - reflections from the tone's reflection probe
  - a faked refraction offset of the liquid behind it, with no opaque-texture grab
  - a visible thick glass base
  - the liquid pale and clear, not milky
- **Cap:** the real material and colour, with soft highlights.
- **Label:** white with crisp black type, the **same in every tone**. Tones may light it, but never recolour it.
- **Product light:** a subtle rim glow from the bottle's own shader (Fresnel × the tone's sun colour), so it stands out from the background without a second realtime light. Check that the gaze ray still hits the bottle collider.

**The still life:**
- Real-scale models on a flat stone tray or a folded linen cloth on the slab, arranged as a calm group of 3–4 items with one tallest element. Use the same layout for all tones.
  - **Dawn:** ambrette seed pods (small ribbed pods with seeds), two halved naseberries (brown skin, pale brown flesh, black seeds).
  - **Midday:** one open magnolia flower (large creamy petals), a split piece of pale sandalwood with visible grain, a small bunch of violets.
  - **Sunset:** a cedar branch with scale-like foliage, a tied bundle of vetiver roots, a small stone dish with a soft warm glow for musk. The glow is a gentle emissive gradient, not a flat yellow disc.
- Under 5k triangles per item, with a shared texture atlas.
- Replace the bright white ring marker with a subtle engraved circle in the stone that glows softly only while the participant is holding the bottle or the test paper near it.

## F. Interface, transitions, showroom and hands (P1)
- **Tone panel:**
  - About 40 % smaller.
  - Placed **below eye height** on the slab's left side, tilted up about 30° like a tablet on a stand.
  - Always in the same template position, so it never covers the horizon or the bottle.
  - Keep the typography, but check the text is still easy to read at that size.
- **Dissolve:**
  - Redesign it as a calm transition: the showroom fades into a soft warm-white glow over about 0.8 s, and the desert fades in from that glow over about 0.8 s.
  - Optionally add a few fine sand particles drifting past at the edges of the view.
  - No high-contrast patterns, no showroom UI visible during it.
  - It stays at full frame rate.
- **Start screens:** put the ID and world-code panels inside a calm, softly lit version of the showroom entrance, or a neutral warm room with a floor and a horizon, not a grey void. They stay the experimenter's screens, but they shouldn't look broken.
- **Showroom:**
  - **Hide every unbuilt bottle slot** and its placeholder card in builds; a slot shows only when its world is in the build.
  - Light the table like a boutique: baked soft light with gentle falloff and baked contact shadows, plus subtle emissive glow under each bottle riser.
  - Materials: warm stone or plaster walls with subtle texture, a refined wood or stone table edge (no orange line).
  - The bottles use the new glass shader.
- **Hands:** replace the blocky orange visual with a clean, neutral, slightly translucent hand material that matches the brand. Check that both hands show correctly in the simulator.
- **Floating motes:** about 60 % smaller, softer, warmer and fewer. Keep them out of the area between the eyes and the bottle.

## G. Sound (P2 for the dry run if time allows, otherwise P3 for the pilot)
- **Ambience per tone** (quiet, looping, cross-fading with the tone):
  - **Dawn:** almost still air, a distant bird.
  - **Midday:** dry wind and a faint insect buzz.
  - **Sunset:** warm wind, crickets fading in.
- **One-shot sounds:**
  - footsteps from head movement (gravel, sand in the wash, harder taps on the rock ledge), plus one step on each teleport
  - a soft spray puff
  - a gentle dissolve swell
  - quiet UI clicks
- **Sources:** only CC0 sounds you can download without a login, or sounds you synthesise and check by listening to the waveform and spectrogram. Log every source in the credits file.
- **Spatial:** the bird and insects come from a direction. Ambience is 2D and quiet.
- **Same across worlds:** the system (footsteps, puff, UI and dissolve sounds) goes into the shared template.

## H. Verify and freeze (P1)
- **Contact sheets:** a final set from the camera bookmarks (A2), for all tones and views, before vs after, next to the references.
- **Performance:** for each tone and view, record draw calls, SetPass calls, triangles and texture memory, plus the APK size. Any view over 150 draw calls or 150k triangles is fixed before the freeze.
- **Tests:** all green, plus new tests for:
  - hidden unbuilt slots
  - the label colour staying the same across tones
  - the gaze ray still hitting the bottle with the new shader and motes
- **Simulator video:** one full MP4 of the flow (start, showroom, dissolve, each tone, test paper, end) with audio if there is any.
- **Golden build:**
  - Tag the build `dryrun-rc1`.
  - Show the build number in small text on the start panel.
  - Keep the previous working APK as a fallback, named clearly.
- **Docs:** update `Docs/STATUS_MojaveGhost.md`, `Docs/AI_Usage_Log.md`, `Docs/TestingChecklist.md` and the credits file. Update `Docs/AddYourPerfume.md` with the quality bar and the pipeline (look target, camera bookmarks, budgets, glass shader, still-life rules), so teammates can bring their worlds to the same level. The world is a control variable, so the four worlds need similar quality, brightness and clutter.

## Rules for this pass
- Same file and Git rules as `CLAUDE.md`: own branch, small commits, never push.
- Don't change the logging format, the world registry or the interaction logic unless a fix needs it, and tell me first.
- Before each sub-phase, give a short plan with the estimated time. After each one, give:
  - the contact sheet paths
  - the numbers
  - **what you could not check** (Quest frame rate, colours on the Quest display, comfort)
- Save this prompt as `Docs/prompts/phase-4-polish.md`.
