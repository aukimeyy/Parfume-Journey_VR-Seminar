#!/usr/bin/env python3
"""Synthesises every ESSENCE sound from scratch (no samples, no third-party audio).

Run from the project root:  python3 Tools/generate_audio.py
Output: Assets/_Project/ESSENCE/Audio/*.wav (mono, 22.05 kHz, 16 bit). The ambiences loop seamlessly.
These are simple procedural stand-ins; replace them with licensed recordings for a final release.
"""
import math, os, random, struct, wave

RATE = 22050
OUT = os.path.join("Assets", "_Project", "ESSENCE", "Audio")
TAU = 2 * math.pi


def write(name, samples, peak=0.8):
    top = max(1e-9, max(abs(s) for s in samples))
    gain = min(1.0, peak / top) if top > peak else 1.0
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s * gain)) * 32767)) for s in samples))


def noise(n, rng, cutoff):
    """White noise through a one-pole low-pass (cutoff in Hz)."""
    a = 1 - math.exp(-TAU * cutoff / RATE)
    y, out = 0.0, []
    for _ in range(n):
        y += a * (rng.uniform(-1, 1) - y)
        out.append(y)
    return out


def highpass(x, cutoff):
    a = math.exp(-TAU * cutoff / RATE)
    y, prev, out = 0.0, 0.0, []
    for s in x:
        y = a * (y + s - prev); prev = s
        out.append(y)
    return out


def loop(samples, fade_s=1.5):
    """Crossfade the tail into the head so the clip repeats without a click."""
    f = int(fade_s * RATE)
    body = samples[:-f]
    for i in range(f):
        t = i / f
        body[i] = body[i] * t + samples[len(body) + i] * (1 - t)
    return body


def mix(*layers):
    n = min(len(l) for l in layers)
    return [sum(l[i] for l in layers) for i in range(n)]


def gain(x, g):
    return [s * g for s in x]


