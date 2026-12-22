# Look target: Mojave Ghost world (spec A3)

Written 18 Dec 2026 by the art-researcher agent. Reference photos are in `Docs/art/reference/` (sources and licences in
`reference/SOURCES.md`); file names below refer to that folder. Hex colours were **judged by eye from the photos**, not
pixel-sampled (no colour picker is available to the agents), so treat them as a starting point and adjust on the headset.
Sun angles use the AgentRules convention (yaw 0 = straight ahead, +90 = right; pitch = height above the horizon).

## Dawn (TOP), sky: Klippad Sunrise 2 (since Phase 5.1; before: Klippad Sunrise 1)

- **Sun:** yaw 122, pitch 6 (right and a bit behind). Keep it. The sunrise photos (`dawn_eagle-mtns_sunrise-clouds`,
  `dawn_cholla_sunrise-sky`) show the strongest colour at pitch 0–5°, but below about 5° the ground goes too dark for
  the task, so 6° is a good compromise. Rotate the HDRI so its sun sits at the same yaw.
- **Palette:** sky top `#4A5A8C` (blue-violet) · horizon `#F2B48A` (peach) · near ground `#A89484` (cool grey-tan) ·
  far mountains `#7A6F8E` with lit tops `#D99A7E` · shadows `#5C6688` (cold blue) · plant greens `#6E7A5E` (cool sage).
  Sources: `dawn_cholla_sunrise-sky` (sky), `dawn_boulders_blue-hour` (cold shadows, thin warm horizon band),
  `lowsun_eagle-mtn_pinto-basin` (warm-lit ridge over a shaded plain; the page does not say if it is morning or evening).
- **Fog:** `#CDB9B8` (pink-grey), linear **20–1,800 m** (today 15–2,600 m). Mountains at 600–940 m then fade 33–52%,
  which gives the layered morning haze of `dawn_joshua_morning-fog` and `lowsun_eagle-mtn_pinto-basin`.
- **Ambient:** gradient sky `#7F8DB3`, equator `#B49A9A`, ground `#6B6260`; intensity 0.9. Blue from above, so shadows
  stay cold.
- **Mood:** a cool, quiet desert just waking up, fresh and light, with the first warmth only on the mountain tops.

## Midday (HEART), sky: Kloofendal 43d Clear (since Phase 5.1; before: Goegap)

- **Sun:** pitch 47 is right (`midday_cinder-cones_joshua-yucca`, `midday_bajada_joshua-yucca` show short, crisp shadows).
  **Suggested change:** yaw 200 puts the sun almost straight behind the participant, so the front view is lit flat. This
  is a likely cause of the "washed-out, no depth" look in the review. The photos with the most depth
  (`midday_lanfair-valley_mesa-bajada`, `volcanic_cinder-cones_lava-flow`) have the sun to the side. Try **yaw 235–250**
  (behind-right) with the Goegap sun rotated to match: shadows then fall diagonally forward-left and the ranges get
  modelling, still without glare. The lead decides; if not changed, keep 200.
- **Palette:** sky top `#2F6DB5` (deep blue) · horizon `#B9CDE0` (pale blue haze) · near ground `#C8B08C` (tan gravel)
  with pavement `#8A7A68` · far mountains `#7D8AA6` (blue-grey), near volcanic hills `#5A4A48` (cinder brown) · shadows
  `#5B5A66` · plant greens: creosote `#7C8A55`, Joshua and yucca `#6F8A6A` (blue-green). Sources: `midday_ivanpah-valley_joshua`
  (sky, far range), `midday_bajada_joshua-yucca` (ground, plants), `volcanic_cinder-cones_lava-flow` (cinder colours).
- **Fog:** `#BFD0E2` (pale sky blue, never grey or beige), linear **80–4,000 m** (today 60–3,800 m). Mountains fade only
  15–22%: midday air in the reference photos is clear, the depth comes from blue tint, not haze.
- **Ambient:** gradient sky `#9DB8DA`, equator `#C9C3B4`, ground `#9C8668`; intensity 1.0. Warm bounce from the ground,
  blue from the sky, so the scene is bright but not grey.
- **Mood:** bright, open and clear; the vast desert at full strength, calm and still.

