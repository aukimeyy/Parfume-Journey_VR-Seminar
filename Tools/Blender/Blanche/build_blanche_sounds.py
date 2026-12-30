"""Every sound of the Blanche world, made from noise and tones (no recordings).

Run with Blender's Python (it has numpy):
  blender -b -P Tools/Blender/Blanche/build_blanche_sounds.py -- Assets/Audio/Perfume/Blanche
Beds (stereo loops): a breeze through linen; morning birds in the top tone, an open noon in the heart, a warm low chord in
the base. Steps on boards, single flaps of a sheet, and one bright chime for the aldehydes. Loudness as in Docs/AddYourPerfume.md:
beds -26 LUFS, steps -30 LUFS, the ingredient's sound clearly louder.
"""
import os
import sys
import wave

import numpy as np

OUT = sys.argv[sys.argv.index("--") + 1]
SR, TAU = 48000, 2 * np.pi
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(12)


def band(n, lo, hi, slope=1.0, seed=None):
    """Noise between lo and hi Hz that loops without a seam (made in the frequency domain)."""
    r = rng if seed is None else np.random.default_rng(seed)
    f = np.fft.rfftfreq(n, 1 / SR)
    shape = 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** 6) / np.sqrt(1 + (f / hi) ** 4) / np.maximum(f, 20) ** (slope / 2)
    x = np.fft.irfft(shape * (r.normal(size=len(f)) + 1j * r.normal(size=len(f))), n)
    return x / x.std()


def slow(n, cycles, r):
    """A smooth curve 0..1 that loops: a few whole waves over the clip."""
    t = np.arange(n) / n
    y = sum(r.uniform(0.4, 1) / (k ** 0.6) * np.sin(TAU * (k * t + r.uniform())) for k in cycles)
    return (y - y.min()) / (y.max() - y.min())


