# Measuring the frame rate on a Quest 3 (about 5 minutes)

For whoever has the headset. Phase 5 needs one honest number: how much of each frame the Mojave world uses now, with
all of Phase 5 in it. Nobody has measured it yet. If there is time, do the same run with the app from before Phase 5.

**App:** APK 1, `Builds/PerfumeTryout.apk` of 23 Dec 2026, evening (code `f915ead`, about 139 MB). Its test panel is on while the bottle is held and costs a
little; for the cleanest numbers put the bottle on the rock before you read them. Without Phase 6: `Builds/PerfumeTryout_2026-12-23_before_6.3.apk`. Before Phase 5: `Builds/PerfumeTryout_2026-12-22.apk` (code `f34ce27`,
95.4 MB); all have the same app id, so one replaces the other. They are development builds, so they run a
little slower than a final one: compare them only with other development builds.

## Before you start

1. Install the APK, and **OVR Metrics Tool** from the Meta Horizon Store.
2. Open OVR Metrics Tool. On the **Stats** tab press **Basic**, then also switch on *Display Refresh Rate* and *Foveation
   Level*. On the main screen turn on **Enable Persistent Overlay** and **Record all captured metrics to csv files**.
3. **Unplug the charging cable.** On a cable the Quest 3 may run faster than in the study.
4. Room-scale boundary, at least 2.5 × 2.5 m. Bare hands.

## The run

1. Start the app, ID `T01`, OK, **YES, START**. Pick up the bottle with a closed hand, press **ENTER**.
2. The visit ends by itself after 4 minutes, so keep going. In **each** tone (TOP, HEART, BASE on the left panel):
   - wait 5 seconds after the change,
   - stand on the start spot and look ahead, right, behind and left, **8 seconds each**, head still,
   - note the numbers below. Read them during the last seconds of each look.
3. In HEART, looking ahead, crouch until the plants fill your view for 8 seconds. That is the worst case for the leaves.

| Tone | FPS lowest | App GPU time (highest) | GPU % | CPU % | Stale frames (highest) |
|---|---|---|---|---|---|
| TOP, ahead | | | | | |
| TOP, right / behind / left | | | | | |
| HEART, ahead | | | | | |
| HEART, right / behind / left | | | | | |
| HEART, crouching | | | | | |
| BASE, ahead | | | | | |
| BASE, right / behind / left | | | | | |

Display refresh rate: ____ Hz. Foveation level: ____. Did it stutter, and when? ____ Did plants or ground shimmer? ____

## Afterwards

Send this table and the CSV from `/sdcard/Android/data/com.oculus.ovrmonitormetricsservice/files/CapturedMetrics/`.

## Reading the result

At 72 Hz one frame lasts 13.9 ms. The team's target is about 11 ms.

| App GPU time in the worst view | Meaning for Phase 5 |
|---|---|
| under 7 ms | Plenty of room: start at density "full" |
| 7 to 9 ms | Room, but watch leaves and ground texture reads: start at "medium" |
| over 9 ms, or below 72 fps | The world is already heavy: find the cause before adding plants |

The first two limits are our own estimate, not Meta's. Meta's stated minimum for an interactive app is 72 fps; its ranges for
Quest 3 are 1.3 to 1.8 million triangles and 200 to 300 draw calls for a busy app
([unity-perf](https://developers.meta.com/vr/documentation/unity/unity-perf/), updated 30 Oct 2024, read 22 Dec 2026). Tool:
[OVR Metrics Tool](https://developers.meta.com/vr/documentation/unity/ts-ovrmetricstool/).
