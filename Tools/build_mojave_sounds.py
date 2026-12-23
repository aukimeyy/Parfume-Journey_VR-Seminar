"""Builds the Mojave Ghost sounds of Phase 5.6 from the CC0 / public-domain recordings of the kit.

Run:  Art/Work/blender_slot.sh --python build_mojave_sounds.py -- <source folder> <output folder>
Needs only numpy (Blender's Python) and macOS afconvert. Same input gives the same output.
Makes three wind loops, single animal calls, footsteps, three 60 s previews, check pictures and manifest.json.
"""
import json, os, shutil, struct, subprocess, sys, tempfile, zlib
import numpy as np

SRC, OUT = sys.argv[sys.argv.index("--") + 1:][:2]
TMP = tempfile.mkdtemp(prefix="mojave_sounds_")
SR = 48000
CHECKED = "2026-12-23"
CC0, PD = "CC0 1.0", "Public domain (NPS)"
FS = "own page shows Creative Commons 0"
INAT = "licence not re-checked: the page answered 403 Forbidden; CC0 is what the kit's sources.csv says"
NPS = "own page credits NPS but has no licence line; the NPS Sound Gallery page that lists it says 'The files are in the public domain and may be downloaded.'"
SOURCES = {  # key: file, author, link, licence, licence check
    "wind": ("697217__dhallcomposer__looping-gentle-wind-ambience-on-an-open-desert-plain.wav", "dhallcomposer (Freesound)", "https://freesound.org/people/dhallcomposer/sounds/697217/", CC0, FS),
    "cricket": ("166176__felixblume__cricket-in-the-desert-close-recording.wav", "felix.blume (Freesound)", "https://freesound.org/people/felix.blume/sounds/166176/", CC0, FS),
    "steps1": ("705745__felixblume__footsteps-wearing-sneakers-walking-on-sand-gravel-pathway-in-the-desert-with-road-hum.wav", "felix.blume (Freesound)", "https://freesound.org/people/felix.blume/sounds/705745/", CC0, FS),
    "steps2": ("705747__felixblume__footsteps-wearing-sneakers-walking-on-sand-gravel-in-the-desert-with-road-hum.wav", "felix.blume (Freesound)", "https://freesound.org/people/felix.blume/sounds/705747/", CC0, FS),
    "rice": ("264124__kessir__footsteps-in-sand.wav", "kessir (Freesound)", "https://freesound.org/people/kessir/sounds/264124/", CC0, FS),
    "wren": ("cactus-wren_1.wav", "andy71 (iNaturalist)", "https://www.inaturalist.org/observations/150173483", CC0, INAT),
    "quail1": ("gambels-quail_1.mp3", "quercus_e (iNaturalist)", "https://www.inaturalist.org/observations/162083009", CC0, INAT),
    "quail2": ("gambels-quail_2.m4a", "markhl (iNaturalist)", "https://www.inaturalist.org/observations/351314136", CC0, INAT),
    "sparrow": ("black-throated-sparrow.m4a", "whiteoak (iNaturalist)", "https://www.inaturalist.org/observations/148231697", CC0, INAT),
    "dove": ("mourning-dove.m4a", "whiteoak (iNaturalist)", "https://www.inaturalist.org/observations/271578578", CC0, INAT),
    "chorus": ("nps_DawnchorusinAmphitheater.mp3", "National Park Service", "https://www.nps.gov/subjects/sound/sounds-dawnchorus_bryce.htm", PD, NPS.replace("credits NPS but has no licence line", "shows only a server error")),
    "raven": ("nps_CommonRavenGRTE.mp3", "National Park Service", "https://www.nps.gov/subjects/sound/sounds-common-raven.htm", PD, NPS),
    "bee": ("nps_BeeYOSE.mp3", "National Park Service", "https://www.nps.gov/subjects/sound/sounds-bee.htm", PD, NPS),
}
BED_LUFS, CALL_LUFS, STEP_LUFS, PEAK = -26.0, -20.0, -30.0, 10 ** (-3.2 / 20)
BED_S, FADE_S = 56, 6
# name: source, start, end, high-pass, low-pass, STFT size, noise floor in dB, windows to keep (None: all)
CALLS = {
    "Mojave_Wren_1": ("wren", 13.02, 15.42, 1400, 4500, 1024, -24, None),
    "Mojave_Wren_2": ("wren", 1.25, 2.42, 1700, 4500, 1024, -24, None),
    "Mojave_Quail_1": ("quail1", 2.15, 2.75, 700, 9000, 1024, -26, None),
    "Mojave_Quail_2": ("quail2", 9.09, 9.60, 1300, 9000, 1024, -26, None),
    "Mojave_Sparrow_1": ("sparrow", 2.78, 4.06, 1900, 9500, 512, -24, None),
    "Mojave_Dove_1": ("dove", 0.42, 3.32, 462, 510, 4096, -30, ((0.05, 0.86), (2.20, 2.84))),
    "Mojave_Raven_1": ("raven", 4.44, 5.40, 480, 7000, 1024, -26, None),
    "Mojave_Raven_2": ("raven", 3.38, 4.40, 480, 7000, 1024, -26, None),
    "Mojave_Raven_3": ("raven", 0.34, 1.40, 480, 7000, 1024, -26, None),
    "Mojave_Bee_1": ("bee", 0.0, 2.84, 140, 5500, 1024, -12, None),
}
# rough onsets in seconds in the two walks; chosen from the picture sheets, one hit each, no pairs
GRAVEL = [("steps1", t) for t in (10.046, 13.660, 35.844, 53.416, 55.818, 65.635, 95.626, 109.265, 129.831, 148.651)] + [("steps2", 7.366), ("steps2", 45.716)]
SAND = [("steps2", t) for t in (10.632, 32.097, 35.478, 60.404, 62.736, 68.949, 78.137)] + [("steps1", t) for t in (75.384, 119.546, 130.862)]


