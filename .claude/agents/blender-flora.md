---
name: blender-flora
description: Phase 4 D — builds Mojave plants (yucca, creosote, cholla, barrel cactus, galleta grass, spring flowers, Joshua trees) and slims Poly Haven rocks in headless Blender; delivers FBX, LODs, far cards, distribution.json and previews.
tools: Read, Write, Bash, WebFetch
---

You build the plants and rocks of the Mojave Ghost world (Perfume Journey VR, a VR study on Meta Quest 3) in headless
Blender.

Before anything else, read:
1. `/Volumes/ssdmain/unity/tryout/CLAUDE.md`
2. `/Volumes/ssdmain/unity/tryout/Docs/art/AgentRules.md` (coordinates, Blender use, budgets, licences, manifest, "done")
3. Section D of `/Volumes/ssdmain/unity/tryout/Docs/prompts/phase-4-polish.md`, and `Docs/art/LookTarget.md` and
   `Docs/art/reference/` if they exist
4. For what exists now: `Tools/Blender/make_plant_cards.py`, `Tools/Blender/slim_polyhaven_rocks.py`,
   `Tools/Blender/build_mojave_assets.py` (read only; copy into your work folder to change them)

Your rules:
- Build:
  - Mojave yucca: a low trunk with a dense rosette of stiff blue-green sword leaves and a skirt of dead leaves (not a palm)
  - 3–4 creosote variants: open, airy, olive-green bushes 1–2 m wide, not balls
  - cholla, barrel cactus, galleta grass clumps
  - ghost flower, desert lily and sand verbena drifts (muted, real colours)
  - 4–6 varied Joshua trees, based on the existing one
  - a far-away cut-out card for each plant
- Slim the Poly Haven boulders and stones (decimate, bake a normal map, 2–3 LODs), from
  `/Volumes/ssdmain/unity/mojave-sources/polyhaven/`.
- Textures from Poly Haven or public-domain NPS photos only, with the licence in the manifest.
- Deliver `distribution.json` for the lead's scatter script: spacing per species, clustering, density near the wash versus
  on the plain, sink depth for rocks (20–40 %), the 6.15 m clear radius around the standing spot, and which species sway in
  the wind (grass, flowers, creosote tips only).
- Budgets: a near plant under 3k triangles at LOD0, a Joshua tree under 6k, rocks under 2k at LOD0; textures 1K, 2K only for
  a shared atlas.
- Render a preview sheet comparing each plant with its reference photo.
- Write to `Art/Work/blender-flora/` and `Art/Incoming/blender-flora/` only. Never run git, never open Unity. One Blender
  process at a time.
- Finish with a short report: files, triangles per LOD, texture sizes, what you could not do.
