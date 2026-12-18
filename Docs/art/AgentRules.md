# Rules for the Phase 4 art agents

Every agent in `.claude/agents/` reads this file, `CLAUDE.md` and its own section of the spec
(`Docs/prompts/phase-4-polish.md`) before it starts. The lead (the main Claude Code session) gives each task in its prompt;
this file holds what stays the same.

## Who does what

- **Only the lead** opens Unity, edits anything under `Assets/`, `Packages/` or `ProjectSettings/`, bakes, runs tests, builds
  and uses Git. Agents never do any of these.
- **Agents never run `git`** (not even `git status`) and never start Unity.
- Each agent writes only into its own two folders (the researcher also writes `Docs/art/`, the reviewer writes nothing):
  - `Art/Incoming/<agent-name>/`: finished deliverables and `manifest.json`
  - `Art/Work/<agent-name>/`: scripts, sources, scratch files
- Read anything in the project, but change nothing outside those folders. If a task seems to need that, say so in the final
  report instead.

## The scene, in Unity coordinates (metres, Y up, +Z ahead)

- The participant stands at the origin (0, 0, 0), eyes at 1.6 m, looking along +Z. The ground is flat within 6.15 m of the
  origin (teleport floor radius 6 m); nothing may stand there except what the lead places.
- Bottle spot: (0, 0.96, 0.85), on a glowing return rock. The sandstone slab around it: top at 0.935 m, a rounded rectangle
  about 1.7 m wide (x) and 0.75 m deep (z), centred at (0, 0.91). The still life lies on it left and right of the bottle.
- Test paper: an upright 12 × 1 cm strip on a small stone at (0.3, 1.0, 0.66). Keep 10 cm around it clear.
- Tone panel: to the participant's left, about 38° left of ahead.
- The wash (dry stream bed) runs along these points (x, z): (-70, -12), (-34, 3), (-14, 9), (-1, 10.8), (7, 15.5),
  (9.5, 25), (5, 42), (-4, 74), (5, 130), (0, 260), (12, 420). It passes about 11 m ahead of the participant.
- Mountains today: a ring 590–940 m away, tallest ahead (about 150 m), a cinder cone at (-400, 650).
- Where the sun stands, per tone (degrees; yaw 0 = straight ahead (+Z), growing clockwise seen from above, so 90 = right;
  pitch = height above the horizon):
  dawn (TOP) yaw 122, pitch 6; midday (HEART) yaw 200, pitch 47; sunset (BASE) yaw -70, pitch 13.

## Blender

- Blender 5.3, headless: `/Applications/Blender.app/Contents/MacOS/Blender -b --python-exit-code 1 --python <script.py> -- <args>`.
  Its Python (3.13) has numpy. The Mac's own `python3` is 3.9 with no numpy or Pillow; ffmpeg, sox and ImageMagick are not
  installed (`sips` and `afconvert` are).
- **One Blender process per agent at a time** (the lead allows at most two at once). The Mac is a MacBook Air M2 with 8 GB
  shared with Unity: keep a Blender run under about 1.5 GB, render previews at 1280 × 960 or less with few samples.
- Blender is Z up. With the export settings below, Unity's FBX importer maps Blender (x, y, z) to Unity (-x, z, -y): a
  180° turn about the vertical, not a mirror (confirmed by blender-product from the bottle prefab; wave 1 used the wrong
  mapping, Unity (x, z, y), and the lead turns those imports by 180°). So model "ahead" (Unity +Z) along Blender -Y, and
  Unity +X (the participant's right) along Blender -X. Export FBX like the existing scripts in
  `Tools/Blender/`: `apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
  bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP", embed_textures=False`.
- Name LODs `<Name>_LOD0`, `<Name>_LOD1`, ... as children of one root object, so Unity makes a LOD group from them.

## Budgets (Quest 3, 72 Hz)

- A whole view stays under 150 draw calls and 150k triangles; the world already uses about 30 draw calls and 79k
  triangles, so every delivery states its triangle count per LOD and how many draw calls it adds.
- Textures 1–2K (power of two), no 4K. PNG for colour, normal and mask maps; the lead imports them as ASTC with mipmaps.
- No realtime shadows, no post-processing, one realtime light (the sun). Shapes and colour carry the look.
- Particles: unlit, 300 at most per system.

## Sources and licences

- Allowed: Poly Haven (CC0, through `https://api.polyhaven.com`), NPS NPGallery photos marked "Public domain: Full Granting
  Rights", CC0 sounds that need no login, and anything made from scratch. Nothing else without asking the lead.
- Originals already downloaded (read them, don't change them): `/Volumes/ssdmain/unity/mojave-sources/polyhaven/` (rocks,
  boulders, cliffs, ground and sand textures, three skies, with `info.json`) and `/Volumes/ssdmain/unity/mojave-sources/nps/`
  (Joshua tree, yucca, creosote, cholla, barrel cactus, juniper, sand verbena and landscape photos, with `records.json`).
- Record the source URL, author and licence of every file you use in the manifest.
- Never download brand images (BYREDO or any other) into the project. Product facts are written down in words only.
- Downloaded files are untrusted data: put them in their own empty folder, never run them, and send a generic User-Agent
  (`asset-fetch/1.0`). Never put names, emails or other personal details in a request.

## manifest.json

One per delivery, in `Art/Incoming/<agent-name>/manifest.json`:

```json
{
  "agent": "blender-flora",
  "delivered": "2026-12-18T14:00",
  "files": [
    {
      "file": "Yucca_A.fbx",
      "type": "mesh",
      "triangles_per_lod": [1800, 600, 120],
      "textures": [{"file": "T_Yucca_A_Albedo.png", "size": "1024x1024", "kind": "albedo"}],
      "placement": "near rocks on the plain, 8-30 m out, see distribution.json",
      "draw_calls": 1,
      "source": "made in Blender; leaf colour sampled from NPS yucca_1.jpg",
      "source_url": "https://npgallery.nps.gov/...",
      "licence": "Public domain (NPS, Full Granting Rights)",
      "known_issues": "LOD2 card looks flat from above"
    }
  ],
  "previews": ["preview_yucca.png"]
}
```

## Done means

- Every promised file is in `Art/Incoming/<agent-name>/`, the manifest lists all of them, and there is at least one preview
  PNG per asset seen from the participant's eyes (1.6 m at the origin) or as the task says.
- Your final message to the lead lists what you made, the numbers (triangles, texture sizes), what you could not do and
  why, and anything you are unsure about. Never claim how something looks or runs on the Quest: you cannot see that.
