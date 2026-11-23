#!/usr/bin/env python3
"""Synthesises every sound of the perfume mood room (no samples, no downloads).

Run from the project root:  python3 Tools/generate_perfume_audio.py
Output: Assets/Audio/Perfume/*.wav, mono, 22.05 kHz, 16 bit. Loops crossfade their tail into their head.
Register follows the scent: fresh = high and airy, floral = mid and soft, woody/amber = low and warm;
within a perfume the top layer is the brightest and the base the lowest.
"""
import math, os, random, struct, wave

RATE = 22050
TAU = 2 * math.pi
OUT = os.path.join("Assets", "Audio", "Perfume")
LOOP_SECONDS = 14


def note(name):
    """'A4' style note to Hz."""
    names = {"C": -9, "C#": -8, "D": -7, "D#": -6, "E": -5, "F": -4, "F#": -3, "G": -2, "G#": -1, "A": 0, "A#": 1, "B": 2}
    pitch, octave = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((names[pitch] + 12 * (octave - 4)) / 12)


def write(name, samples, peak=0.7):
    top = max(1e-9, max(abs(s) for s in samples))
    gain = peak / top
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1.0, min(1.0, s * gain)) * 32767)) for s in samples))


def lowpass(x, cutoff):
    a = 1 - math.exp(-TAU * cutoff / RATE)
    y, out = 0.0, []
    for s in x:
        y += a * (s - y)
        out.append(y)
    return out


def noise(n, rng, cutoff):
    return lowpass([rng.uniform(-1, 1) for _ in range(n)], cutoff)


def loop(samples, fade_s=2.0):
    f = int(fade_s * RATE)
    body = samples[:-f]
    for i in range(f):
        t = i / f
        body[i] = body[i] * t + samples[len(body) + i] * (1 - t)
    return body


def mix(*layers):
    n = min(len(l) for l in layers)
    return [sum(l[i] for l in layers) for i in range(n)]


def pad(notes, seconds, brightness, rng, breath=0.0, drift=0.12):
    """Detuned sine voices with slow swells; brightness 0..1 adds the 2nd and 3rd partials."""
    n = int(seconds * RATE)
    voices = []
    for name in notes:
        f = note(name)
        for detune in (-0.0018, 0.0016):
            voices.append((f * (1 + detune), rng.uniform(0, TAU), rng.uniform(0.04, drift), rng.uniform(0, TAU)))
    out = [0.0] * n
    h2, h3 = 0.35 * brightness, 0.18 * brightness
    for f, phase, lfo, lfo_phase in voices:
        w = TAU * f / RATE
        wl = TAU * lfo / RATE
        for i in range(n):
            p = phase + w * i
            amp = 0.6 + 0.4 * math.sin(lfo_phase + wl * i)
            out[i] += amp * (math.sin(p) + h2 * math.sin(2 * p) + h3 * math.sin(3 * p))
    if breath > 0:
        air = noise(n, rng, 1800 + 3000 * brightness)
        out = [o + breath * len(voices) * a for o, a in zip(out, air)]
    return lowpass(out, 900 + 4500 * brightness)


def chimes(seconds, rng, register, density, water=0.0):
    """Sparse bell plinks (inharmonic partials) and optional bubbling water."""
    n = int(seconds * RATE)
    out = [0.0] * n
    scale = [note(x) for x in register]
    t = rng.uniform(0.2, 0.8)
    while t < seconds - 2.5:
        f = rng.choice(scale)
        start = int(t * RATE)
        amp = rng.uniform(0.3, 0.7)
        for k in range(int(2.2 * RATE)):
            i = start + k
            if i >= n:
                break
            env = math.exp(-k / (0.45 * RATE))
            s = math.sin(TAU * f * k / RATE) + 0.4 * math.sin(TAU * f * 2.76 * k / RATE) + 0.2 * math.sin(TAU * f * 5.4 * k / RATE)
            out[i] += amp * env * s
        t += rng.uniform(0.6, 1.6) / density
    if water > 0:
        for _ in range(int(seconds * 9)):
            start = rng.randrange(0, n - 2000)
            f = rng.uniform(900, 2200)
            for k in range(1600):
                env = math.exp(-k / 260.0)
                out[start + k] += water * env * math.sin(TAU * (f + 1200 * k / 1600) * k / RATE)
    return out


