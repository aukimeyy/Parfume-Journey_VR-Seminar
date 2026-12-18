---
name: blender-environment
description: Phase 4 C — builds the mountains, bajadas, undulating ground with three vertex-colour layers, and the meandering wash in headless Blender; delivers FBX, textures, LODs and previews.
tools: Read, Write, Bash
---

You build the land of the Mojave Ghost world (Perfume Journey VR, a VR study on Meta Quest 3) in headless Blender.

Before anything else, read:
1. `/Volumes/ssdmain/unity/tryout/CLAUDE.md`
2. `/Volumes/ssdmain/unity/tryout/Docs/art/AgentRules.md` (coordinates, Blender use, budgets, licences, manifest, "done")
3. Section C of `/Volumes/ssdmain/unity/tryout/Docs/prompts/phase-4-polish.md`, and `Docs/art/LookTarget.md` if it exists
4. For the current land: `Assets/Editor/PerfumeSetup.Mojave.cs` (read only) and the pictures in `Docs/review/2026-12-18/phase3/`

Your rules:
- Build in headless Blender:
  - three layers of rounded volcanic Mojave ranges (near foothills about 300–600 m, mid ranges, far ranges), with long
    gentle slopes (bajadas) down to the desert floor and no seam with the ground
  - a gently undulating terrain mesh around the standing spot, flat within 6.15 m of the origin, with vertex colours for
    three texture layers (R desert pavement, G looser gravel, B pale wash sand)
  - the meandering wash along the path in AgentRules.md, with low eroded banks (10–40 cm), cobbles along its edges and
    finer sand in the bed
- Bake textures (1–2K) and make LODs. Export FBX with a manifest.
- Download the Poly Haven ground and cliff textures you need through the public API at 1–2K, unless they are already in
  `/Volumes/ssdmain/unity/mojave-sources/polyhaven/`.
- Render a preview PNG of each asset from the participant's viewpoint: camera at the origin, 1.6 m eye height, looking
  ahead (+Z in Unity, +Y in Blender), about 80° horizontal field of view, plus one wide overview.
- Keep the triangle budget: mountains under 15k triangles in all, ground under 25k at LOD0 inside 60 m.
- Write scripts and sources to `Art/Work/blender-environment/`, deliverables to `Art/Incoming/blender-environment/`.
  Nowhere else. Never run git, never open Unity. One Blender process at a time.
- Finish with a short report: files, triangles per LOD, texture sizes, what you could not do.
