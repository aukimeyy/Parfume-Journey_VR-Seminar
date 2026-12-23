#!/usr/bin/env python3
"""Synthesises every sound of the perfume mood room (no samples, no downloads).

Run from the project root:  python3 Tools/generate_perfume_audio.py
Output: Assets/Audio/Perfume/*.wav, mono, 22.05 kHz, 16 bit. Loops crossfade their tail into their head.
Mojave Ghost world: dawn wind and distant birds, a midday breeze with faint bees, dusk crickets over
a warm low pad, and a dry, warm wooden note when the cedar is first picked up, and a soft, light chime when the naseberry is; for the magnolia a breath of air, a gentle bloom tone and a soft pad. Shared: room tone, glass clink, spray hiss, cap click.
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


def button_click():
    """A button touched (Phase 6.3): a soft, short tick, lower and quieter than the cap's click. No noise, no rng."""
    n = int(0.09 * RATE)
    return [min(1.0, i / 20) * math.exp(-i / (0.009 * RATE)) * (math.sin(TAU * 900 * i / RATE) + 0.3 * math.sin(TAU * 2300 * i / RATE)) for i in range(n)]


def wood_tone():
    """Cedar picked up (base notes step 3): one dry, warm, woody note, like a soft mallet on a wooden bar (D4, with the
    bar's 4x and 10x overtones dying fast), about 1.4 s. No noise, no rng."""
    n = int(1.4 * RATE)
    base = note("D4")
    # (frequency, level, seconds to fade to 1/e): the low body rings, the woody overtones are short.
    partials = [(base, 1.0, 0.42), (base * 2.0, 0.18, 0.2), (base * 4.0, 0.3, 0.07), (base * 10.0, 0.08, 0.02)]
    out = []
    for i in range(n):
        t = i / RATE
        attack = min(1.0, t / 0.004)
        out.append(attack * sum(a * math.exp(-t / d) * math.sin(TAU * f * t) for f, a, d in partials))
    return out


def fruit_bloom():
    """Naseberry, both halves picked up (2026-12-21): a distinct, bright, rising sound, unlike the cedar's low wooden
    note: three small glass-bell notes going up (E5, G#5, B5, 0.12 s apart) and a soft high shimmer (E7) that fades,
    a 12 ms attack on each so nothing clicks, about 1.4 s. No noise, no rng."""
    n = int(1.4 * RATE)
    notes = [(note("E5"), 0.0, 0.8), (note("G#5"), 0.12, 0.9), (note("B5"), 0.24, 1.0)]
    shimmer = note("E7")
    out = []
    for i in range(n):
        t = i / RATE
        v = 0.0
        for f, start, a in notes:
            u = t - start
            if u < 0:
                continue
            attack = min(1.0, u / 0.012)
            v += a * attack * (math.exp(-u / 0.35) * math.sin(TAU * f * u)
                               + 0.25 * math.exp(-u / 0.12) * math.sin(TAU * f * 2.76 * u))
        u = t - 0.24
        if u > 0:
            v += 0.12 * min(1.0, u / 0.08) * math.exp(-u / 0.5) * math.sin(TAU * shimmer * u) * (0.6 + 0.4 * math.sin(TAU * 6 * u))
        out.append(v)
    return out


def magnolia_breath():
    """Magnolia picked up (2026-12-21): a soft breath of air, soft noise that swells for 0.25 s and fades, about 0.9 s.
    Its own rng, so the shared sounds stay as they were."""
    rng = random.Random(21)
    n = int(0.9 * RATE)
    air = noise(n, rng, 1400)
    out = []
    for i, a in enumerate(air):
        t = i / RATE
        env = min(1.0, t / 0.25) * math.exp(-max(0.0, t - 0.25) / 0.22)
        out.append(a * env)
    return lowpass(out, 2200)


def magnolia_bloom():
    """Magnolia opening (2026-12-21): a gentle tone for the 4 s bloom, a soft D major chord (D5, F#5, A5) that swells in
    over 1.5 s, glides up a little as the petals open and fades. No noise, no rng."""
    n = int(4.2 * RATE)
    voices = [(note("D5"), 1.0), (note("F#5"), 0.7), (note("A5"), 0.55), (note("D6"), 0.2)]
    phases = [0.0] * len(voices)
    out = []
    for i in range(n):
        t = i / RATE
        env = min(1.0, t / 1.5) ** 2 * math.exp(-max(0.0, t - 1.5) / 1.4)
        glide = 1.0 + 0.012 * min(1.0, t / 3.0)
        v = 0.0
        for k, (f, a) in enumerate(voices):
            phases[k] += TAU * f * glide / RATE
            v += a * (math.sin(phases[k]) + 0.15 * math.sin(2 * phases[k]))
        out.append(env * v)
    return lowpass(out, 3000)


def magnolia_pad(seconds):
    """Magnolia open, midday (2026-12-21): a soft, airy pad that loops (D4, A4, F#5), quiet and bright. Its own rng."""
    rng = random.Random(31)
    return loop(pad(["D4", "A4", "F#5"], seconds, 0.25, rng, breath=0.004, drift=0.06))


def room_tone(rng):
    n = LOOP_SECONDS * RATE
    air = noise(n, rng, 400)
    hum = [0.05 * math.sin(TAU * 55 * i / RATE) + 0.03 * math.sin(TAU * 110 * i / RATE) for i in range(n)]
    return loop(mix([2.5 * a for a in air], hum))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = random.Random(7)
    S = LOOP_SECONDS
    # Shared sounds and the Mojave Ghost world.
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
        # Last, and without the shared rng, so every sound above stays exactly as it was.
        "Cedar_Tone": (wood_tone(), 0.45),
        "Naseberry_Bloom": (fruit_bloom(), 0.5),
        "Magnolia_Breath": (magnolia_breath(), 0.4),
        "Magnolia_Bloom": (magnolia_bloom(), 0.45),
        "Magnolia_Pad": (magnolia_pad(S), 0.4),
        "Button_Click": (button_click(), 0.45),
    }
    for name, (samples, peak) in clips.items():
        write(name, samples, peak)
        print(f"{name}.wav  {len(samples) / RATE:.1f} s")


if __name__ == "__main__":
    main()