def slow_env(n, rng, period_s, low, high):
    """Smooth random envelope between low and high (gusts, swells)."""
    step = int(period_s * RATE)
    points = [rng.uniform(low, high) for _ in range(n // step + 3)]
    out = []
    for i in range(n):
        k, t = divmod(i, step)
        t = t / step
        t = t * t * (3 - 2 * t)
        out.append(points[k] * (1 - t) + points[k + 1] * t)
    return out


def wind(n, rng, cutoff, level, gust=4.0):
    base = noise(n, rng, cutoff)
    env = slow_env(n, rng, gust, 0.35, 1.0)
    return [b * e * level for b, e in zip(base, env)]


def birds(n, rng, count, lo, hi, level):
    out = [0.0] * n
    for _ in range(count):
        start = rng.randrange(0, n - RATE)
        notes = rng.randint(2, 5)
        f0 = rng.uniform(lo, hi)
        pos = start
        for _ in range(notes):
            dur = int(rng.uniform(0.05, 0.11) * RATE)
            sweep = rng.uniform(-0.25, 0.35)
            phase = 0.0
            for i in range(dur):
                t = i / dur
                phase += TAU * f0 * (1 + sweep * t) / RATE
                if pos + i < n:
                    out[pos + i] += math.sin(phase) * math.sin(math.pi * t) ** 2 * level
            pos += dur + int(rng.uniform(0.03, 0.09) * RATE)
            f0 *= rng.uniform(0.9, 1.12)
    return out


def pad(n, freqs, level, tremolo_hz=0.12):
    out = []
    for i in range(n):
        t = i / RATE
        s = sum(math.sin(TAU * f * t + k) for k, f in enumerate(freqs)) / len(freqs)
        out.append(s * level * (0.75 + 0.25 * math.sin(TAU * tremolo_hz * t)))
    return out


def tone(freqs, dur, decay, level=0.5, attack=0.005):
    n = int(dur * RATE)
    out = []
    for i in range(n):
        t = i / RATE
        env = min(1.0, t / attack) * math.exp(-t / decay)
        out.append(sum(math.sin(TAU * f * t) * a for f, a in freqs) * env * level)
    return out


def place(total_s, *events):
    out = [0.0] * int(total_s * RATE)
    for start_s, samples in events:
        o = int(start_s * RATE)
        for i, s in enumerate(samples):
            if o + i < len(out):
                out[o + i] += s
    return out


def ambiences():
    n = int(21.5 * RATE)
    rng = random.Random(11)
    write("amb_atelier", loop(mix(gain(noise(n, rng, 180), 0.5), pad(n, [110.0, 164.8, 220.4], 0.05))), 0.22)

    rng = random.Random(21)
    write("amb_citrus_grove", loop(mix(wind(n, rng, 900, 0.55), birds(n, rng, 16, 2600, 4800, 0.16))), 0.5)

    rng = random.Random(31)
    write("amb_botanical_garden", loop(mix(wind(n, rng, 650, 0.4, 5.0), birds(n, rng, 8, 3000, 5200, 0.1),
                                           pad(n, [261.6, 329.6, 392.0, 523.3], 0.035, 0.07))), 0.42)

    rng = random.Random(41)
    rustle = [r * e for r, e in zip(highpass(noise(n, rng, 6000), 1800), slow_env(n, rng, 1.3, 0.0, 0.5))]
    write("amb_cedar_forest", loop(mix(wind(n, rng, 380, 0.75, 5.5), gain(rustle, 0.35), birds(n, rng, 5, 1500, 2600, 0.09))), 0.5)

    rng = random.Random(51)
    crickets = []
    for i in range(n):
        t = i / RATE
        trill = 0.5 + 0.5 * math.sin(TAU * 23 * t)
        phrase = max(0.0, math.sin(TAU * 0.45 * t)) ** 2
        crickets.append(math.sin(TAU * 4300 * t) * trill * phrase * 0.018)
    write("amb_amber_twilight", loop(mix(pad(n, [55.0, 82.4, 110.3, 164.6], 0.22, 0.05), gain(noise(n, rng, 240), 0.5), crickets)), 0.45)

    rng = random.Random(61)
    surf = noise(n, rng, 1400)
    waves = []
    for i in range(n):
        t = i / RATE
        swell = (0.5 + 0.5 * math.sin(TAU * t / 7.0 - 1.2)) ** 2.2
        waves.append(surf[i] * (0.12 + 0.88 * swell))
    write("amb_coastal_haze", loop(mix(gain(waves, 0.9), wind(n, rng, 500, 0.3, 6.0)), 2.0), 0.5)


def effects():
    write("sfx_ui_click", tone([(1500, 1.0), (2250, 0.3)], 0.07, 0.012), 0.5)
    write("sfx_note_select", tone([(880, 1.0), (1320, 0.45), (1760, 0.2)], 0.6, 0.16), 0.5)
    write("sfx_note_clear", tone([(587, 1.0), (440, 0.5)], 0.35, 0.09), 0.4)
    write("sfx_invalid", place(0.5, (0.0, tone([(220, 1.0)], 0.18, 0.06)), (0.16, tone([(196, 1.0)], 0.3, 0.09))), 0.4)
    write("sfx_bottle_grab", tone([(2100, 1.0), (3150, 0.5), (4700, 0.25)], 0.3, 0.05), 0.4)
    chime = place(2.2, (0.0, tone([(523.3, 1.0), (1046.5, 0.3)], 1.6, 0.5)),
                  (0.22, tone([(659.3, 1.0), (1318.5, 0.3)], 1.6, 0.5)),
                  (0.44, tone([(784.0, 1.0), (1568.0, 0.3)], 1.7, 0.6)))
    write("sfx_perfume_created", chime, 0.55)
    write("sfx_portal_ready", place(1.8, (0.0, tone([(392.0, 1.0), (587.3, 0.6)], 1.6, 0.6)),
                                    (0.3, tone([(784.0, 0.7), (1174.7, 0.4)], 1.5, 0.5))), 0.45)
    rng = random.Random(71)
    n = int(1.3 * RATE)
    whoosh = [s * math.sin(math.pi * i / n) ** 2 for i, s in enumerate(noise(n, rng, 700))]
    write("sfx_transition", whoosh, 0.45)
    write("sfx_complete", place(2.4, (0.0, tone([(392.0, 1.0), (493.9, 0.8), (587.3, 0.8), (784.0, 0.4)], 2.3, 0.8))), 0.5)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    ambiences()
    effects()
    print("wrote", len(os.listdir(OUT)), "files to", OUT)