LEFT_OUT = {
    "black-throated-sparrow.m4a, second song (6.4 s)": "wind and handling noise under it, not clean after filtering",
    "cactus-wren_1.wav, calls at 4.7 s and 10 s": "too faint, close to the hiss",
    "cactus-wren_1.wav, 0.4 to 1.2 s": "a voice under the first call; only the part after it is used",
    "cactus-wren_2.mp3": "the wren is faint under louder birds of another kind and a knock",
    "mourning-dove.m4a, 1.7 s and after 3.6 s": "speech; the sound at 1.7 s has partials at 266 and 533 Hz like the speech, so it is not counted as a coo",
    "nps_CommonRavenGRTE.mp3, second caw": "weakest of the four",
    "nps_DawnchorusinAmphitheater.mp3, after 6.9 s": "one loud whistle that would give the loop away",
    "426226 (steps backup), nps_Cricket.mp3, nps_CommonPoorwillGRBA.mp3, Fantozzi-footsteps.7z": "not needed",
}


# ---- files ----
def decode(key):
    dst = os.path.join(TMP, key + ".wav")
    if not os.path.exists(dst):
        subprocess.run(["afconvert", "-f", "WAVE", "-d", "LEF32@48000", "--src-complexity", "bats", "--src-quality", "127",
                        os.path.join(SRC, SOURCES[key][0]), dst], check=True)
    return dst


def read(key, start=0.0, dur=None):
    """float32 array (samples, channels), only the asked part is loaded"""
    with open(decode(key), "rb") as f:
        f.read(12)
        while True:
            cid, size = struct.unpack("<4sI", f.read(8))
            if cid == b"fmt ":
                ch = struct.unpack("<HH", f.read(size)[:4])[1]
            elif cid == b"data":
                break
            else:
                f.seek(size + (size & 1), 1)
        first, total = int(start * SR), size // (4 * ch)
        n = total - first if dur is None else min(total - first, int(dur * SR))
        f.seek(first * 4 * ch, 1)
        return np.frombuffer(f.read(n * 4 * ch), "<f4").reshape(-1, ch)


def write(name, x):
    x = x.reshape(len(x), -1)
    d = np.round(x * 32767).astype("<i2").tobytes()
    ch = x.shape[1]
    with open(os.path.join(OUT, name + ".wav"), "wb") as f:
        f.write(struct.pack("<4sI4s4sIHHIIHH4sI", b"RIFF", 36 + len(d), b"WAVE", b"fmt ", 16, 1, ch, SR, SR * 2 * ch, 2 * ch, 16, b"data", len(d)) + d)


# ---- filters ----
def hp(fc, o=4): return lambda f: 1 / np.sqrt(1 + (fc / np.maximum(f, 1e-3)) ** (2 * o))
def lp(fc, o=4): return lambda f: 1 / np.sqrt(1 + (f / fc) ** (2 * o))


