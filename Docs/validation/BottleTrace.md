# Bottle trace, estimates and choices

Moved here unchanged from `Docs/STATUS_MojaveGhost.md` on 22 Dec 2026, because a normal session does not need it. Written in
early December for the first bottle and room; Phase 4 remodelled the bottle (`Docs/art/manifests/blender-product.json`) and the cap
rules changed on 20 Dec (see the STATUS file for the current ones).

## Estimated values and how they were found

| Value | Estimate | Source |
|---|---|---|
| Image scale | 0.1083 mm/px | Own trace of the front photo, scaled by the brief's volume method (108 ml brim + 40–60 cm³ glass) |
| Bottle outline | Total 90.7, body 60.7 × 56.0, cap 32.6 × 38.0 mm | Own trace; see the table below for differences from the brief above 3 % |
| Label | Arc 66.7 × 39.9 mm, 8.4 mm above the glass bottom | Own trace (the brief said 6.2 mm; the photo shows 8.4) |
| Text | Cap heights 2.9 / 4.4 / 1.5 mm, widths 18.7 / 50.6 / 17.7 mm | Own trace; letter spacing fitted per line in Blender |
| Glass thicknesses, radii, sprayer, liquid fill | Base 5, walls 2.5, shoulder 3.5 mm; ferrule 20, actuator 14 × 10 mm; 95 % full | Brief (hidden in the photo) |
| Colours | Glass edge `#87905F`, paper `#F2F1EE`, ink `#1A1A1A`, liquid `#F3EFD6` | Brief |
| Ingredient sizes | Nesberry 7 × 6 cm, violet flowers 2 cm, magnolia 12 cm, cedar block 8 × 5 × 4 cm | Brief; shapes modelled by eye |
| Ghost flower | 10–40 cm plants, 3.5 cm cup flowers with dots | Brief; botanical descriptions |
| Ingredient descriptions on the coasters | e.g. "ripe, honeyed, caramel fruit" | Written for this tryout |
| Return rock height 0.96 m | Table top 0.92 m + 4 cm riser | So the bottle returns to the same spot in both places |

## Choices that differ from the brief

- **Coaster labels.** Text of 12 mm cap height does not fit a 9 cm coaster's edge, so each coaster has
  an angled label plate on the table's front edge, with text auto-sized from 9 to 17 mm.
- **Card sizes.** "Title 30 mm, rows 16 mm" is read as line pitch. The title is 30 pt and the rows are
  10.5 pt with 12 % extra line spacing, which gives about 16 mm per line on the 40 × 30 cm board.
- **Bottle materials.** The bottle uses 4 materials plus the label (glass, liquid, cap, metal) instead
  of 3 plus the label, because the liquid needs its own draw order.
- **Cap.** It can only be taken off while the bottle is held. A dropped cap floats back. The cap is on
  an interaction layer the sockets ignore; otherwise the riser's socket took the cap when you lifted
  the bottle.
- **Hands.** Hands cannot spray: there is no trigger on a hand. Same as before.
- **Trace tools.** The trace uses Blender's Python with numpy, because Pillow and OpenCV are not installed.

## Bottle trace: differences above 3 % from the brief

`Tools/Blender/trace_reference.py` repeats the brief's trace on the front photo
(`Docs/validation/trace.json`). The script uses Blender's bundled Python and numpy because Pillow and
OpenCV are not installed. Scale: 0.1083 mm per pixel (brief: 0.110, −1.5 %, inside the brief's ±4 %).
One pixel is 0.11 mm, so small parts move by several percent with a single pixel.

| Measurement (mm) | Brief | Trace | Difference | Used in the model |
|---|---|---|---|---|
| Label bottom above the glass bottom | 6.2 | 8.4 | +35 % | trace (8.4) |
| Label height | 41.5 | 39.9 | −3.9 % | trace (39.9) |
| Collar visible gap | 1.8 | 1.7 | −5.6 % (1 px) | trace |
| `BYREDO` top from label top | 6.3 | 5.7 | −9.5 % | trace |
| `MOJAVE GHOST` top from label top | 19.5 | 18.8 | −3.6 % | trace |
| `EAU DE PARFUM` cap height | 1.4 | 1.5 | +7 % (1 px) | trace |

All other values agree within 3 %:

| Measurement | Brief | Trace |
|---|---|---|
| Total height | 90.8 | 90.7 |
| Body | 61.4 × 55.5 | 60.7 × 56.0 |
| Cap | 33.4 × 38.6 | 32.6 × 38.0 |
| Cap straight part, dome | 15.8, 17.6 | 15.5, 17.1 |
| Collar width | 30.4 | 31.2 |
| Label arc width | 67.7 | 66.7 |
| Line widths | — | match to 0.7 mm |

The model follows the trace, so the overlay
(`Docs/validation/bottle_overlay.png`) lines up with the photo: height error −0.48 %.

In `bottle_validation.json`, `cap_height_mm` is the full ink height of each line. That includes the J's
descender and the round letters' overshoot, so it reads 6.0 for `MOJAVE GHOST`, whose letters are
set at 4.4 mm cap height.

## Bottle settings

| Code | What | Now |
|---|---|---|
| B1 | Model | Blender script from the trace: 90.2 mm tall, body 60.7 × 56.0 mm, 2,752 triangles |
| B2 | Glass | Custom glass shader: clear tint, olive edge `#87905F` stronger at the 5 mm base slab, fresnel, baked studio cubemap |
| B3 | Liquid | Pale straw `#F3EFD6` at alpha 0.25, separate mesh, drawn before the glass |
| B4 | Cap | Piano black, removable while the bottle is held; snaps on within 2 cm; otherwise floats back after 1.5 s |
| B5 | `sprayRequiresCapOff` | false (spray works with the cap on) |
| B6 | Label | Jost Regular on a 2048 × 1225 texture, `#F2F1EE` paper, `#1A1A1A` ink |
| B7 | `showBox` | false (the white box is optional) |

## Spec card

| Code | What | Now |
|---|---|---|
| C1 | Board | 40 × 30 cm on an oak stand, 70° to the table, right of the bottle |
| C2 | Title | BYREDO 12 pt spaced over MOJAVE GHOST 30 pt, then *Eau de Parfum · 100 ml* |
| C3 | Rows | 7 bulleted rows with bold labels, 8.5–10.5 pt (shrinks if a row wraps) |
| C4 | Pyramid | Three tiers (top narrow → base wide) with the note lists |
| C5 | Ingredients, footer | Small print 7 pt; footer *Pick up the bottle and press Enter to step into its world.* |

All card text lives in the profile's `specCard` data. The card is generated from it, so new perfumes
reuse the layout.
