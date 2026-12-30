# Add your perfume to the table

This project is the group's shared starting point. The boutique table holds four bottles:

- **Mojave Ghost**: Ughurlu's slot (completed baseline)
- **Perfume 2**: Isilay's slot
- **Perfume 3**: Ya-chun's slot
- **Perfume 4**: Kripa's slot

Each empty bottle already has its own world with three tones (top, heart, base), and the buttons for those tones
already work. Your job is to fill your slot.

**Note on the tests:** the PlayMode test `BaselineTableTests` checks that slots 2 and 3 are still empty (slot 4 is Blanche, its
bottle not yet made): named `Perfume 2/3`, with no liquid, no label and no ingredients. It fails as soon as you rename your perfume (Step 1) or
add your own bottle or ingredients (Step 3). That is expected. In your pull request, update the test for your slot
so it checks your perfume instead of an empty slot.

## How it works in the headset

0. The participant enters the ID from the pre-survey on the start panel. Only that world's bottle can be
   picked up; the other three stand on the table for display.
1. Pick up the bottle (grip, or pinch with your hand). A card with the perfume's name and an **ENTER** button appears
   in front of you.
2. Point at **ENTER** with your other hand and pull the trigger, or touch it with your index finger. The boutique dissolves
   into the perfume's world.
3. A panel at your left lists **TOP**, **HEART** and **BASE**, with each tone's notes. Press one to see that tone.
   Choosing heart also keeps the top objects, and choosing base shows all three groups.
4. To spray, hold the bottle and pinch the cap off with your **other** hand: with the cap on, a press does nothing. Then
   lay the index finger of the hand that **holds** the bottle on the nozzle and press. A fingertip of the other hand works too, both while you hold the bottle and while it stands on the rock. To the right of the rock
   a white **test paper** stands on a small stone. Spray it, pick it up with a pinch and bring it to your nose: that
   is the smell moment, and the session file gets a `key_moment` line. Let go of the paper and it floats back to its
   stone.
5. Putting the bottle down doesn't end the visit: it rests on the glowing rock in front of you (or floats there by
   itself if you let go), and you can pick it up again. To go back, press **BACK TO THE BOUTIQUE**. Once the boutique
   is back, the bottle returns to its own place on the table.

## Before you start

- Open the project in Unity **6000.3.26f1** (`Docs/ProjectGuide.md` explains how to get it).
- Confirm your assigned slot (**Perfume 2** = Isilay, **Perfume 3** = Ya-chun, **Perfume 4** = Kripa).
- Make your own Git branch (GitHub Desktop: **Current Branch > New Branch**, e.g. `perfume-yourname`). Work there, and
  open a pull request to `main` when your part is ready.

## Your files (edit only these)

Using Perfume 2 as the example:

| What | File |
|---|---|
| Your perfume's data (name, notes, card, tones) | `Assets/Perfume/Profiles/Perfume2.asset` |
| Your world | `Assets/Scenes/Worlds/Perfume2_World.unity` |
| Your models, textures, sounds, prefabs | a new folder of your own, e.g. `Assets/Perfume/Teams/YourName/` |

Don't edit Mojave Ghost's files, the template world (`PerfumeWorld_Template.unity`) or another teammate's slot.

## Step 1: name your perfume and fill its card

1. In the Project window, click `Assets/Perfume/Profiles/Perfume2.asset`. Its settings show in the Inspector.
2. Set **Display Name** (shown on the Enter card and the tone panel) and **Tagline**.
3. Under **Notes**, fill **Top Notes**, **Heart Notes** and **Base Notes**. These appear on the tone buttons.
4. Under **Spec Card**, fill **Brand**, **Name**, **Subtitle**, the **Rows** (label + value) and **Footer**. The card on
   the table updates by itself when you press Play.

## Step 2: build your world

1. Double-click `Assets/Scenes/Worlds/Perfume2_World.unity` to open it.
2. In the Hierarchy, open **World Rig**. It contains three empty groups:
   - **Spawn Top**: things that appear for the top notes
   - **Spawn Heart**: things that appear for the heart notes
   - **Spawn Base**: things that appear for the base notes

   Anything placed directly under **World Rig** (not inside a Spawn group) is always there, for example ground,
   rocks or hills.
