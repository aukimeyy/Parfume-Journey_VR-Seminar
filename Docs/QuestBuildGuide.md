# Building and running on Meta Quest 3 (macOS)

Nothing in this guide has been run against a real headset yet. Steps marked **(device)** need one.

## Project settings (already applied by `Tools/Quest Setup/1 Project Settings`)

Android, IL2CPP, ARM64 only, Vulkan, minimum API level 32, ASTC, Input System, URP `Mobile_RPAsset` at render scale 1.0
and 4x MSAA, OpenXR as the only XR loader with Meta Quest Support, Meta Quest Touch Plus Controller Profile and Hand
Interaction Profile. The Meta XR SDK / Oculus XR plug-in is deliberately not installed.

Hand tracking (`Tools/ESSENCE/Enable Hand Tracking`, then *Run All*): XR Hands' Hand Tracking Subsystem and Meta Hand
Tracking Aim are enabled for Android, and the rig is XRI's *XR Origin Hands (XR Rig)* (a variant of the Starter rig,
from the Hands Interaction Demo and XR Hands HandVisualizer samples). The APK declares `oculus.software.handtracking`
as not required plus `com.oculus.permission.HAND_TRACKING`, which tells Horizon OS the app supports both controllers
and hands, so it no longer asks for controllers at launch.

Application id: `com.tum.mgthn0183.essence`, product name `ESSENCE`.

## Build

In the Editor: **Tools > ESSENCE > Build Android APK (no install)** writes `Builds/Essence.apk`.

Headless, with the Editor closed:

```bash
/Applications/Unity/Hub/6000.3.26f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Essence.EditorTools.EssenceBuild.BuildApk -logFile build.log
```

As the Session 3 setup deck asks, `Showroom.unity` is the first and only ticked build scene, so **File > Build Profiles >
Build And Run** and **Tools > Quest Setup > 5 Build APK (no install)** build the course showroom (`Builds/Showroom.apk`).
`Essence.unity` stays in the list unticked; the ESSENCE menu item above builds it by path. Both APKs share the
application id `com.tum.mgthn0183.essence`, so installing one replaces the other on the headset.

## Install over USB-C (device)

1. Headset: developer mode on (Meta Horizon mobile app), connect by USB-C, accept *Allow USB debugging* in the headset.
2. Check the connection. Unity ships `adb`:

```bash
/Applications/Unity/Hub/6000.3.26f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb devices
```

3. Install:

```bash
/Applications/Unity/Hub/6000.3.26f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb install -r Builds/Essence.apk
```

4. In the headset open **Library > Unknown Sources > ESSENCE**.

Alternatively drag the APK into Meta Quest Developer Hub. **Build And Run** in Unity installs the course showroom, not ESSENCE.

## Controls

| Action | Hands | Controller |
|---|---|---|
| Press a UI button | Point so the ray touches it, pinch thumb and index; or touch it with a fingertip | Aim the ray, press the trigger |
| Pick up a vial, the bottle, a practice object | Reach or point, pinch and hold (or make a fist) | Reach or aim, hold the grip |
| Teleport | Point at a glowing ring on the floor, pinch and release | Push a thumbstick forward, aim, release |
| Snap turn (45 degrees) | Turn your body | Thumbstick left / right |

There is no continuous movement. Hands can only teleport to the rings (atelier start, the middle of the stations and
the doorway), because XRI's teleport areas need the hit point of a controller's teleport arc; the controller arc can
land anywhere on the floor. The rig switches between hands and controllers automatically.

## Performance check (device)

Editor frame rate says nothing about Quest performance. On the headset:

1. Meta Quest Developer Hub > *Performance Analyzer* (or the OVR Metrics overlay): record while standing in each world
   and while holding the bottle.
2. Target: a steady 72 fps, no sustained GPU or CPU utilisation near 100 %.
3. If a world drops frames, the cheapest levers are, in order: reduce the `Atmosphere` / mist particle counts in
   `EssenceWorldBuilder.cs`, lower `Mobile_RPAsset` shadow distance, drop MSAA to 2x, reduce scatter counts.

Design choices already made for Quest: one directional light with hard shadows, at most four unshadowed local lights per
object, no post-processing, opaque geometry almost everywhere, scenery baked into one mesh per prop with shared
materials, static batching, mono compressed audio, no runtime instantiation.

## Getting study data off the headset (device, unverified)

Files are written to `Application.persistentDataPath/EssenceStudy`, which on Quest should be:

```
/sdcard/Android/data/com.tum.mgthn0183.essence/files/EssenceStudy/
```

```bash
/Applications/Unity/Hub/6000.3.26f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb pull /sdcard/Android/data/com.tum.mgthn0183.essence/files/EssenceStudy ./StudyData
```

Meta Quest Developer Hub's file manager can browse the same folder. Uninstalling the app deletes it, so pull the data
first. In the Editor the same files appear under `~/Library/Application Support/TUM MGTHN0183/ESSENCE/EssenceStudy`,
which is how the format was verified.
