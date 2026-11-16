# Building and running on Meta Quest 3 (macOS)

Nothing in this guide has been run against a real headset yet. Steps marked **(device)** need one.

## Project settings (already applied by `Tools/Quest Setup/1 Project Settings`)

Android, IL2CPP, ARM64 only, Vulkan, minimum API level 32, ASTC, Input System, URP `Mobile_RPAsset` at render scale 1.0
and 4x MSAA, OpenXR as the only XR loader with Meta Quest Support, Meta Quest Touch Plus Controller Profile and Hand
Interaction Profile. The Meta XR SDK / Oculus XR plug-in is deliberately not installed.

Application id: `com.tum.mgthn0183.essence`, product name `ESSENCE`.

## Build

In the Editor: **Tools > ESSENCE > Build Android APK (no install)** writes `Builds/Essence.apk`.

Headless, with the Editor closed:

```bash
/Applications/Unity/Hub/6000.3.26f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Essence.EditorTools.EssenceBuild.BuildApk -logFile build.log
```

The build list contains `Essence.unity` only; `Showroom.unity` and `SampleScene.unity` stay in the list but disabled.
To build the course showroom instead, use **Tools > Quest Setup > 5 Build APK (no install)** after re-enabling it.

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

Alternatively use **File > Build Profiles > Build And Run** in Unity, or drag the APK into Meta Quest Developer Hub.

## Controls

| Action | Controller |
|---|---|
| Press a UI button | Aim the ray, press the trigger |
| Pick up a vial, the bottle, a practice object | Reach or aim, hold the grip |
| Teleport | Push a thumbstick forward, aim, release |
| Snap turn (45 degrees) | Thumbstick left / right |

There is no continuous movement. Hand tracking is not configured.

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