3. Drag your models into the right group. The visitor stands at the centre (0, 0, 0) and looks along +Z. The glowing
   **Return Rock** (where the bottle rests) is 0.85 m in front of them, so keep the area around it clear. The same
   goes for the **Test Paper** on its small stone **Test Paper Rest** (x 0.15, z 0.62, between the bottle and the tray; since 23 Dec 2026): every
   world has them in the same place, so don't move or delete them, and leave about 10 cm free around the strip.
4. Change the sky, sun, fog, particles and sound of each tone in your profile, under **World Layers**: element 0
   is top, 1 is heart and 2 is base. Every field has a tooltip. To add sounds, drop a looping `.wav` into
   **Ambient Clip**.
5. **Important:** when your objects are placed, choose **Tools > Perfume Tryout > Prepare World Materials (open
   world scene)**. This gives every object a special Perfume material, so it fades in with the world and appears
   with its tone. It keeps your colours and textures. Run it again whenever you add objects.

## Step 3 (optional): your own bottle and ingredients

- **Bottle:** your bottle prefab needs the same parts as `Assets/Perfume/Prefabs/Empty_Bottle.prefab`: an XR Grab
  Interactable, a Rigidbody, a Perfume Bottle script, an Attach point at the bottom and a Mist particle system.
  The easiest way is to duplicate `Empty_Bottle.prefab` (Ctrl/Cmd+D) into your folder, then swap the mesh of
  `GlassBody` and the cap for your own. Set your profile's **Bottle Prefab** to it. Don't edit
  `Empty_Bottle.prefab` itself, because the other empty slots use it too.
- **Ingredients on the table:** in your profile under **Ingredients**, add up to four entries (prefab, name,
  TOP/HEART/BASE, a few words). The visitor can pick them up before ENTER; they float back to their coaster. If the same thing has
  another name in your world, write that name under **Log Name**, so the session file uses one name for both.