def loudness(x):
    f = np.fft.rfftfreq(len(x) + SR, 1 / SR)
    z = np.exp(-2j * np.pi * f / SR)
    a = (1.53512485958697 - 2.69169618940638 * z + 1.19839281085285 * z * z) / (1 - 1.69065929318241 * z + .73248077421585 * z * z)
    b = (1 - 2 * z + z * z) / (1 - 1.99004745483398 * z + .99007225036621 * z * z)
    x = x.reshape(len(x), -1)
    e = sum(np.square(np.fft.irfft(np.fft.rfft(x[:, c], len(x) + SR) * a * b, len(x) + SR)[:len(x)]) for c in range(x.shape[1]))
    s = np.concatenate([[0], np.cumsum(e)])
    w = min(len(e), int(0.4 * SR))
    e = (s[w:] - s[:-w])[::SR // 20] / w
    return -.691 + 10 * np.log10(max(e.mean() if len(x) > 3 * SR else e.max(), 1e-12))


def write(name, x, lufs):
    x = x * 10 ** ((lufs - loudness(x)) / 20)
    top = np.abs(x).max()
    if top > 0.7:
        x = np.tanh(x / 0.7) * 0.7
    c = x.shape[1] if x.ndim > 1 else 1
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(c); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    print(f"SOUND {name} {len(x) / SR:.2f} s, {loudness(x):.1f} LUFS, peak {np.abs(x).max():.2f}", flush=True)


def place(bed, x, at, pan, gain):
    """Adds a mono sound to a stereo loop, wrapping round its end."""
    i = (int(at * SR) + np.arange(len(x))) % len(bed)
    for ch, g in ((0, np.cos((pan + 1) * np.pi / 4)), (1, np.sin((pan + 1) * np.pi / 4))):
        np.add.at(bed[:, ch], i, x * g * gain)


def flap(seconds=0.9, weight=1.0):
    """A damp sheet moving: a soft low push of air, then a few folds brushing over each other."""
    n = int(seconds * SR)
    t = np.arange(n) / SR
    x = band(n, 45, 190, 1.2) * np.exp(-((t - 0.16) / 0.10) ** 2) * weight
    for _ in range(rng.integers(3, 6)):
        c, w = rng.uniform(0.12, seconds * 0.7), rng.uniform(0.02, 0.06)
        x += band(n, 350, rng.uniform(1500, 3200), 1.0) * np.exp(-((t - c) / w) ** 2) * rng.uniform(0.10, 0.28)
    edge = np.minimum(1, np.minimum(t, t[::-1]) / 0.02)
    return x * edge


def song(kind):
    """A short, far bird phrase of thin whistles."""
    notes = []
    base = rng.uniform(2700, 3900)
    for k in range(rng.integers(2, 6)):
        d = rng.uniform(0.06, 0.16)
        t = np.arange(int(d * SR)) / SR
        f = base * rng.uniform(0.86, 1.2) * (1 + rng.uniform(-0.12, 0.14) * t / d + 0.012 * np.sin(TAU * rng.uniform(18, 34) * t))
        notes += [np.sin(TAU * np.cumsum(f) / SR) * np.sin(np.pi * t / d) ** 1.4, np.zeros(int(rng.uniform(0.03, 0.10) * SR))]
    x = np.concatenate(notes)
    # The open field's soft echo makes it far away.
    tail = np.zeros(len(x) + SR // 2)
    tail[:len(x)] = x
    for d, g in ((0.031, 0.35), (0.067, 0.26), (0.113, 0.18), (0.19, 0.11), (0.31, 0.06)):
        i = int(d * SR)
        tail[i:i + len(x)] += x * g
    return tail


def bed(name, seconds, air_hi, air, flaps, birds, chord=(), chord_gain=0.0):
    n = int(seconds * SR)
    r = np.random.default_rng(len(name) + int(air_hi))
    gust = slow(n, range(1, 6), r)
    x = np.zeros((n, 2))
    for ch in range(2):
        low, high = band(n, 60, air_hi * 0.45, 1.3), band(n, 500, air_hi * 2.2, 1.0)
        x[:, ch] = (low * (0.55 + 0.45 * gust) + high * 0.16 * gust ** 1.7) * air
    for _ in range(flaps):
        at = r.uniform(0, seconds)
        place(x, flap(rng.uniform(0.8, 1.3)), at, r.uniform(-0.8, 0.8), 0.30 * (0.4 + 0.6 * gust[int(at * SR) % n]))
    for _ in range(birds):
        place(x, song(0), r.uniform(0, seconds), r.uniform(-0.95, 0.95), r.uniform(0.05, 0.16))
    t = np.arange(n) / SR
    for k, f in enumerate(chord):
        f = round(f * seconds) / seconds  # whole waves: no click at the loop
        for ch in range(2):
            sway = 0.6 + 0.4 * np.sin(TAU * ((k % 3 + 1) * t / seconds + 0.23 * k + 0.17 * ch))
            x[:, ch] += (np.sin(TAU * f * t + k) + 0.18 * np.sin(TAU * 2 * f * t + 2 * k)) * sway * chord_gain
    write(name, x, -26)


bed("Blanche_Bed_Top", 28, 900, 1.0, 5, 9)
bed("Blanche_Bed_Heart", 28, 1100, 1.0, 8, 4)
bed("Blanche_Bed_Base", 28, 600, 0.9, 4, 1, (110.0, 164.81, 220.0, 277.18), 0.16)

for k in range(10):  # a soft shoe on boards that lie on joists
    n = int(0.42 * SR)
    t = np.arange(n) / SR
    f = rng.uniform(84, 112)
    x = np.zeros(n)
    for at, g in ((0.004, 1.0), (rng.uniform(0.085, 0.13), rng.uniform(0.35, 0.55))):  # heel, then the ball of the foot
        s = np.maximum(t - at, 0)
        on = t >= at
        x += on * g * (np.sin(TAU * f * s) * np.exp(-s / 0.045) + 0.45 * np.sin(TAU * f * 2.71 * s) * np.exp(-s / 0.022) + 0.22 * np.sin(TAU * f * 5.2 * s) * np.exp(-s / 0.012))
        x += on * g * 0.35 * band(n, 200, 1400, 0.8) * np.exp(-s / 0.014)
    x += 0.05 * band(n, 900, 3800, 0.6) * np.exp(-((t - 0.10) / 0.06) ** 2)
    write(f"Step_Deck_{k + 1:02d}", x * np.minimum(1, (n - np.arange(n)) / (0.05 * SR)), -30)

for k in range(5):
    write(f"Blanche_Flap_{k + 1}", flap(rng.uniform(0.9, 1.4), 1.2), -26)

n = int(2.2 * SR)  # aldehydes: a handful of tiny glass bells going up, light as soap bubbles
t = np.arange(n) / SR
x = np.zeros(n)
for k, f in enumerate((1318.5, 1661.2, 1975.5, 2637.0, 3322.4, 3951.1)):
    s = np.maximum(t - 0.075 * k, 0)
    x += (t >= 0.075 * k) * np.minimum(1, s / 0.004) * (np.sin(TAU * f * s) + 0.3 * np.sin(TAU * f * 2.76 * s) * np.exp(-s / 0.08)) * np.exp(-s / (0.55 - 0.05 * k)) * 0.75 ** k
write("Blanche_Aldehyde", x * np.minimum(1, (n - np.arange(n)) / (0.3 * SR)), -20)

for k in range(8):  # the same shoe in short, damp grass
    n = int(0.46 * SR)
    t = np.arange(n) / SR
    x = 0.5 * band(n, 60, 260, 1.0) * np.exp(-((t - 0.05) / 0.035) ** 2)
    for _ in range(rng.integers(5, 9)):
        c, w = rng.uniform(0.04, 0.30), rng.uniform(0.010, 0.040)
        x += band(n, 1200, rng.uniform(3500, 7000), 0.5) * np.exp(-((t - c) / w) ** 2) * rng.uniform(0.05, 0.16)
    write(f"Step_Meadow_{k + 1:02d}", x * np.minimum(1, np.minimum(t / 0.004, (n - np.arange(n)) / (0.05 * SR))), -30)
