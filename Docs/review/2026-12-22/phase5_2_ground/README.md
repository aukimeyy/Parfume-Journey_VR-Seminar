# Phase 5.2: ground and slab, before and after

Editor stills on a Mac; they say nothing about the look or the frame rate on a Quest. "Before" is the state after the five
fixes to Phase 5.1 (commit `c7c4efb`).

- `before_after.jpg`: ahead and the slab, dawn, midday, sunset. `right_and_back.jpg`: the other views.
- `tone_*_1_front.jpg`, `tone_2_midday_4_slab.jpg`: full size.
- `ingredient_responses.jpg`: left before, right during the response (naseberry, magnolia, cedar).
- **`twigs_to_approve.jpg`: three dead branches, each at three detail levels (420, 140 and 40 triangles). Not placed in the world:
  the brief asks for Ughurlu's OK on previews first.** They fit into a free corner of the stones' texture, so they would cost no
  draw call. The kit's bark was tried too and left out: it falls apart when it is slimmed down.

## What changed

- **Ground:** warm sandy soil with fine grit, patches of small gravel, two areas of cracked crust near the visitor, paler sand
  in the wash. One 2K texture holds all four grounds; it is read twice, the second time turned and at another size, and noise
  picks between the two readings. 4 texture reads, 5 near the visitor, as before.
- **Relief:** more small stones between 6.4 and 9.5 m, sunk 20 to 40 %, with a small drift of sand behind the larger ones. The
  teleport floor (6.15 m) stays flat and clear; the only thing on it is the sand at the slab's foot, without a collider.
- **Slab:** new sandstone with a few cracks, sides broken into beds, and a foot as wide as the top instead of an undercut. A skirt
  of sand runs up the stone. The top height and every position are unchanged.
- **The slab is not solid, as before.** It has had an empty collider since Phase 4 (`5bf0c5b`), so hands and bottle pass through it.
  5.2 made it solid by accident; the held bottle then knocked against it while spraying the strip, which PlayMode and the filmed
  visit caught. It is back to "not solid", now without the empty component.
- New test `GroundAndSlabTests` guards the flat floor, the clear floor, the slab's top, and that it is not solid.
- The scan's triangle limit is now 500k for the Mojave world only (Ughurlu's decision of 22 Dec for Phase 5); others keep 150k.

## Numbers

Near ground, distance to the look target (smaller is closer): dawn 16 → 11, midday 11 → 5, sunset 36 → 32.

| Per eye, at most (Editor count) | Before | After |
|---|---|---|
| Draw calls | 33 | 33 |
| Triangles | 124k | 149k |
| All loaded textures | 40.5 MB | 43.9 MB |

## Still open

After the first build, three tuning rounds (the brief's limit). The `art-reviewer` agent looked at two of them; its verdict on the last one: good
enough to show, not final.

- The sand skirt reads as a pale, soft band rather than raised sand, most at dawn and sunset, and the shadow line right at the
  stone's front edge is too weak. Fix: match its colour and grain to the ground, add a thin dark line.
- The small rock under the bottle shows vertical streaks on its front, and its lower edge is sharp.
- At dawn and sunset the ground right in front of the slab still looks a little like asphalt.
- To the right and behind, the ground is now plain; twigs would help there.
- The old ground textures (`T_Mojave_Pavement`, `T_Mojave_Gravel`, `T_Mojave_Sand`) are no longer used. They stay until the new
  ground is approved.

Update, 23 Dec: the first four points were worked on and the branches placed; see `../phase5_4_shrubs/README.md`.