## Sunset (BASE), sky: Kloppenheim 06, amber (since Phase 5.1; before: Rogland Sunset)

- **Sun:** yaw −70 (front-left) is good: back-light gives the rim-lit plants and long shadows towards the participant seen
  in `sunset_malapai-hill_joshua`. **Suggested change:** pitch 13 is too high for "gold to amber, orange-red mountains";
  the sunset photos get that colour at about 3–8°. Try **pitch 8–9** so the light turns amber and shadows lengthen, while
  the slab is still lit. Check that it matches the Rogland sun height (not checked: the agents cannot open the HDRI).
- **Palette:** sky top `#3B3566` (purple-blue) · horizon `#F08A3C` (amber-orange) · near ground in light `#C9925E` ·
  far mountains `#8A4E52` (dusty red) with alpenglow on faces turned to the sun `#C98670` · shadows `#5A4660` (warm
  purple) · silhouettes `#2A2230` · plant greens `#5E6040` (dark olive). Sources: `sunset_queen-valley_silhouette` and
  `sunset_joshua_sky` (sky), `sunset_new-york-mtns_alpenglow` (mountain colour), `sunset_malapai-hill_joshua` (ground,
  rim light), `sunset_cottonwood_last-light` (warm light on rocks under a dark sky).
- **Fog:** `#D89A78` (warm apricot), linear **30–2,400 m**. Mountains fade 25–40%, warm at the horizon.
- **Ambient:** gradient sky `#6E5F8E`, equator `#B07F6E`, ground `#5A4840`; intensity 0.8. Purple from above, so shadows
  read warm-purple, clearly not the cold blue of dawn.
- **Mood:** warm, slow and intimate; the day's heat settling into a glowing, grounded evening.

**Keeping dawn and sunset apart** (the review said they look the same): dawn = sun right, cool blue shadows, pale peach
horizon, light haze; sunset = sun front-left, amber light and purple shadows, saturated orange horizon, rim-lit plants.

## Front view from the standing spot (eyes at 1.6 m, looking +Z)

- **Foreground (0.6–3 m):** the sandstone slab with the bottle at 0.85 m is the closest point of interest and the
  brightest, cleanest object in view. Beyond it a low ledge and the bare 6 m floor: desert pavement (dark, tight gravel,
  `ground_gravel-and-plants_collage`), a few pebbles and dry twigs, nothing taller than ankle height so the horizon stays
  free.
- **Midground (6–150 m):** the dry wash is the leading line. It enters from the left (about −34, 3), crosses about 11 m
  ahead, turns right to (9.5, 25) and then runs almost straight away towards the horizon (0, 260). Pale sand in its bed,
  low banks and cobbles (`wash_cottonwood_cobbles` for the cobbles only; that wash has water, ours is dry). Plants cluster
  along the banks and in low spots, not evenly: creosote 3–6 m apart with bare gravel between
  (`midday_bajada_joshua-yucca`), Mojave yucca at 8–30 m, Joshua trees framing the view at about 15–25 m on the left and
  30–60 m on the right, more of them further out (`midday_cinder-cones_joshua-yucca`, `midday_ivanpah-valley_joshua`).
  Keep a gap of about ±10° around straight ahead free of tall plants so the wash leads the eye to the mountains.
- **Background (300 m to the horizon):** long gentle bajadas rising from the plain to the foothills at 300–600 m, then the
  rounded volcanic ranges at 590–940 m, tallest straight ahead (about 150 m high, so about 9–10° above eye level),
  dark basalt brown up close, bluer and paler further back (`midday_lanfair-valley_mesa-bajada`, `midday_pinto-basin_panorama`).
  The cinder cone at (−400, 650) sits about **32° left, 760 m away** (`volcanic_cinder-cone_yucca`,
  `volcanic_cinder-cones_lava-flow`). Sky fills the top half of the view.
- **Left:** the wash coming in, the cinder cone, the nearest Joshua trees. Note: the tone panel is about 38° left, close to
  the cinder cone's bearing (32°); check that the panel does not hide the cone. **Right:** open bajada with scattered
  yucca and creosote, a lower ridge, and at dawn the sun side.