def filt(x, *hs, circular=False):
    """zero-phase filter; circular for loops, reflected edges otherwise"""
    p = 0 if circular else min(len(x) - 1, SR // 2)
    y = np.pad(x, p, mode="reflect") if p else x
    f = np.fft.rfftfreq(len(y), 1 / SR)
    g = np.prod([h(f) for h in hs], axis=0)
    return np.fft.irfft(np.fft.rfft(y) * g.astype(np.float32 if x.dtype == np.float32 else float), len(y))[p:p + len(x)]


def smooth(x, seconds):
    """circular Hann smoothing"""
    n = max(3, int(seconds * SR)); w = np.zeros(len(x)); h = np.hanning(n); w[:n] = h / h.sum()
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(np.roll(w, -(n // 2))), len(x))


def denoise(x, noise, nfft, floor_db, over=1.6):
    """Wiener filter with a smoothed gain, so that what is left of the noise stays even and not watery"""
    hop, w = nfft // 4, np.hanning(nfft + 1)[:-1]

    def frames(a):
        a = np.pad(a, nfft)
        return np.lib.stride_tricks.sliding_window_view(a, nfft)[::hop] * w
    N = np.percentile(np.abs(np.fft.rfft(frames(noise), axis=1)[3:-3]) ** 2, 40, axis=0) * 1.95 * over
    X = np.fft.rfft(frames(x), axis=1); P = np.abs(X) ** 2
    G, prev, low = np.empty(P.shape), np.zeros(P.shape[1]), 10 ** (floor_db / 20)
    for i in range(len(P)):
        post = P[i] / N; prio = .85 * prev + .15 * np.maximum(post - 1, 0) if i else np.maximum(post - 1, 0)
        prio = np.maximum(prio, .6 * np.maximum(post - 1, 0)); G[i] = prio / (1 + prio); prev = G[i] ** 2 * post
    k = np.array([.25, .5, .25])
    G = np.apply_along_axis(lambda a: np.convolve(np.pad(a, 1, mode="edge"), k, "valid"), 1, G)
    Y = np.fft.irfft(X * np.maximum(G, low), axis=1) * w
    y = np.zeros(len(x) + 3 * nfft)
    for i in range(len(Y)):
        y[i * hop:i * hop + nfft] += Y[i]
    return y[nfft:nfft + len(x)] / 1.5


def fades(x, a, b):
    x = x.copy(); a, b = int(a * SR), int(b * SR)
    x[:a] *= .5 - .5 * np.cos(np.pi * np.arange(a) / a); x[-b:] *= .5 + .5 * np.cos(np.pi * np.arange(1, b + 1) / b)
    return x


def limit(x, ceiling, ms=1.5):
    g = np.minimum(1, ceiling / np.maximum(np.abs(x), 1e-9)); r = int(ms * SR / 1000)
    if g.min() >= 1: return x
    m = np.lib.stride_tricks.sliding_window_view(np.pad(g, 2 * r, constant_values=1), 2 * r + 1).min(1)
    h = np.hanning(2 * r + 3)[1:-1]
    return x * np.convolve(m, h / h.sum(), "valid")


# ---- loudness, ITU-R BS.1770 / EBU R128 ----
def kweight(x):
    f = np.fft.rfftfreq(len(x) + SR, 1 / SR); z = np.exp(-2j * np.pi * f / SR)
    a = (1.53512485958697 - 2.69169618940638 * z + 1.19839281085285 * z * z) / (1 - 1.69065929318241 * z + .73248077421585 * z * z)
    b = (1 - 2 * z + z * z) / (1 - 1.99004745483398 * z + .99007225036621 * z * z)
    return np.fft.irfft(np.fft.rfft(x, len(x) + SR) * a * b, len(x) + SR)[:len(x)]


def energy(x):
    """K-weighted energy in steps of 10 ms, worked out in parts of 10 s to keep memory low"""
    x = x.reshape(len(x), -1); x = x[:len(x) // 480 * 480]; out = []
    for a in range(0, len(x), 10 * SR):
        p = min(a, SR // 2); part = x[a - p:a + 10 * SR]
        out.append(sum(np.square(kweight(part[:, c])[p:]).reshape(-1, 480).mean(1) for c in range(x.shape[1])))
    return np.concatenate(out)


def blocks(e, win, hop):
    s = np.concatenate([[0], np.cumsum(e)]); n = round(win * 100)
    return ((s[n:] - s[:-n]) / n)[::round(hop * 100)]


def db(p): return -.691 + 10 * np.log10(np.maximum(p, 1e-12))


def loudness(x):
    """integrated, short-term max (3 s) and momentary max (0.4 s); short files are measured with silence around them"""
    pad = np.zeros((3 * SR,) + x.shape[1:]); e = energy(np.concatenate([pad, x, pad]) if len(x) < 30 * SR else x)
    b = blocks(e, .4, .1 if len(x) > 3 * SR else .01); g = b[db(b) > -70]
    g = g[db(g) > db(g.mean()) - 10]
    return float(db(g.mean())), float(db(blocks(e, 3, .02).max())), float(db(b.max()))


def dbfs(v): return float(20 * np.log10(max(1e-9, v)))


def level(x, target, most):
    """to the target short-term loudness; spikes are held under -3 dBFS, but never by more than `most` dB, else the file stays quieter"""
    gain = 1.0; top = np.abs(x).max()
    for _ in range(5):
        y = limit(x * gain, PEAK); gain = min(gain * 10 ** ((target - loudness(y)[1]) / 20), PEAK * 10 ** (most / 20) / top)
    STATS["limited"] = round(max(0.0, dbfs(top * gain) - dbfs(PEAK)), 1)
    return limit(x * gain, PEAK)


# ---- beds ----
def flatten(x, amount):
    """takes out the hollow tones of the wind recording: narrow humps in its average spectrum"""
    n = 8192; P = np.mean(np.abs(np.fft.rfft(np.lib.stride_tricks.sliding_window_view(x, n)[::n // 2] * np.hanning(n), axis=1)) ** 2, 0)
    f = np.fft.rfftfreq(n, 1 / SR)[1:]; L = 10 * np.log10(P[1:]); lf = np.log2(f); g = np.arange(lf[0], lf[-1], 1 / 48); l = np.interp(g, lf, L)
    box = lambda a, o: np.convolve(np.pad(a, int(o * 24), mode="edge"), np.ones(2 * int(o * 24) + 1) / (2 * int(o * 24) + 1), "valid")
    corr = np.clip(box(l, 2.0) - box(l, .12), -12, 9) * amount
    return lambda q: 10 ** (np.interp(np.log2(np.maximum(q, 1)), g, corr) / 20)


def wind(start, second, calm, *hs):
    """two layers of the wind, the second one backwards with left and right swapped, so that no gust comes back in the loop"""
    s = read("wind"); n, m = (BED_S + FADE_S) * SR, len(s); i = np.arange(n)
    x = s[(i + int(start * SR)) % m] + np.float32(.8) * s[(int(second * SR) - i) % m][:, ::-1]
    f, L = FADE_S * SR, BED_S * SR; t = np.linspace(0, np.pi / 2, f, dtype=np.float32)[:, None]
    y = x[:L].copy(); y[:f] = x[:f] * np.sin(t) + x[L:] * np.cos(t)
    eq = flatten(s.mean(1), .8)
    y = np.stack([filt(y[:, c], hp(75), eq, *hs, circular=True) for c in (0, 1)], 1)
    e = np.sqrt(np.maximum(smooth((y ** 2).mean(1), 2.0), 1e-12)); y = y * ((e / e.mean()) ** -calm).astype(np.float32)[:, None]
    q = db((y ** 2).mean(1).reshape(-1, SR).mean(1)); k = range(len(q))   # the loop may start anywhere: take the calmest place
    return np.roll(y, -SR * min(k, key=lambda j: max(abs(q[j - 1] - q[j]), abs(q[j - 2] - q[(j + 1) % len(q)]))), axis=0)


def far_away(x, rng, decay, wet):
    """distance: the open plain answers with a short, diffuse tail, different left and right"""
    n = int(decay * 3 * SR); out = np.zeros((len(x) + n, 2))
    for c in (0, 1):
        ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (decay * SR)); ir /= np.sqrt((ir ** 2).sum())
        k = len(x) + n; out[:, c] = np.fft.irfft(np.fft.rfft(x, k) * np.fft.rfft(ir, k), k) * wet
    out[:len(x)] += x[:, None] * (1 - wet); return out


def add(bed, x, at, pan, gain):
    """adds a mono or stereo sound; what runs over the end comes in again at the start"""
    x = x if x.ndim == 2 else np.stack([x, x], 1); a = (pan + 1) * np.pi / 4
    i = (int(at * SR) + np.arange(len(x))) % len(bed)
    bed[i] += x * np.array([np.cos(a), np.sin(a)]) * gain * 1.414


def krms(x): return np.sqrt(energy(x).mean())


def crickets(rng):
    """the chirps of the real cricket, set far away as three animals, harsh highs rolled off"""
    x = read("cricket").mean(1).astype(float); x = filt(x, hp(2300), lp(4800, 5)); e = smooth(np.abs(x), .12); on = e > e.max() * .06
    edge = np.flatnonzero(np.diff(on.astype(int))); on = edge.reshape(-1, 2) if not on[0] and len(edge) % 2 == 0 else edge[1:len(edge) - (len(edge) + 1) % 2].reshape(-1, 2)
    chirps = [x[max(0, a - 1500):b + 1500] for a, b in on if (b - a) / SR > .2]
    chirps = [fades(c / np.sqrt((c ** 2).mean()), .01, .02) for c in chirps]
    out = np.zeros((BED_S * SR, 2))
    for pan, gain, pitch, gap, wet in ((-.65, 1, 1, 4.2, .4), (.5, .6, .955, 5.4, .55), (.05, .4, 1.03, 6.5, .65)):
        t, order = rng.uniform(0, 2), []
        while t < BED_S - 1.5:
            if not order: order = list(rng.permutation(len(chirps)))
            c = chirps[order.pop()]; q = np.arange(0, len(c) - 1, pitch); c = np.interp(q, np.arange(len(c)), c)
            add(out, far_away(c, rng, .06, wet), t, pan, gain * rng.uniform(.8, 1)); t += len(c) / SR + gap * rng.uniform(.6, 1.4)
    return out, len(chirps)


def chorus():
    """the 10 s of real dawn birds, used once per loop in two separate swells, so no phrase comes twice in a loop; the loud whistle after 7 s would give the loop away and is left out"""
    x = read("chorus").mean(1).astype(float); y = denoise(filt(x, hp(1700), lp(5500, 3)), filt(x, hp(1700), lp(5500, 3)), 1024, -20)
    y /= (smooth(np.sqrt(smooth(y ** 2, .25).clip(1e-12)), .5) + 1e-4) ** .5
    out = np.zeros((BED_S * SR, 2)); rng = np.random.default_rng(5)
    for a, b, at, pan in ((0, 3.7, 9, -.55), (3.2, 6.9, 36, .5)):
        add(out, far_away(fades(y[int(a * SR):int(b * SR)], 1.4, 1.4), rng, .22, .55), at, pan, 1)
    return out


def bed(name):
    rng = np.random.default_rng(2)
    if name == "Dawn":
        x = wind(3, 30, .6, lp(420, 1), lp(3000, 2)); extra, under = chorus(), 19
    elif name == "Midday":
        x = wind(17, 11, .15, hp(110, 2), lp(1500, 1), lp(9000, 2)); extra, under = None, 0
    else:
        x = wind(29, 38, .45, lp(520, 1), lp(2600, 2)); (extra, _), under = crickets(rng), 15
    if extra is not None:
        busy = extra[np.abs(extra).max(1) > np.abs(extra).max() * .02]
        extra *= krms(x) / krms(busy) * 10 ** (-under / 20)
        STATS[name] = dict(layer_loudness_under_wind_db=under, layer_peak_dbfs_rel=round(dbfs(np.abs(extra).max()) - dbfs(np.abs(x).max()), 1))
        x = x + extra
    for _ in range(2): x = x * 10 ** ((BED_LUFS - loudness(x)[0]) / 20)
    return x.astype(np.float32)


# ---- single calls and steps ----
def call(name):
    key, a, b, lo, hi, nfft, floor, keep = CALLS[name]
    x = read(key).mean(1).astype(float); x = filt(x, hp(lo, 14 if key == "dove" else 6), lp(hi, 14 if key == "dove" else 3))
    y = denoise(x[int(a * SR):int(b * SR)], x if key not in ("quail2",) else x[int(8.75 * SR):int(9.9 * SR)], nfft, floor, 1.6 if key != "bee" else .4)
    if keep:
        g = np.zeros(len(y))
        for s, e in keep: g[int(s * SR):int(e * SR)] = fades(np.ones(int(e * SR) - int(s * SR)), .07, .12)
        y = y * g
    if keep and key == "dove":   # the voice between the two coos goes, and the pause gets a natural length
        y = np.concatenate([y[:int(.98 * SR)], y[int(2.12 * SR):]])
    return level(fades(y, .02 if key != "bee" else .35, .08 if key != "bee" else .6), CALL_LUFS, 3)


def step(surface, index):
    key, t = (GRAVEL if surface == "Gravel" else SAND)[index]
    near = read(key, max(0, t - 4), 8).mean(1).astype(float); o = int(min(t, 4) * SR); near = filt(near, hp(170, 4))
    a = o - int(.1 * SR); x = denoise(near[a:a + int(.95 * SR)], near, 512, -20)
    e = np.sqrt(np.convolve(x ** 2, np.ones(240) / 240, "same")); top = e[int(.06 * SR):int(.5 * SR)].max()
    s = int(.06 * SR) + int(np.argmax(e[int(.06 * SR):] > top * .16))
    slow = np.sqrt(np.convolve(x ** 2, np.ones(1920) / 1920, "same")); last = s + int(np.flatnonzero(slow[s:s + int(.55 * SR)] > slow.max() * .07)[-1])
    n = int(np.clip((last - s) / SR + .03, .28, .58) * SR); x = x[s - int(.006 * SR):s - int(.006 * SR) + n]
    if surface == "Sand":
        env = np.sqrt(np.convolve(x ** 2, np.hanning(1441) / np.hanning(1441).sum(), "same"))
        x = limit(x, np.percentile(np.abs(x[:int(.25 * SR)]), 97), 2.5)
        rice = filt(read("rice", 11 + 1.1 * index, 1).mean(1).astype(float), hp(300), lp(4500, 2))[:len(x)]
        x = filt(x + rice / np.sqrt((rice ** 2).mean()) * env * .35, lp(2600, 1), lp(6000, 2))
    else:
        x = filt(x, lp(13000, 2), lambda f: 1 + .5 / (1 + (1800 / np.maximum(f, 1)) ** 2))
    return level(fades(x, .003, min(.14, n / SR * .35)), STEP_LUFS, 6)


# ---- previews ----
def preview(tone, beds, clips, rng):
    x = np.concatenate([beds[tone], beds[tone][:(60 - BED_S) * SR]]); log = []
    plan = {"Dawn": [("Mojave_Wren_1", 5, -.6, -13), ("Mojave_Quail_1", 22, .7, -14), ("Mojave_Sparrow_1", 42.5, -.3, -14)],
            "Midday": [("Mojave_Raven_1", 7, .6, -12), ("Mojave_Bee_1", 40, -.5, -11)],
            "Sunset": [("Mojave_Dove_1", 11, -.4, -11)]}[tone]
    for name, at, pan, g in plan:
        at += rng.uniform(-1, 1); add(x, clips[name], at, pan, 10 ** (g / 20)); log.append(f"{at:.1f} s {name} {g} dB")
    t = 28.0; order = [("Sand", i) for i in rng.permutation(len(SAND))[:4]] + [("Gravel", i) for i in rng.permutation(len(GRAVEL))[:4]]
    for k, (s, i) in enumerate(order):
        n = f"Step_{s}_{i + 1:02d}"; c = clips[n]; p = rng.uniform(.96, 1.04); q = np.arange(0, len(c) - 1, p); c = np.interp(q, np.arange(len(c)), c)
        g = STEP_GAIN + rng.uniform(-1, 1); add(x, c, t, (-.12, .12)[k % 2], 10 ** (g / 20)); log.append(f"{t:.1f} s {n} {g:.1f} dB"); t += .58 + rng.uniform(-.025, .025)
    return np.stack([limit(x[:, c], PEAK) for c in (0, 1)], 1), log


# ---- pictures ----
def png(name, a):
    h, w = a.shape[:2]; c = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    with open(os.path.join(OUT, name), "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + c(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + c(b"IDAT", zlib.compress(b"".join(b"\0" + a[i].tobytes() for i in range(h)), 6)) + c(b"IEND", b""))


FONT = dict(zip("0123456789.-_ ABCDEFGHIJKLMNOPQRSTUVWXYZ", (
    "111101101101111 010110010010111 111001111100111 111001111001111 101101111001001 111100111001111 111100111101111 111001010010010 111101111101111 111101111001111 "
    "000000000000010 000000111000000 000000000000111 000000000000000 010101111101101 110101110101110 011100100100011 110101101101110 111100110100111 111100110100100 "
    "011100101101011 101101111101101 111010010010111 001001001101010 101101110101101 100100100100111 101111111101101 110101101101101 010101101101010 110101110100100 "
    "010101101110011 110101110101101 011100010001110 111010010010010 101101101101111 101101101101010 101101111111101 101101010101101 101101010010010 111001010100111").split()))


def picture(x, label, w=1500, hw=110, hs=240, fmax=16000, lo=-110, hi=-35, nfft=2048, marks=()):
    """waveform (scaled to its peak) over a spectrogram from 60 Hz to 16 kHz; dotted lines at 100, 1000 and 10000 Hz"""
    n = len(x); img = np.zeros((hw + hs, w, 3), np.uint8); img[:hw] = 20; e = np.linspace(0, n, w + 1).astype(int); pk = max(1e-6, np.abs(x).max())
    for i in range(w):
        s = x[e[i]:max(e[i] + 1, e[i + 1])] / pk; img[int(hw * (.5 - s.max() * .47)):int(hw * (.5 - s.min() * .47)) + 1, i] = (120, 200, 255)
    win = np.hanning(nfft); px = np.pad(x, nfft // 2 + 1); c = np.linspace(0, n - 1, w).astype(int); k = 60 * (fmax / 60) ** np.linspace(1, 0, hs) * nfft / SR; k0 = k.astype(int); S = np.empty((hs, w))
    for i in range(0, w, 200):
        F = np.abs(np.fft.rfft(np.stack([px[j:j + nfft] for j in c[i:i + 200]]) * win, axis=1)) * 2 / win.sum(); S[:, i:i + 200] = (F[:, k0] * (1 - k + k0) + F[:, k0 + 1] * (k - k0)).T
    v = np.clip((20 * np.log10(S + 1e-9) - lo) / (hi - lo), 0, 1) * 4; j = np.minimum(v.astype(int), 3); m = np.array([[0, 0, 10], [60, 10, 110], [170, 40, 100], [245, 120, 30], [255, 250, 170]], float)
    img[hw:] = m[j] * (1 - (v - j)[..., None]) + m[j + 1] * (v - j)[..., None]
    for g in (100, 1000, 10000): img[hw + int((1 - np.log(g / 60) / np.log(fmax / 60)) * hs), ::6] = 255
    for t in marks: img[:, min(w - 1, int(t * SR / n * w))] = (0, 255, 80)
    for q, ch in enumerate(label.upper()):
        for b, on in enumerate(FONT.get(ch, "0" * 15)):
            if on == "1": img[4 + b // 3 * 2:6 + b // 3 * 2, 4 + q * 8 + b % 3 * 2:6 + q * 8 + b % 3 * 2] = (0, 255, 80)
    return img


def grid(name, tiles, cols):
    h, w = tiles[0].shape[:2]; a = np.full((-(-len(tiles) // cols) * (h + 5), cols * (w + 5), 3), 80, np.uint8)
    for i, t in enumerate(tiles): a[i // cols * (h + 5):i // cols * (h + 5) + h, i % cols * (w + 5):i % cols * (w + 5) + w] = t
    png(name, a)


def loop_test(x):
    """three loops in a row: sample step and level at the join, against the rest of the file"""
    d = np.abs(np.diff(x, axis=0, append=x[:1])).max(1); e = np.tile((x ** 2).mean(1).reshape(-1, 4800).mean(1), 3)
    s = np.concatenate([[0], np.cumsum(e)]); r = db((s[10:] - s[:-10]) / 10); jump = np.abs(r[10:] - r[:-10]); n = len(x) // 4800
    return dict(step_at_join=round(float(d[-1]), 5), step_p99_9_in_file=round(float(np.percentile(d, 99.9)), 5),
                level_change_at_joins_db=[round(float(jump[k * n - 10]), 2) for k in (1, 2)], level_change_p95_in_file_db=round(float(np.percentile(jump, 95)), 2))


STATS, STEP_GAIN = {}, -7.0
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True); files, clips, beds = [], {}, {}

    def deliver(name, x, keys, kind, note, extra=None):
        write(name, x); i, s, m = loudness(x)
        files.append(dict(file=name + ".wav", type=kind, channels=x.ndim, length_s=round(len(x) / SR, 3), lufs_integrated=round(i, 1), lufs_short_term_max=round(s, 1), lufs_momentary_max=round(m, 1), peak_dbfs=round(dbfs(np.abs(x).max()), 1),
                          sources=[dict(zip(("file", "author", "link", "licence", "licence_check"), SOURCES[k])) | {"date_rechecked": None if SOURCES[k][4] == INAT else CHECKED} for k in keys], made_by=note) | (extra or {}))
        print(f"{name:20s} {len(x) / SR:6.2f} s  I {i:6.1f}  S {s:6.1f}  M {m:6.1f}  pk {dbfs(np.abs(x).max()):5.1f}", extra or "", flush=True)

    rows, joins = [], []
    for tone, keys, note in (("Dawn", ["wind", "chorus"], "calm, darker wind; Bryce Canyon birds once per loop in two faint swells"), ("Midday", ["wind"], "dry, brighter wind"), ("Sunset", ["wind", "cricket"], "soft wind; real cricket chirps set far away as three animals")):
        x = beds[tone] = bed(tone); deliver("Mojave_Bed_" + tone, x, keys, "loop", note, {"loop_test": loop_test(x)} | STATS.get(tone, {}))
        y = np.tile(x.mean(1), 3); rows.append(picture(y, f"{tone} three loops", marks=(BED_S, 2 * BED_S))); joins.append(picture(y[(BED_S - 1) * SR:(BED_S + 1) * SR], f"{tone} 1 s either side of the join", w=1500, hs=160, marks=(1,)))
    grid("Sheet_Beds.png", rows, 1); grid("Sheet_Bed_Joins.png", joins, 1)
    tiles = []
    for name in CALLS:
        x = clips[name] = call(name); deliver(name, x, [CALLS[name][0]], "single call, mono", f"cut from {CALLS[name][1]:.2f} to {CALLS[name][2]:.2f} s, filtered {CALLS[name][3]} to {CALLS[name][4]} Hz, hiss reduced" + (", a voice between the two coos cut out and the pause shortened" if name == "Mojave_Dove_1" else ""), {"spikes_limited_db": STATS["limited"]})
        tiles.append(picture(np.pad(x, (4800, 4800)), name[7:], w=460, nfft=1024, lo=-100))
    grid("Sheet_Calls.png", tiles, 4)
    for surface, items in (("Sand", SAND), ("Gravel", GRAVEL)):
        tiles = []
        for i, (key, t) in enumerate(items):
            name = f"Step_{surface}_{i + 1:02d}"; x = clips[name] = step(surface, i)
            e = np.sqrt(np.convolve(x ** 2, np.ones(96) / 96, "same")); onset = float(np.argmax(e > e.max() * .16) / SR * 1000)
            F = np.abs(np.fft.rfft(x)) ** 2; cen = float((F * np.fft.rfftfreq(len(x), 1 / SR)).sum() / F.sum())
            deliver(name, x, [key] + (["rice"] if surface == "Sand" else []), "footstep, mono", f"step at {t:.2f} s of the walk, high-pass 170 Hz, road hum reduced" + (", highs softened, rice layer about 9 dB under the step" if surface == "Sand" else ""), dict(onset_ms=round(onset, 1), spectral_centre_hz=round(cen), spikes_limited_db=STATS["limited"]))
            tiles.append(picture(np.pad(x, (0, int(.62 * SR) - len(x))), f"{surface} {i + 1:02d}", w=360, hs=170, nfft=512, lo=-100))
        grid(f"Sheet_Steps_{surface}.png", tiles, 4)
    rows = []
    for k, tone in enumerate(("Dawn", "Midday", "Sunset")):
        x, log = preview(tone, beds, clips, np.random.default_rng(20 + k)); used = [l.split(" s ")[1].split()[0] for l in log]
        keys = list(dict.fromkeys(s["file"] for f in files if f["file"][:-4] in used + ["Mojave_Bed_" + tone] for s in f["sources"]))
        deliver("Preview_" + tone, x, [k2 for k2, v in SOURCES.items() if v[0] in keys], "preview for listening, not for the app", "mix", {"cues": log}); rows.append(picture(x.mean(1), "preview " + tone, marks=(BED_S,)))
    grid("Sheet_Previews.png", rows, 1)
    with open(os.path.join(OUT, "manifest.json"), "w") as f:
        json.dump(dict(agent="sound-designer", delivered=CHECKED, format="48 kHz, 16-bit WAV", listened_to_by_anyone=False, files=files, left_out=LEFT_OUT, previews=["Sheet_Beds.png", "Sheet_Bed_Joins.png", "Sheet_Calls.png", "Sheet_Steps_Sand.png", "Sheet_Steps_Gravel.png", "Sheet_Previews.png"]), f, indent=2)
    shutil.rmtree(TMP)
