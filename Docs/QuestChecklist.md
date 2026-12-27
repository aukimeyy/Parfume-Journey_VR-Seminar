# Quest checklist, second round (test app of 27 Dec 2026, about 20 minutes)

For the friend with the Quest 3. **App:** `Builds/PerfumeTryout.apk`, built 27 Dec 2026. It holds the fixes for what the first round found
(`Docs/review/2026-12-26/quest_test/RESULTS.md`). They were only tested in the Editor with stand-in hands, so every "no" helps.
Bare hands, no controllers, charging cable off. Boundary: room scale, at least 2.5 x 2.5 m, start spot in the middle.

**This is a test version, not for participants:** while you hold the bottle a small panel shows what the headset sees of your finger. On
each hand two small dots sit at the index tip.

**New:** nothing flies to your hand from afar any more. **Step up to the table and to the stone** and reach for things.

Start: ID `T01`, OK, YES, START. Pick up the bottle with a closed hand and touch ENTER with the other hand. **If there is time for only one thing, do part 1.**

## 1. Spray, with 3 people if possible (each hand)

Cap off, hold the bottle 10 to 20 cm from the strip. **Finger:** lay the index on top of the nozzle, wait a moment, press down.
Do not explain more than that: we want to know whether it works without practice.

| # | Try this | What should happen | Person 1 R / L | Person 2 R / L | Person 3 R / L |
|---|---|---|---|---|---|
| 1a | Press 10 times | One spray per press. How many of 10? | __ / __ | __ / __ | __ / __ |
| 1b | Pick the bottle up and put it down 10 times, without pressing | No spray. How many? | __ / __ | __ / __ | __ / __ |
| 1c | Squeeze, shake and turn the bottle for 20 s, without pressing | No spray. How many? | __ / __ | __ / __ | __ / __ |
| 1d | Press 5 times with the index of the **other** hand | One spray per press | __ / __ | __ / __ | __ / __ |

Good enough: at least 9 of 10 in 1a and 0 in 1b. Below 8 of 10, the other hand becomes the main way to spray.

## 2. What was fixed (please try each hand)

| # | Try this | What should happen | Right hand | Left hand |
|---|---|---|---|---|
| 2a | Take the cap off with a pinch, 5 times | It comes every time and lets go when you open thumb and index. How many of 5? | __ /5 | __ /5 |
| 2b | Take the cap off by closing the whole hand around it, 5 times | Same. It does not stick to a finger | __ /5 | __ /5 |
| 2c | Put the cap down on the table, then in the desert on the stone. Push it down a little too far | It stays on top and lies where you put it. It never goes through | | |
| 2d | Boutique: pick up all four items. Desert: all items of TOP, HEART and BASE | They come only when you reach for them, and stay steady in the hand | | |
| 2e | Push a held item down into the table and the stone | It stays on top | | |
| 2f | Can you reach every item, the strip and the bottle on the rock when you stand at the stone? | Yes. If not, which one? | | |
| 2g | Hold an item and point at a tone button with the same hand; touch it | The item stays in the hand and nothing is pressed | | |
| 2h | Tap buttons twice, about half a second apart: a tone button, then another one; an answer in the survey, then another one | Every tap counts. How many of 10 are lost? (Tapping the tone that already shows changes nothing) | __ /10 | __ /10 |
| 2i | Hold the bottle and read the ENTER panel | It says "Touch ENTER with your other hand". Is that clear? | | |
| 2j | HEART: listen for one minute | One bee now and then, some metres away. No longer unpleasant? | | |
| 2k | Hold the cap, hide that hand behind your back | The cap waits about 2 s and then falls | | |

## 3. Still working?

| # | Try this | What should happen | Yes / no |
|---|---|---|---|
| 3a | Pinch the strip after a spray and bring it to your nose | It comes easily; the tone swells warmer | |
| 3b | "Remove the cap." | Shows only in BASE, never again after the strip was sprayed | |
| 3c | Second visit straight after the first, again with `T01` | Starts like the first: magnolia closed, cap on, strip dry, morning | |

## 4. Frame rate

Do the run in `Docs/perf/phase5_quest_measuring.md` once more, in the same order as last time, and send the CSV of the OVR Metrics Tool. The app now asks the headset for a
higher speed: the columns for CPU and GPU level should be higher than last time (mostly 2 then).

## 5. Files

End each visit with **FINISH (RESEARCHER)**. Please send all files that start with `T01_W2` and `press_test_` from
`/sdcard/Android/data/com.tum.mgthn0183.perfumetryout/files/`. For 1a, note which time belongs to which person.

Anything strange, uncomfortable or hard to read: ____
