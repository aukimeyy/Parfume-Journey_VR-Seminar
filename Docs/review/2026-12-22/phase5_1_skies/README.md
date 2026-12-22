# Phase 5.1: seven skies to choose from (22 Dec 2026)

Seven skies behind the unchanged scene. Light, shadows and fog are still today's, so they do not match the new skies yet.
Photographed in the Editor, not on a Quest, with the texture compression the Quest will use (ASTC 6x6).

- `dawn.jpg`, `midday.jpg`, `sunset.jpg`: today and the candidates side by side, straight ahead and towards the sun.
- `sky_<tone>_<name>.jpg`: one sky larger: ahead, 60° left, 60° right, towards the sun.
- `shadows.jpg`: shadow lengths, to scale.

## Sun height and shadow length

Our mountains reach 1.9–5.4° around the dawn sun and 3.9–6.9° around the sunset sun, so a lower sun would touch or hide behind them.

| Sky | Sun in the photo | Proposed sun | Slab (0.94 m) | Creosote (1.57 m) | Joshua tree (2.13 m) |
|---|---|---|---|---|---|
| Dawn, light today | - | 6° | 8.9 m | 14.9 m | 20.3 m |
| Dawn A, klippad_sunrise_2 | 9.9° | 10° | 5.3 m | 8.9 m | 12.1 m |
| Dawn B, kiara_1_dawn | 5.4° | 7° | 7.6 m | 12.8 m | 17.3 m |
| Midday, light today | - | 47° | 0.9 m | 1.5 m | 2.0 m |
| Midday A, rustig_koppie_puresky | 28.3° | 28.3° | 1.7 m | 2.9 m | 4.0 m |
| Midday B, kloofendal_43d_clear_puresky | 42.9° | 42.9° | 1.0 m | 1.7 m | 2.3 m |
| Sunset A, syferfontein_0d_clear_puresky | 4.4° | 8.5° (as today) | 6.3 m | 10.5 m | 14.3 m |
| Sunset B, belfast_sunset_puresky | 2.4° | 8.5° (as today) | 6.3 m | 10.5 m | 14.3 m |
| Sunset C, kloppenheim_06_puresky | 7.0° | 8.5° (as today) | 6.3 m | 10.5 m | 14.3 m |

On flat ground, for the first model of each plant at normal size. Where the proposed sun is higher than in the photo, the lower
sky is shifted up by the difference, fading out towards 70°.

## What was done to the photos

- **Land:** only Klippad and Kiara contain land; it is replaced by the sky just above it. The five "puresky" photos are only cut
  at 0°, where their mirror image starts, which is behind our mountains. No haze is painted over them at midday.
- **Band:** soft peach at dawn, amber at sunset, fading out over about 9–10°.
- **Sun:** a soft glow is drawn at the proposed height in every sky but Rustig Koppie, whose own sun is clear. The star the
  camera's lens drew in Kloofendal is evened out.

## Colour distance to the look target (dE, straight ahead, lower is closer)

| Tone | Area | Today | A | B | C |
|---|---|---|---|---|---|
| Dawn | sky top / horizon | 33 / 41 | 25 / 34 | 18 / 44 | |
| Midday | sky top / horizon | 27 / 8 | 13 / 36 | 22 / 20 | |
| Sunset | sky top / horizon | 59 / 67 | 46 / 69 | 56 / 46 | 44 / 56 |

The targets were judged by eye. Both midday skies are too blue at the horizon; fog and a little haze can lift that afterwards.

## Texture memory (computed from the format, with mipmaps)

| | Per sky | Three skies |
|---|---|---|
| Today, 2048 x 512, ASTC 6x6 | 0.6 MB | 1.9 MB |
| 4096 x 1024, ASTC 6x6 | 2.5 MB | 7.5 MB |
| 4096 x 1024, ASTC 4x4 | 5.6 MB | 16.8 MB |

**Banding:** none seen, also with the contrast raised four times. At that contrast, ASTC 6x6 shows faint blocks; 4x4 would reduce them.

## Independent review

The `art-reviewer` agent picked Klippad, Kloofendal and Belfast. It warns against Klippad together with Kloppenheim: both are blue
with a warm band and small clouds, so dawn and sunset would look alike. Its two faults with the sun (a pasted-on disc, the lens star) were
fixed afterwards and not reviewed again. Still open: Klippad is very bright around the sun, Kiara is strongly violet, Kloofendal has
no clouds straight ahead, Belfast is a heavy orange 60° to the right, and in Kloppenheim an orange cloud hides the main peak's outline.

## Making them again

```bash
/Applications/Blender.app/Contents/MacOS/Blender -b --python-exit-code 1 --python Tools/Blender/build_mojave_sky.py -- Art/Incoming/mojave/skies Art/Work/skies/strips
```

```bash
PERFUME_SKY_DIR=Art/Work/skies/strips Tools/unity_batch.sh review Preview_Skies Art/Work/skies/preview
```

The world still uses the old sky files (`T_Sky_Mojave_*.jpg`). The script no longer makes those; it is in git before this change.
