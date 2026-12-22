# Phase 5.0: the Mojave world before the quality work (2026-12-22)

Branch `ughurlu/mojave-world-quality`, app code `f34ce27`. Everything here comes from the Editor on a Mac: it says nothing about
the Quest's frame rate or colours. Quest numbers: still none; use [phase5_quest_measuring.md](phase5_quest_measuring.md).

Stills: `Docs/review/2026-12-22/phase5_0_before/` (contact sheets in git, single views only on disk).

## Colours of the front view

Measured by `Tools/sample_look_colours.py`. dE is the distance to the target of `Docs/art/LookTarget.md` (judged by eye, so a
direction): below 5 is hard to tell apart, above 25 is a different colour.

| Tone | Area | Now | Target | dE |
|---|---|---|---|---|
| dawn | sky top | #92ABCE | #4A5A8C | 33 |
| dawn | horizon | #A7AAB8 | #F2B48A | 41 |
| dawn | far mountains | #817986 | #7A6F8E | 11 |
| dawn | near ground | #4A414D | #A89484 | 38 |
| midday | sky top | #7BADE4 | #2F6DB5 | 27 |
| midday | horizon | #A7C2E1 | #B9CDE0 | 8 |
| midday | far mountains | #717480 | #7D8AA6 | 12 |
| midday | near ground | #837262 | #C8B08C | 26 |
| sunset | sky top | #BDC9E3 | #3B3566 | 59 |
| sunset | horizon | #C9C2CA | #F08A3C | 67 |
| sunset | far mountains | #7C5C54 | #8A4E52 | 14 |
| sunset | near ground | #453033 | #C9925E | 54 |

## Cost per view

`Measure_World`, one eye, standing spot, bottle in hand. Limits for this phase: 500k triangles, 150 draw calls (Ughurlu, 22 Dec).

| Tone | Direction | Draw calls | SetPass | Triangles |
|---|---|---|---|---|
| dawn / TOP | 0° | 32 | 21 | 123,654 |
| dawn / TOP | 90° | 20 | 13 | 85,578 |
| dawn / TOP | 180° | 21 | 13 | 92,920 |
| dawn / TOP | 270° | 23 | 16 | 109,358 |
| midday / HEART | 0° | 33 | 22 | 123,656 |
| midday / HEART | 90° | 20 | 13 | 85,578 |
| midday / HEART | 180° | 21 | 13 | 92,920 |
| midday / HEART | 270° | 23 | 16 | 109,358 |
| sunset / BASE | 0° | 32 | 21 | 123,654 |
| sunset / BASE | 90° | 20 | 13 | 85,578 |
| sunset / BASE | 180° | 21 | 13 | 92,920 |
| sunset / BASE | 270° | 23 | 16 | 109,358 |

Textures on everything loaded: 35.2 MB. APK: 95.4 MB, development build. The brief's 55–65 draw calls and 138–141k triangles come
from the other count of 21 Dec (see STATUS); compare Phase 5 only with this table.

## Asset kit (`Art/Incoming/mojave/`)

All 71 rows of `sources.csv` are there, every file opens and no file is unlisted. Checked: photos and textures (size), sounds
(`afinfo`; the footstep archive was only listed), skies and models (loaded in Blender). Not checked: how the sounds sound, and the
licence pages, which the brief wants checked again before use.

Real triangle counts, where they differ from the brief and `sources.csv`: `searsia_burchellii` 616k (not 1.4M), `searsia_lucida` 377k
(not 842k), `bark_debris_01` 193k (not 363k), `grass_medium_02` 7.8k in five separate tufts (not 1M). `sand_rocks_small_01` has 739k.

| Sky | Sun height in the photo | World's sun now |
|---|---|---|
| klippad_sunrise_2 (dawn A) | 10.0° | 6° |
| kiara_1_dawn (dawn B) | 3.7° | 6° |
| rustig_koppie_puresky (midday A) | 28.3° | 47° |
| kloofendal_43d_clear_puresky (midday B) | 43.1° | 47° |
| syferfontein_0d_clear_puresky (sunset A) | 3.3° | 8.5° |
| belfast_sunset_puresky (sunset B) | 2.6° | 8.5° |
| kloppenheim_06_puresky (sunset C) | 4.7° | 8.5° |

## Findings that shape the plan

- **The weak horizons are partly ours.** `Tools/Blender/build_mojave_sky.py` replaces the photo below 12–15° with a painted haze
  (dawn: pink-grey). A new sky photo alone will not bring colour to the horizon; that step has to change too.
- **At dawn the front view looks away from the sun** (yaw 122°). Both dawn photos are grey-blue to violet there, not peach.
- **Density levels:** `ScatterPlanner` draws all species from one random series, so a lower density would move every plant that
  follows. The levels must thin out a finished plan instead.
- **Naseberry response:** it turns every plant within 7.8 m green through the vegetation shader. New shrubs near the visitor will
  join in; ghost flowers must not (their petals would turn green), so they need the petal material.
- **Ghost flowers beside the slab** stand on the 6 m teleport floor, where the visitor can step into them.

## Independent review of the baseline (`art-reviewer`)

Ranked: sunset sky without amber or purple; dawn ground mauve-grey; far shrubs are wedge-shaped cut-outs; mountains like draped
cloth; ground bands from sharp to smeared; Joshua trees look dead (bare branches, specks for leaves); slab perched on the gravel;
big soft shadows at sunset without a visible caster; empty midday sky. A stranger could name the time of day only at midday.
Keep: the bottle, the near yucca and creosote, the dawn clouds, the open centre with the wash, sunset light on the rock face.
Its sixth point, the glowing white blob on the slab, is the magnolia's hint glow: an interaction, so not part of this phase.

## Unity's caches

| Cache | Where | Size |
|---|---|---|
| Project `Library` | SSD | 12 GB |
| Lighting (GI) cache | Mac | 0 (this project bakes its own light) |
| Package cache (`~/Library/Caches/unity/upm`) | Mac | 1.2 GB |
| Build cache (`~/Library/Caches/com.unity3d.UnityEditor/bee`) | Mac | 258 MB |

The package cache can be moved in Unity's Preferences, Package Manager; old files stay behind and can then be deleted by hand
([Unity manual](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-config-cache.html)). Nothing was changed.