def crackle(seconds, rng, rate, warmth):
    """Fire crackle: short filtered clicks plus a soft low rumble."""
    n = int(seconds * RATE)
    out = noise(n, rng, 120)
    out = [0.25 * warmth * s for s in out]
    for _ in range(int(seconds * rate)):
        start = rng.randrange(0, n - 400)
        amp = rng.uniform(0.2, 1.0)
        length = rng.randint(40, 300)
        for k in range(length):
            out[start + k] += amp * math.exp(-k / (length / 4)) * rng.uniform(-1, 1)
    return lowpass(out, 3500)


def clink(rng):
    n = int(0.9 * RATE)
    partials = [(2093.0, 1.0), (2093.0 * 2.32, 0.5), (2093.0 * 3.9, 0.3), (2093.0 * 5.6, 0.15)]
    out = []
    for i in range(n):
        env = math.exp(-i / (0.16 * RATE))
        out.append(env * sum(a * math.sin(TAU * f * i / RATE) for f, a in partials))
    return out


def hiss(rng):
    n = int(0.55 * RATE)
    base = [rng.uniform(-1, 1) for _ in range(n)]
    smooth = lowpass(base, 2500)
    out = []
    for i in range(n):
        t = i / n
        env = min(1.0, t / 0.05) * (1 - t) ** 1.5
        out.append(env * (base[i] - smooth[i]))
    return out


def room_tone(rng):
    n = LOOP_SECONDS * RATE
    air = noise(n, rng, 400)
    hum = [0.05 * math.sin(TAU * 55 * i / RATE) + 0.03 * math.sin(TAU * 110 * i / RATE) for i in range(n)]
    return loop(mix([2.5 * a for a in air], hum))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = random.Random(7)
    S = LOOP_SECONDS
    clips = {
        "RoomTone": (room_tone(rng), 0.35),
        # Aurelia Citrine: bright, airy, high.
        "Citrine_Top": (loop(pad(["A5", "C#6", "E6", "A6"], S, 1.0, rng, breath=0.05)), 0.6),
        "Citrine_Heart": (loop(pad(["D5", "F#5", "A5", "E6"], S, 0.7, rng, breath=0.04)), 0.6),
        "Citrine_Base": (loop(pad(["A3", "E4", "C#5"], S, 0.35, rng, breath=0.06)), 0.6),
        "Citrine_Chimes": (loop(chimes(S, rng, ["A6", "C#7", "E7", "B6"], 1.4, water=0.08)), 0.5),
        # Velours Rose: soft, round, mid-range.
        "Rose_Top": (loop(pad(["E4", "G#4", "B4", "E5"], S, 0.55, rng)), 0.6),
        "Rose_Heart": (loop(pad(["C4", "E4", "G4", "A4"], S, 0.35, rng, drift=0.08)), 0.6),
        "Rose_Base": (loop(pad(["F3", "A3", "C4"], S, 0.2, rng, drift=0.06)), 0.6),
        # Noir Ambre: dark, warm, low.
        "Ambre_Top": (loop(pad(["D3", "A3", "F4"], S, 0.4, rng, breath=0.03)), 0.6),
        "Ambre_Heart": (loop(pad(["A2", "E3", "A3"], S, 0.22, rng, breath=0.05, drift=0.06)), 0.6),
        "Ambre_Base": (loop(pad(["D2", "A2", "D3"], S, 0.12, rng, drift=0.05)), 0.65),
        "Ambre_Crackle": (loop(crackle(S, rng, 14, 1.0)), 0.5),
        # One-shots.
        "Glass_Clink": (clink(rng), 0.6),
        "Spray_Hiss": (hiss(rng), 0.5),
    }
    for name, (samples, peak) in clips.items():
        write(name, samples, peak)
        print(f"{name}.wav  {len(samples) / RATE:.1f} s")


if __name__ == "__main__":
    main()