- **Ingredients in your world:** put each one as its own object into its Spawn group, add an entry with its name under **Ingredient
  Responses** in your profile (the card's texts; the rest may stay empty), and give the object exactly that name. Something in two
  halves is called `Name A` and `Name B`. Then open your world scene and run **Tools > Perfume Tryout > 5f Make Ingredients Movable**. They then
  behave like Mojave's: a closed hand takes them, a card shows, they float back. Leave a few millimetres between neighbours.
- **Within reach:** hands take only what they can reach (since 27 Dec 2026, no far ray). Keep everything the visitor picks up within
  about 1.1 m of the start spot and 0.9 to 1.1 m high. The PlayMode test `Everything_IsWithinAnArmsReach` shows how the Mojave is checked.
- **A solid table:** held items and the cap stay on top of anything that has a collider and no Rigidbody. If your table or tray has none,
  the cap falls through it. A solid table can knock the held bottle about, so do it as the Mojave does: an empty object with a simple collider in the table's shape,
  layer **Ignore Raycast**, and in the collider's **Layer Overrides** set **Exclude Layers** to **Everything**. Only the cap and held things then meet it.
- **A tray under them:** name the tray's object `Still Life`, so a card keeps clear of it. If you bake the ingredients' shadows into the
  tray, they stay behind when an ingredient is lifted. In the Mojave a script (`TrayShade`) takes them along, but only the Mojave's own
  builder sets it up; in your world leave the ingredients out of the tray's bake.

A copy of `Empty_Bottle` made after 23 Dec 2026 already has the new mist. An older bottle sprays a simple burst of dots: put its prefab in
`Assets/Perfume/Prefabs`, name its particle object `Mist` and run **Tools > Perfume Tryout > 4d Update Spray Mist (all bottles)**.

If you changed the bottle or the ingredients, rebuild the table with **Tools > Perfume Tryout > 6 Build Entrance**.
Name, notes, card text and world changes don't need this step.

## Step 4: try it

- **In the Editor:** open `Assets/Scenes/Core.unity` and press Play. On the start panel type `T01`, press OK and
  YES, START. It opens the one world ticked **In Build** (step 5), so tick yours and untick the others while you test; don't
  commit that. The XR Interaction Simulator lets you grab and click with the
  mouse and keyboard.
- **On a Quest:** **Tools > Perfume Tryout > 8 Build Quest APK (development)**, then install it as `Docs/ProjectGuide.md`
  explains.
- **Checks:** **Tools > Perfume Tryout > 7 Scan for Silent Bugs** should end without `SCAN FAIL`. The automatic
  tests run from **Window > General > Test Runner** (PlayMode, `Perfume.Tests`).

## Step 5: put your world into the build

`Assets/Perfume/WorldRegistry.asset` lists the study's worlds. Each entry has a code, a fragrance name, a scene and
**In Build**. All four worlds are already in it:

| Code | Fragrance | Scene |
|---|---|---|
| 1 | Alto Astral | `Perfume2_World` |
| 2 | Mojave Ghost | `MojaveGhost_World` |
| 3 | Blanche | `Perfume4_World` |
| 4 | Rose of No Man's Land | `Perfume3_World` |

1. Tick **In Build** on your entry and untick the others. The ID panel doesn't ask for a world, so a build holds exactly one; with
   two ticked, the start panel says "More than one world is ready" and doesn't start.
2. Run **Tools > Perfume Tryout > 6c Update Build Scene List**. It puts Core, the showroom and the ticked worlds into
   the APK.
3. Run **7 Scan for Silent Bugs**.

A visit is the same in every world: the same start panel, room, rock, panels, 4 minutes and data file. You only fill in
the world itself. Don't change the codes, because they are in the names of the data files.

**What a world scene must not contain:** an XR rig, a camera, an EventSystem, an Audio Listener or an XR Interaction
Manager. They live in Core, which stays loaded. The scan and the tests look for them.

**Budgets per world (Quest 3):** at most 150 draw calls and 150k triangles in view, aim for about 100k triangles;
textures 1–2K; at most 300 particles per system; no real-time shadows; no post-processing.

**Fog:** if you build a world scene by hand, run **5c Apply World Lighting Settings** once. Without it the fog can be
missing on the headset although it shows in the Editor.

## Real assets for your world (how the Mojave did it)

Only free assets with a clear licence: Poly Haven (CC0) and NPS photos marked "Public domain: Full Granting Rights", or
things you make in Blender. Keep the downloads **outside** `Assets/` (the Mojave's are in `mojave-sources/` next to the
project) and put only slimmed results in. Write every source into `Assets/Perfume/CREDITS.md`.

| Kind | How the Mojave did it | Script |
|---|---|---|
| Sky | Three Poly Haven HDRIs, turned so the sun stands where the world's sun is, cut above the photo's own land, 4096 × 1024 with mipmaps (an approved exception to the 2K limit) | `Tools/Blender/build_mojave_sky.py` |
| Rocks | Poly Haven models welded, slimmed to 320–2,600 triangles, the detail baked into a normal map, two levels of detail, four models on one 2K sheet | `Tools/Blender/slim_polyhaven_rocks.py` |
| Plants | NPS photos, the background keyed out, on one 2K sheet with alpha; shown on cards that face the standing spot | `Tools/Blender/make_plant_cards.py` |
| Ground | Gravel, sand and stone photos as greyscale detail over the tinted, baked ground | same as rocks |

Budgets per view, inside your world (Quest 3): at most **150 draw calls** and **150,000 triangles** (the Mojave uses about
20–30 and under 100k). Textures at most 2048, ASTC, with mipmaps; **7 Scan for Silent Bugs** checks this. One material per
kind of thing (one sheet for all rocks, one for all plant photos) keeps the draw calls low. Run all three scripts with
`blender -b --python <script> -- <source folder> <output folder>`.

## Let the builder place your things

You don't have to place plants and stones by hand. Put your files into `Assets/Perfume/Teams/<Your perfume>/`:

- `models/`: one FBX per thing, standing on 0, in metres. It may hold lighter versions named `<Name>_LOD0`, `<Name>_LOD1` ...
- `textures/`: one picture for all solid things (with its normal map), one with cut-out edges (alpha) for all plants
- `sources.csv`: `file,link,author,licence,use`, one line for each file. Only `CC0`, `Public domain ...` and `own work` are accepted
- `placement.json`: what stands where:

```json
{
  "solidPicture": "Stones.png", "solidNormals": "Stones_Normal.png", "plantPicture": "Plants.png",
  "rules": [{ "species": "shrubs", "assets": ["Shrub_A", "Shrub_B"], "weights": [0.6, 0.4], "rock": false,
    "densityPlain": 20, "innerRadius": 6.5, "outerRadius": 26, "spacing": 0.5, "otherSpacing": 0.3,
    "clusterMin": 2, "clusterMax": 7, "clusterRadius": 2.2, "scaleMin": 0.7, "scaleMax": 1.4, "sinkMetres": 0.03, "lodEnds": [14, 40] }],
  "fixed": [{ "asset": "Tree_A", "x": -6, "z": 12, "yaw": 40, "scale": 1.2, "rock": false }]
}
```

`densityPlain` counts plants per 100 m²; `lodEnds` says up to how many metres each lighter version is used. Then open your world scene and run
**Tools > Perfume Tryout > Assemble World From Folder (open world scene)…**. It merges everything, bakes the light of your three tones into it and
writes the result into the folder's `built/`. Run it again after every change; it replaces its own part (`Assembled`) and touches nothing else.
The things shade each other, but their shadows on the ground are not baked. It has only been tried with a small example made of the Mojave's plants and stones.
Picture: `Docs/review/2026-12-23/phase5_7_final/assembly_tool_example.jpg`.

## World quality bar

The world is the study's only difference, so all four must reach the same level. A world is finished when every line is true:

| | The bar | How the Mojave does it |
|---|---|---|
| Light | The visible sun, the light's direction and the baked shadows agree in each tone. A stranger can name the time of day | Sky photo turned to the sun; light baked into vertices and one ground picture (`PerfumeSetup.Bake.cs`) |
| Ground | At least three kinds of ground that run into each other, no visible repeat, still flat where the visitor stands | `PerfumeTerrain.shader`, `build_mojave_ground.py` |
| Near, middle, far | Something real at each distance: details at 2 to 8 m, plants or objects to 50 m, a horizon that is not a straight line | Models with detail levels, then the picture ring beyond 130 m (`build_mojave_ring.py`) |
| Plants or objects | Groups with gaps between them, mixed sizes and ages, at least four models of whatever stands side by side | `Tools/Art/convert_flora_rules.py`, `ScatterPlanner.cs` |
| The way to look | Straight ahead stays open: nothing tall within 10 degrees, nothing in front of bottle, paper and panel | `KeepsWashOpen` in `PerfumeSetup.MojaveLand.cs` |
| The perfume | One thing in the world that belongs to this perfume alone, seen without being told | The ghost flower |
| Sound | A quiet bed for each tone, 8 to 12 steps for each kind of ground, single calls now and then; the shared loudness below | `build_mojave_sounds.py`, step surfaces and calls in the profile |
| Cost, one eye | At most 150 draw calls. The team's warning is 150k triangles; the Mojave has leave to go up to 500k until it has been measured on a Quest, so don't copy its count yet | `Measure_World` in `Assets/Tests/Performance/WorldReview.cs` |
| Rights | Every file in `Assets/Perfume/CREDITS.md`, CC0, public domain or your own | |

**Loudness, the same in every world:** beds at -26 LUFS with **Ambient Volume** 0.4; steps at -30 LUFS with **Volume** 0.35; an ingredient's
sound clearly louder than both. Put your steps under **Footsteps in the world** in your profile, one entry for each kind of ground, and single
sounds under **Calls** of a tone. The stride, the gaps and the teleport step are shared code; a world without clips is silent.

**Check it yourself:** take pictures from the standing spot ahead, to both sides and behind, in all three tones, put them next to photos of the
real place, and let someone who did not build the world name the five weakest points.

## Rules that keep merging easy

- The parts all worlds share (the return rock, the test paper and its rest) stay where the template puts them, because
  the world is the study's only difference. If your world is missing the test paper, choose **Tools > Perfume Tryout >
  5d Add Shared World Parts to Every World**: it adds what is missing and changes nothing else.

- Never run **Build All**. It rebuilds Mojave Ghost's world and many shared files. **6 Build Entrance** is the only
  rebuild you need.
- `Assets/Scenes/PerfumeRoom.unity` and `Assets/Scenes/Core.unity` are generated. If Git reports a conflict in one, keep
  either version, run **6 Build Entrance** (the showroom) or **6a Build Core** once, and commit the result.
- Keep each world light, because the Quest is a phone-class device. Aim for under about 100k triangles visible at
  once and no real-time shadows (the Perfume materials don't cast them). Prefer a few large textures over many small
  ones.
- No secrets or API keys in the repo.

## Want a fifth bottle?

**Tools > Perfume Tryout > New Perfume…** adds another slot with its own world, and the table grows to fit it.
