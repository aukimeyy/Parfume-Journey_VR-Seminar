#!/usr/bin/env python3
"""Synthesises every sound of the perfume mood room (no samples, no downloads).

Run from the project root:  python3 Tools/generate_perfume_audio.py
Output: Assets/Audio/Perfume/*.wav, mono, 22.05 kHz, 16 bit. Loops crossfade their tail into their head.
Mojave Ghost world: dawn wind and distant birds, a midday breeze with faint bees, dusk crickets over
a warm low pad. Shared: room tone, glass clink, spray hiss, cap click.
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


def wind(seconds, rng, cutoff, gust=0.25):
    """Soft wind: low-passed noise with slow gusts."""
    n = int(seconds * RATE)
    air = noise(n, rng, cutoff)
    out = []
    for i, a in enumerate(air):
        g = 0.6 + gust * math.sin(TAU * 0.07 * i / RATE + 1.3) + 0.15 * math.sin(TAU * 0.19 * i / RATE)
        out.append(a * 3.0 * g)
    return out


def birds(seconds, rng, density):
    """Distant short chirps: rising and falling sine sweeps with a soft envelope."""
    n = int(seconds * RATE)
    out = [0.0] * n
    t = rng.uniform(0.5, 1.5)
    while t < seconds - 1.5:
        f0 = rng.uniform(2400, 3600)
        for c in range(rng.randint(2, 4)):
            start = int((t + c * 0.16) * RATE)
            length = int(rng.uniform(0.06, 0.11) * RATE)
            for k in range(length):
                if start + k >= n:
                    break
                x = k / length
                env = math.sin(math.pi * x) ** 2
                f = f0 * (1 + 0.25 * math.sin(math.pi * x))
                out[start + k] += 0.35 * env * math.sin(TAU * f * k / RATE)
        t += rng.uniform(1.2, 3.5) / density
    return lowpass(out, 5000)


def bees(seconds, rng):
    """Faint passing bee buzz: a 200-240 Hz tone with harmonics that swells and fades."""
    n = int(seconds * RATE)
    out = [0.0] * n
    for _ in range(3):
        start = rng.randrange(0, n - int(4 * RATE))
        length = int(rng.uniform(2.5, 4.0) * RATE)
        f = rng.uniform(200, 240)
        for k in range(length):
            x = k / length
            env = math.sin(math.pi * x) ** 2
            ph = TAU * (f + 6 * math.sin(TAU * 7 * k / RATE)) * k / RATE
            out[start + k] += 0.25 * env * (math.sin(ph) + 0.4 * math.sin(2 * ph) + 0.2 * math.sin(3 * ph))
    return lowpass(out, 1500)


def crickets(seconds, rng):
    """Cricket chorus: pulsed 4.2-4.8 kHz tones in groups."""
    n = int(seconds * RATE)
    out = [0.0] * n
    for voice in range(4):
        f = rng.uniform(4200, 4800)
        rate = rng.uniform(1.6, 2.4)
        phase = rng.uniform(0, 1)
        amp = rng.uniform(0.12, 0.22)
        for i in range(n):
            tt = i / RATE
            chirp = (tt * rate + phase) % 1.0
            if chirp < 0.18:
                pulse = 0.5 + 0.5 * math.sin(TAU * 30 * tt)
                out[i] += amp * pulse * math.sin(TAU * f * tt) * math.sin(math.pi * chirp / 0.18)
    return out


def click(rng):
    n = int(0.12 * RATE)
    return [math.exp(-i / (0.006 * RATE)) * (math.sin(TAU * 1800 * i / RATE) + 0.5 * math.sin(TAU * 4200 * i / RATE)) for i in range(n)]


def room_tone(rng):
    n = LOOP_SECONDS * RATE
    air = noise(n, rng, 400)
    hum = [0.05 * math.sin(TAU * 55 * i / RATE) + 0.03 * math.sin(TAU * 110 * i / RATE) for i in range(n)]
    return loop(mix([2.5 * a for a in air], hum))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = random.Random(7)
    S = LOOP_SECONDS
    # Shared sounds and the Mojave Ghost world. The earlier perfumes' clips live in Assets/Perfume/_Archive/Audio.
    clips = {
        "RoomTone": (room_tone(rng), 0.3),
        "Mojave_Dawn": (loop(mix(wind(S, rng, 500, 0.2), pad(["A3", "E4"], S, 0.15, rng, drift=0.05))), 0.5),
        "Mojave_Birds": (loop(birds(S, rng, 1.0)), 0.4),
        "Mojave_Midday": (loop(wind(S, rng, 900, 0.3)), 0.5),
        "Mojave_Bees": (loop(bees(S, rng)), 0.35),
        "Mojave_Dusk": (loop(mix(pad(["D2", "A2", "F3"], S, 0.1, rng, drift=0.04), wind(S, rng, 300, 0.15))), 0.55),
        "Mojave_Crickets": (loop(crickets(S, rng)), 0.35),
        "Glass_Clink": (clink(rng), 0.6),
        "Spray_Hiss": (hiss(rng), 0.5),
        "Cap_Click": (click(rng), 0.5),
    }
    for name, (samples, peak) in clips.items():
        write(name, samples, peak)
        print(f"{name}.wav  {len(samples) / RATE:.1f} s")


if __name__ == "__main__":
    main()
