"""One minute of each tone of the Mojave as the app plays it, for listening without a headset.

  blender -b --python-exit-code 1 --python Tools/Art/mix_sound_preview.py -- <Assets/Audio/Perfume/Mojave> <out folder>

Volumes as in PerfumeSetup.Profiles.cs (wind 0.4, steps 0.35, raven 0.4, bee 0.12), all raised together so the wind plays
at its file's own loudness. Walking on sand at 8 to 20 s, on gravel at 32 to 44 s; the rest standing.
"""
import sys
import wave

import numpy as np

source, out = sys.argv[sys.argv.index("--") + 1:][:2]
RATE, LENGTH, WIND = 48000, 60, 0.4
rng = np.random.default_rng(7)


def read(name):
    with wave.open(f"{source}/{name}.wav") as f:
        assert f.getframerate() == RATE and f.getsampwidth() == 2, name
        a = np.frombuffer(f.readframes(f.getnframes()), "<i2").reshape(-1, f.getnchannels()) / 32768
    return a if a.shape[1] == 2 else np.repeat(a, 2, 1)


def add(mix, clip, at, gain, pan=0.0):
    start = int(at * RATE)
    clip = clip[:len(mix) - start]
    mix[start:start + len(clip)] += clip * gain * np.sqrt([1 - pan, 1 + pan])


for tone in ("Dawn", "Midday", "Sunset"):
    bed = read(f"Mojave_Bed_{tone}")
    mix = np.resize(bed, (LENGTH * RATE, 2)).copy()
    for kind, count, first, last in (("Sand", 10, 8, 20), ("Gravel", 12, 32, 44)):
        at, before = first, -1
        while at < last:
            pick = (before + 1 + rng.integers(count - 1)) % count if before >= 0 else rng.integers(count)
            add(mix, read(f"Step_{kind}_{pick + 1:02}"), at, 0.35 / WIND * rng.uniform(0.8, 1))
            before, at = pick, at + rng.uniform(0.52, 0.62)
    if tone == "Midday":
        for at, n, far, pan in ((14, 1, 22, -0.6), (40, 3, 28, 0.5)):
            add(mix, read(f"Mojave_Raven_{n}"), at, 0.4 / WIND * 6 / far, pan)
        add(mix, read("Mojave_Bee_1"), 26, 0.12 / WIND, 0.4)
    peak = np.abs(mix).max()
    with wave.open(f"{out}/Preview_{tone}.wav", "wb") as f:
        f.setnchannels(2), f.setsampwidth(2), f.setframerate(RATE)
        f.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
    print("PREVIEW", tone, "peak", round(20 * np.log10(peak), 1), "dB")
