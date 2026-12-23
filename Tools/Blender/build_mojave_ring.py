"""Pre-rendered distance ring for the Mojave world (everything from 120 m outwards, transparent sky).

  blender -b --python-exit-code 1 --python Tools/Blender/build_mojave_ring.py -- --tone midday [--width 8192] [--stage all]
  Writes T_Ring_<Tone>_{L,R}.png to Art/Incoming/blender-environment/ring; copy them to Assets/Perfume/Textures/Mojave.
  20 to 40 minutes per tone (sunset longest). Change a sun here when it changes in the profile; compose again when a sky picture changes.
  stages: terrain (cached height field), render (slices, resumable), compose (PNGs and preview, a minute), selftest (mapping)
  Render keeps white sunlight, white sky light and the distance apart; compose gives them their colours and adds the haze.

Blender x = Unity x, Blender y = Unity z, Blender z = Unity y. Nothing is exported as a mesh, so this is not the FBX mapping.
Picture: x linear in yaw (-180..180, clockwise from above), y linear in elevation (-3..+18 degrees).
"""
import argparse, math, os, struct, sys, time, zlib
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Art")
SKIES = ROOT + "/../Assets/Perfume/Textures/Sky/T_Sky_Mojave_%s.png"
WORK = ROOT + "/Work/blender-environment/ring"
OUT = ROOT + "/Incoming/blender-environment/ring"
EL0, EL1, EYE, HALF = -3.0, 18.0, 1.6, 6800.0
NSLICE, PAD = 32, 16
SUN_SCALE = math.pi   # a Blender sun of strength pi lights a white surface to 1, like Unity

TONES = {
    # For the render: yaw/pitch of the sun, warm = colour and share of warm rock on slopes facing a low sun, plant = factor on
    # plant colour (low sun hits plants square on), fill = yaw/pitch of a second light (see fill_i).
    # For compose, colours linear unless written as hex: sun and shade = colour of the light on sunny and on shaded slopes, _i its strength.
    # rock = factor on the sunny slopes of the far ranges (at midday only where the rock is blue-grey, not on the red hills).
    # front = factor on slopes opposite the sun, where the sky has their colour and the ridge line would get lost.
    # fill_i = colour and strength of some more warm light on the left-facing slopes ahead at sunset, which the real sun does not
    # reach (agreed on 23 Dec 2026); in one colour, so the blue-grey rock does not turn green. far = brightness of the ranges.
    # Haze: from start (m) on, 63 % of most after km more; its colour is the sky's own just above the ridges in the same direction,
    # times air. low = a thin layer over the plain. plain = factor on the plain in front, so it joins the near ground. roll = (start, range) of the soft limit.
    "midday": dict(yaw=242.0, pitch=42.9, warm=None, plant=(1, 1, 1),
                   sun=(1.0, 0.96, 0.88), sun_i=1.6, shade=(0.50, 0.62, 0.84), shade_i=0.62, rock=(1.7, 1.32, 0.86), front=1, far=1,
                   start=1200, km=9.0, most=0.5, air=0.55, low=0.10, plain=(0.93, 0.90, 0.89), roll=None),
    "dawn": dict(yaw=122.0, pitch=10.0, warm=("#9A7767", 0.75), plant=(0.70, 0.66, 0.70),
                 sun=(1.0, 0.81, 0.57), sun_i=0.62, shade=(0.58, 0.73, 1.30), shade_i=0.86, rock=(1.20, 1.02, 0.35), front=1, far=0.87,
                 start=1200, km=8.0, most=0.5, air=0.55, low=0.12, plain=(2.12, 1.88, 1.48), roll=(0.45, 0.3)),
    "sunset": dict(yaw=-70.0, pitch=8.5, warm=("#8E5F50", 0.85), plant=(0.58, 0.46, 0.42), fill=(-125, 16), fill_i=("#E8742A", 1.6),
                   sun=(1.0, 0.74, 0.36), sun_i=4.4, shade=(0.96, 0.52, 0.58), shade_i=0.9, rock=(1.08, 1.02, 0.30), front=0.20, far=1,
                   start=1500, km=10.0, most=0.32, air=0.45, low=0.08, plain=(0.71, 0.77, 0.78), roll=(0.24, 0.24)),
}
LUM = np.array([0.2126, 0.7152, 0.0722], np.float32)

# Ranges as ridge lines: (yaw, distance, elevation of the crest in degrees), half width, apron height, apron length, rock kind
RANGES = [
    dict(k=0, w=1650, ah=95, al=1600, p=[(-38, 4200, 3.8), (-28, 3850, 5.8), (-20, 3550, 8.4), (-14, 3400, 10.4), (-9, 3450, 9.3),
        (-5, 3450, 9.2), (-1.5, 3300, 11.6), (2.5, 3300, 12.0), (7, 3450, 10.0), (13, 3650, 7.8), (21, 3950, 6.2), (31, 4400, 4.8)]),
    dict(k=0, w=480, ah=48, al=1000, p=[(-13, 2250, 2.6), (-6, 2050, 3.7), (3, 2100, 3.2), (12, 2300, 3.0)]),
    dict(k=2, w=620, ah=46, al=950, p=[(27, 2000, 2.4), (37, 1700, 5.6), (46, 1620, 6.2), (56, 1750, 4.6),
                                        (67, 1800, 5.0), (79, 2050, 3.9), (92, 2400, 2.8)]),
    dict(k=2, w=580, ah=46, al=950, p=[(-88, 2200, 2.6), (-74, 1750, 4.8), (-64, 1620, 5.6), (-54, 1800, 3.8),
                                        (-45, 2100, 2.4)]),
    dict(k=1, w=560, ah=50, al=1300, p=[(110, 2900, 2.3), (122, 2600, 3.6), (133, 2500, 4.2), (145, 2600, 3.3), (157, 2850, 2.5)]),
    dict(k=2, w=520, ah=44, al=950, p=[(163, 2000, 2.3), (171, 1800, 3.7), (179, 1720, 4.3), (188, 1850, 3.4), (197, 2100, 2.4)]),
    dict(k=1, w=560, ah=50, al=1300, p=[(203, 2800, 2.5), (214, 2500, 3.9), (226, 2450, 3.4), (238, 2550, 4.0), (250, 2800, 2.5)]),
    # behind the visitor: a second broad massif, lower than the one ahead
    dict(k=0, w=1450, ah=95, al=1500, p=[(124, 4500, 4.2), (135, 4150, 5.8), (145, 3900, 7.3), (153, 3850, 6.9), (162, 3900, 7.4), (170, 3750, 8.7),
        (176, 3750, 8.3), (185, 3900, 7.0), (195, 3950, 7.7), (205, 4100, 6.4), (216, 4350, 5.4), (228, 4600, 4.4)]),
    dict(k=0, w=1250, ah=110, al=1700, outer=True, p=None),
]
CONE = (-31.6, 1400.0, 5.1)   # the bearing of Unity (-400, 650), pushed back and scaled up by the same factor


def lin(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def log(*a):
    print("[ring %6.1fs]" % (time.time() - T0), *a, flush=True)


# ---------- noise ----------
_rng = np.random.default_rng(7)
_P = _rng.permutation(256).astype(np.uint8)
_ANG = np.arange(256) * (2 * np.pi / 256)
_GX, _GY = np.cos(_ANG).astype(np.float32), np.sin(_ANG).astype(np.float32)


def perlin(x, y, seed=0):
    x = np.asarray(x, np.float32) + seed * 17.31
    y = np.asarray(y, np.float32) - seed * 9.77
    xi, yi = np.floor(x).astype(np.int32), np.floor(y).astype(np.int32)
    fx, fy = x - xi, y - yi
    u = fx * fx * fx * (fx * (fx * 6 - 15) + 10)
    v = fy * fy * fy * (fy * (fy * 6 - 15) + 10)

    def g(ix, iy, dx, dy):
        h = _P[(_P[ix & 255].astype(np.int32) + iy + seed * 31) & 255]
        return _GX[h] * dx + _GY[h] * dy
    a = g(xi, yi, fx, fy); b = g(xi + 1, yi, fx - 1, fy)
    c = g(xi, yi + 1, fx, fy - 1); d = g(xi + 1, yi + 1, fx - 1, fy - 1)
    a += u * (b - a); c += u * (d - c)
    return (a + v * (c - a)) * 1.5


def fbm(x, y, o=4, seed=0):
    s, a = 0, 1.0
    for i in range(o):
        s = s + a * perlin(x * 2.03 ** i, y * 2.03 ** i, seed + i); a *= 0.5
    return s


def ridged(x, y, o=5, seed=0):
    s, a, w, n = 0, 1.0, 1.0, 0
    for i in range(o):
        r = (1 - np.abs(perlin(x * 2.07 ** i, y * 2.07 ** i, seed + i))) ** 2 * w
        w = np.clip(r * 1.6, 0, 1); s = s + a * r; n += a; a *= 0.5
    return s / n


# ---------- terrain ----------
def polar(yaw, r):
    a = math.radians(yaw)
    return r * math.sin(a), r * math.cos(a)


def outer_crest():
    """Crest of the outer range: uneven spacing, long swells with small steps, no repeated peaks."""
    rng = np.random.default_rng(3); a, p = 33.0, []
    while a < 323:
        u = np.array([a]); e = 4.9 + 1.5 * float(fbm(u / 47, u * 0, 2, 151)[0]) + 0.35 * float(fbm(u / 11, u * 0, 2, 152)[0])
        p.append((a, 5350 + 420 * float(fbm(u / 23, u * 0, 2, 153)[0]), min(max(e, 3.7), 6.3))); a += rng.uniform(4.5, 9.5)
    return p


def envelope(x, y):
    """Uneroded land: composed ridge lines with noise. Returns height, weights of rock kinds 1 and 2, cone weight."""
    wx = x + 170 * fbm(x / 1100, y / 1100, 3, 11) + 45 * fbm(x / 260, y / 260, 2, 21)
    wy = y + 170 * fbm(x / 1100, y / 1100, 3, 12) + 45 * fbm(x / 260, y / 260, 2, 22)
    rid = 0.40 + 0.92 * ridged(x / 900 + 0.25 * fbm(x / 700, y / 700, 2, 33), y / 900, 5, 31)
    calm = 0.86 + 0.24 * ridged(x / 1400, y / 1400, 4, 35)
    mount = np.zeros_like(x); apron = np.zeros_like(x)
    kinds = [np.zeros_like(x) for _ in range(3)]
    for R in RANGES:
        outer = R.get("outer", False); P = outer_crest() if outer else R["p"]
        pts = [(*polar(a, r), r * math.tan(math.radians(e))) for a, r, e in P]
        m = np.zeros_like(x); dmin = np.full_like(x, 1e9)
        for (x0, y0, h0), (x1, y1, h1) in zip(pts[:-1], pts[1:]):
            dx, dy = x1 - x0, y1 - y0
            t = np.clip(((wx - x0) * dx + (wy - y0) * dy) / (dx * dx + dy * dy), 0, 1)
            d = np.hypot(wx - x0 - t * dx, wy - y0 - t * dy); d = np.sqrt(d * d + (0.12 * R["w"]) ** 2) - 0.12 * R["w"]
            t = t * t * (3 - 2 * t)
            m = np.maximum(m, np.maximum(h0 + t * (h1 - h0) - R["ah"], 5) * np.clip(1 - d / R["w"], 0, 1) ** 1.5)
            dmin = np.minimum(dmin, d)
        srng = np.random.default_rng(int(R["w"] + pts[0][0]) % 9973)
        for (a, r0, e), (px, py, ph) in zip(P, pts):      # side spurs running down towards the viewer
            for sgn in (-1, 1):
                ln = R["w"] * srng.uniform(0.6, 0.85); off = sgn * srng.uniform(0.25, 0.7)
                ux, uy = -px / r0, -py / r0; vx, vy = ux * math.cos(off) - uy * math.sin(off), ux * math.sin(off) + uy * math.cos(off)
                ax, ay = wx - px, wy - py; t = np.clip((ax * vx + ay * vy) / ln, 0, 1)
                q = np.hypot(ax - t * ln * vx, ay - t * ln * vy) / (R["w"] * (0.26 + 0.14 * t))
                m = np.maximum(m, max(ph - R["ah"], 5) * ((0.74 if outer else 0.90) - 0.74 * t) * np.clip(1.12 - np.sqrt(q * q + 0.0144), 0, 1) ** 1.2)
        apron = np.maximum(apron, R["ah"] * np.clip(1 - np.maximum(dmin - R["w"], 0) / R["al"], 0, 1) ** 1.7)
        kinds[R["k"]] = np.maximum(kinds[R["k"]], m)
        mount = np.maximum(mount, m * (calm if outer else rid))
    r = np.hypot(x, y)
    base = 0.0155 * (np.sqrt(np.maximum(r - 280, 0) ** 2 + 150 ** 2) - 150) + ss(180, 900, r) * 2.2 * fbm(x / 420, y / 420, 4, 41)
    h = base + ss(260, 900, r) * apron + mount
    cx, cy = polar(CONE[0], CONE[1]); H = 0.74 * CONE[1] * math.tan(math.radians(CONE[2]))   # it stands on the fan, which adds the rest
    d = np.hypot(x - cx, y - cy) * (1 + 0.04 * fbm(x / 120, y / 120, 4, 51))
    cone = np.minimum(H * 1.06 - 0.52 * np.maximum(d - 46, 0) + 5e-4 * np.clip(d - 120, 0, 200) ** 2, H * 0.80 + d * 0.42)
    cone = np.maximum(cone - 4, 14 * np.clip(1 - d / 520, 0, 1) ** 1.6)
    h = h + np.maximum(cone, 0)
    tot = kinds[0] + kinds[1] + kinds[2] + 1e-3
    return h, kinds[1] / tot, kinds[2] / tot, ss(330, 230, d), ss(12, 60, mount)


DIRS = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)]


def erode(h, A, cell, iters, K, hard, talus=0.85, diff=0.02):
    """Stream-power erosion with drainage area relaxed along the flow, plus creep and slope failure."""
    for it in range(iters):
        sw = np.zeros_like(h); sm = np.zeros_like(h)
        for dy, dx in DIRS:
            s = np.maximum(h - np.roll(h, (-dy, -dx), (0, 1)), 0) / (cell * math.hypot(dx, dy))
            np.maximum(sm, s, out=sm); s *= s; sw += s
        R = A / np.maximum(sw, 1e-9); An = np.full_like(h, cell * cell)
        for dy, dx in DIRS:
            s = np.maximum(h - np.roll(h, (-dy, -dx), (0, 1)), 0) / (cell * math.hypot(dx, dy))
            s *= s; s *= R
            An += np.roll(s, (dy, dx), (0, 1))
        A = An
        dh = np.minimum(K * hard * np.maximum(np.sqrt(A) - 34, 0) * sm, 0.4 * sm * cell)
        lap = (np.roll(h, 1, 0) + np.roll(h, -1, 0) + np.roll(h, 1, 1) + np.roll(h, -1, 1)) * 0.25 - h
        h = h - dh + lap * np.where(sm > talus, 0.35, diff)
    return h, A


def up2(a):
    b = np.empty((a.shape[0] * 2, a.shape[1] * 2), np.float32)
    n = np.roll(a, 1, 0); s = np.roll(a, -1, 0)
    for j, o in ((0, n), (1, s)):
        r = 0.75 * a + 0.25 * o
        b[j::2, 0::2] = 0.75 * r + 0.25 * np.roll(r, 1, 1)
        b[j::2, 1::2] = 0.75 * r + 0.25 * np.roll(r, -1, 1)
    return b


def grid(n):
    c = ((np.arange(n) + 0.5) / n * 2 - 1).astype(np.float32) * HALF
    return np.meshgrid(c, c)


def terrain():
    n = 1024
    x, y = grid(n)
    h, k1, k2, co, mo = envelope(x, y)
    np.save(WORK + "/cache/kinds.npy", np.stack([k1, k2, co, mo]).astype(np.float16))
    A = np.full_like(h, (2 * HALF / n) ** 2)
    log("envelope", h.max())
    for lev, (it, K, amp, sc, diff) in enumerate([(250, 1.7e-3, 60, 380, 0.025), (50, 1.0e-3, 14, 95, 0.05), (4, 0.0, 6, 34, 0.08)]):
        if lev:
            h, A, n = up2(h), up2(A), n * 2
            x, y = grid(n)
        r = np.hypot(x, y)
        gy, gx = np.gradient(h, 2 * HALF / n)
        rough = ss(0.18, 0.42, np.hypot(gx, gy)); del gx, gy
        cxy = polar(CONE[0], CONE[1]); nocone = ss(200, 460, np.hypot(x - cxy[0], y - cxy[1])); rough0 = rough; rough = rough * (0.10 + 0.90 * nocone)
        for j in range(0, n, 256):   # in strips, to keep memory low
            q = slice(j, j + 256)
            h[q] += rough[q] * amp * fbm(x[q] / sc, y[q] / sc, 3, 61 + lev)
        hard = (0.05 + 0.95 * rough0) * ss(200, 500, r) * (0.3 + 0.7 * nocone)
        del x, y, r, rough, rough0, nocone
        hard = hard.astype(np.float32); hn, An = np.empty_like(h), np.empty_like(A)
        for j in range(0, n, 1024):   # bands with a halo wider than the flow travels per level, to keep memory low
            o = 96 if n > 1024 else 0; j0, j1 = max(j - o, 0), min(j + 1024 + o, n); q = slice(j0, j1)
            hb, Ab = erode(h[q], A[q], 2 * HALF / n, it, K, hard[q], diff=diff); hn[j:j + 1024] = hb[j - j0:j - j0 + 1024]; An[j:j + 1024] = Ab[j - j0:j - j0 + 1024]
        h, A = hn, An; del hn, An, hard
        log("eroded level", n, "max", float(h.max()))
    np.save(WORK + "/cache/h.npy", h.astype(np.float32))
    np.save(WORK + "/cache/flow.npy", np.log10(A).astype(np.float16))


class Land:
    def __init__(self):
        self.h = np.load(WORK + "/cache/h.npy", mmap_mode="r")
        self.f = np.load(WORK + "/cache/flow.npy", mmap_mode="r")
        self.k = np.load(WORK + "/cache/kinds.npy").astype(np.float32)

    @staticmethod
    def sample(a, x, y):
        n = a.shape[0]
        u = np.clip((x / HALF + 1) * 0.5 * n - 0.5, 0, n - 1.001); v = np.clip((y / HALF + 1) * 0.5 * n - 0.5, 0, n - 1.001)
        i, j = u.astype(np.int32), v.astype(np.int32); fu, fv = (u - i).astype(np.float32), (v - j).astype(np.float32)
        g = lambda jj, ii: a[jj, ii].astype(np.float32)
        return (g(j, i) * (1 - fu) + g(j, i + 1) * fu) * (1 - fv) + (g(j + 1, i) * (1 - fu) + g(j + 1, i + 1) * fu) * fv

    def height(self, x, y):
        return self.sample(self.h, x, y) * ss(130, 320, np.hypot(x, y))

    def slope(self, x, y, e=5.0):
        gx = (self.height(x + e, y) - self.height(x - e, y)) / (2 * e)
        gy = (self.height(x, y + e) - self.height(x, y - e)) / (2 * e)
        return np.hypot(gx, gy), gx, gy


WASH = np.array([(-1, 50), (-4, 74), (5, 130), (0, 260), (12, 420), (-25, 640), (10, 900), (70, 1250), (40, 1650)], np.float32)


def wash_dist(x, y):
    x = x + ss(120, 420, y) * (30 * perlin(y / 210, 0 * y, 141) + 9 * perlin(y / 60, 0 * y, 142))   # meanders
    d = np.full(np.shape(x), 1e9, np.float32)
    for (x0, y0), (x1, y1) in zip(WASH[:-1], WASH[1:]):
        t = np.clip(((x - x0) * (x1 - x0) + (y - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1)
        d = np.minimum(d, np.hypot(x - x0 - t * (x1 - x0), y - y0 - t * (y1 - y0)))
    return d


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def land_colour(L, tone, x, y, z, s, flow, r):
    k1, k2, co, mo = (L.sample(L.k[i], x, y) for i in range(4))
    n1, n2, n3 = fbm(x / 230, y / 230, 4, 71), fbm(x / 28, y / 28, 3, 81), fbm(x / 7, y / 7, 2, 91)
    c = np.broadcast_to(lin("#B2926C"), x.shape + (3,)).astype(np.float32)      # the app's sand (#BC9D7B on screen)
    away = ss(500, 1900, r)
    c = mix(c, lin("#B7A287"), 0.8 * away)                                       # paler towards the fans
    c = mix(c, lin("#C2AF93"), 0.45 * ss(0.1, 0.9, n1 + 0.4 * n2) * away)
    c = mix(c, lin("#94795F"), 0.40 * ss(0.1, 0.9, -n1 + 0.35 * n2) * ss(300, 900, r))
    c = mix(c, lin("#C4B296"), 0.5 * ss(3.9, 5.2, flow + 0.25 * n2) * away)
    wd = wash_dist(x, y)
    c = mix(c, lin("#C2AC8E"), 0.4 * ss(1, 0, wd / (3 + r * 0.006) + 0.35 * n2) * ss(1500, 700, r))
    c = mix(c, lin("#8E7B67"), 0.6 * ss(1200, 2300, r))                          # no pale sand at the foot of the ranges
    k0 = np.clip(1 - k1 - k2, 0, 1)
    rock = mix(np.broadcast_to(lin("#595D69"), c.shape), lin("#745D4C"), k1)
    rock = mix(rock, lin("#67473A"), k2)
    strata = np.sin(z / 13 + 2.2 * n1 + 0.8 * n2) * 0.5 + 0.5
    rock = mix(rock, mix(np.broadcast_to(lin("#4C3A38"), c.shape), lin("#3C4350"), k0), (0.45 - 0.10 * k0) * ss(0.45, 0.95, strata) * ss(0.25, 0.6, s))
    rock = mix(rock, lin("#A5826A"), 0.40 * ss(0.1, 0.8, n1 - 0.3 * n2) * (1 - k0))
    rock = mix(rock, lin("#737B8C"), 0.45 * ss(0.1, 0.8, n1 - 0.3 * n2) * k0)
    rock = mix(rock, mix(np.broadcast_to(lin("#AC8F78"), c.shape), lin("#848A97"), k0), 0.30 * ss(4.2, 5.4, flow + 0.3 * n2) * ss(0.75, 0.35, s))
    # larger forms read clearer: slopes towards the sun lighter, away from it and in hollows darker
    e = 40.0; hc = [L.height(x + e, y), L.height(x - e, y), L.height(x, y + e), L.height(x, y - e)]; a = math.radians(tone["yaw"])
    side = np.clip(-((hc[0] - hc[1]) * math.sin(a) + (hc[2] - hc[3]) * math.cos(a)) / (2 * e) / 0.45, -1, 1)
    hollow = np.clip((sum(hc) / 4 - L.height(x, y)) / 8, -1, 1)
    if tone["warm"]:
        rock = mix(rock, lin(tone["warm"][0]), tone["warm"][1] * k0 * ss(-0.35, 0.55, side))
    rock = rock * (1 + 0.42 * side - 0.34 * hollow)[..., None]
    c = mix(c, rock, np.maximum(ss(0.12, 0.28 - 0.05 * k2, s + 0.04 * n2) * ss(0.0, 0.3, mo), 0.85 * mo))
    top = ss(0.55, 0.95, z / (CONE[1] * math.tan(math.radians(CONE[2]))) + 0.12 * n2)
    c = mix(c, mix(np.broadcast_to(lin("#54413A"), c.shape), lin("#6E493C"), top), co * 0.85)
    far = ss(1800, 4200, r) * ss(0.75, 0.2, s)
    c = mix(c, lin("#77704F"), (0.30 * far * (1 - 0.6 * k0) * ss(-0.5, 0.5, n2 + n3)).astype(np.float32))        # shrubs too far to instance
    return np.clip(c * (1 + (0.16 * n3 + 0.10 * n2) * (0.15 + 0.85 * ss(400, 1500, r)))[..., None], 0.005, 0.95)


# ---------- plants ----------
def shrub_mesh(rng, kind, ntri):
    """Unit-width shrub as loose leaf triangles, with normals pointing out of the crown."""
    if kind == "grass":
        a = rng.uniform(0, 2 * np.pi, ntri); lean = rng.uniform(0, 0.75, ntri); ln = rng.uniform(0.45, 0.95, ntri)
        base = np.stack([np.cos(a), np.sin(a), 0 * a], 1) * rng.uniform(0, 0.16, ntri)[:, None]
        tip = base + np.stack([np.cos(a) * np.sin(lean), np.sin(a) * np.sin(lean), np.cos(lean)], 1) * ln[:, None]
        w = (0.035 if ntri > 150 else 0.1)
        side = np.stack([-np.sin(a), np.cos(a), 0 * a], 1) * w
        v = np.stack([base - side, base + side, tip], 1)
        nrm = np.stack([np.cos(a) * 0.5, np.sin(a) * 0.5, 0 * a + 0.8], 1)
        return v.reshape(-1, 3), np.repeat(nrm, 3, 0)
    tips, hgt, sig, leaf = {"creosote": (34, 0.95, 0.10, 0.055), "mound": (60, 0.52, 0.085, 0.05), "airy": (22, 0.75, 0.12, 0.05)}[kind]
    leaf *= math.sqrt(700 / ntri)
    a = rng.uniform(0, 2 * np.pi, tips); q = np.sqrt(rng.uniform(0, 1, tips))
    top = np.sqrt(np.maximum(1 - 0.8 * q * q, 0)) * rng.uniform(0.6, 1.0, tips)
    T = np.stack([np.cos(a) * q * 0.5, np.sin(a) * q * 0.5, top * hgt], 1)
    nst = tips if ntri > 150 else 0
    i = rng.integers(0, tips, ntri - nst)
    c = T[i] * rng.uniform(0.62 if kind != "mound" else 0.5, 1.0, len(i))[:, None] + rng.normal(0, sig, (len(i), 3)) * [1, 1, 0.8]
    c[:, 2] = np.abs(c[:, 2]) + 0.02
    d1, d2 = rng.normal(0, 1, (2, len(i), 3)); d1 /= np.linalg.norm(d1, axis=1)[:, None]; d2 /= np.linalg.norm(d2, axis=1)[:, None]
    v = np.stack([c - d1 * leaf, c + d1 * leaf, c + d2 * leaf * 1.5], 1)
    out = c * [1.6, 1.6, 1.0]; out /= np.linalg.norm(out, axis=1)[:, None] + 1e-6
    nrm = out + rng.normal(0, 0.28, out.shape)
    if nst:
        side = np.stack([-np.sin(a), np.cos(a), 0 * a], 1) * 0.012
        v = np.concatenate([v, np.stack([0 * T - side, 0 * T + side, T], 1)])
        nrm = np.concatenate([nrm, T + [0, 0, 0.3]])
    return v.reshape(-1, 3), np.repeat(nrm, 3, 0)


def joshua_mesh(rng):
    """Joshua tree about 1 unit high: (bark triangles, leaf triangles)."""
    bark, balls = [], []

    def tube(p, q, r0, r1):
        d = q - p; d = d / np.linalg.norm(d); u = np.cross(d, [0.3, 0.9, 0.2]); u /= np.linalg.norm(u); w = np.cross(d, u)
        a = np.arange(6) * np.pi / 3; ring = np.cos(a)[:, None] * u + np.sin(a)[:, None] * w
        A, B = p + ring * r0, q + ring * r1
        for i in range(6):
            j = (i + 1) % 6; bark.extend([A[i], A[j], B[j], A[i], B[j], B[i]])

    def grow(p, d, ln, r, lev):
        q = p + d * ln; tube(p, q, r, r * 0.8)
        if lev == 0:
            balls.append((q, d)); return
        for i in range(rng.integers(2, 4)):
            a = rng.uniform(0, 2 * np.pi)
            nd = d * 0.75 + np.array([np.cos(a), np.sin(a), 0.35]) * rng.uniform(0.75, 1.15); nd /= np.linalg.norm(nd)
            grow(q, nd, ln * rng.uniform(0.5, 0.75), r * 0.75, lev - 1 if rng.random() > 0.2 else 0)
    grow(np.zeros(3), np.array([rng.normal(0, 0.06), rng.normal(0, 0.06), 1.0]), rng.uniform(0.27, 0.36), 0.036, 2)
    lv, ln = [], []
    for c, d in balls:
        m = 90; e = rng.normal(0, 1, (m, 3)) + d * 0.7; e /= np.linalg.norm(e, axis=1)[:, None]
        s = np.cross(e, rng.normal(0, 1, (m, 3))); s /= np.linalg.norm(s, axis=1)[:, None]
        R = 0.10 * rng.uniform(0.75, 1.1, m)[:, None]
        g = np.cross(s, e); turn = np.where(g[:, 2:] < 0, -1, 1); g *= turn; s = s * turn
        lv.append(np.stack([c + e * R * 0.2, c + e * R + s * 0.028, c + e * R - s * 0.028], 1).reshape(-1, 3)); ln.append(np.repeat(0.7 * g + 0.4 * e, 3, 0))
    return np.array(bark), np.concatenate(lv), np.concatenate(ln)


# kind, detail triangles, colour, second colour
PLANTS = [("creosote", "#C3BD8E", "#D5D0B4"), ("creosote", "#D2CDB2", "#C3C1A2"), ("mound", "#DCD8CE", "#C8C8B2"),
          ("mound", "#BFC2A6", "#E0DCD0"), ("airy", "#DCD0AE", "#EAD3A0"), ("airy", "#DCC088", "#C6B88E"),
          ("grass", "#F0DAA6", "#E2C890"), ("grass", "#EAD6A8", "#D9C69A")]


def scatter(L, a0, a1):
    """All plants with yaw in a0..a1 (degrees). Built per whole degree with its own seed, so slices agree with each other."""
    rows = []
    for deg in range(math.floor(a0), math.ceil(a1)):
        rng = np.random.default_rng(1000 + (deg % 360))
        for rmin, rmax, per, layer in ((114, 1500, 15, 0), (1500, 3500, 34, 0), (114, 1200, 4.2, 1), (150, 1700, 0, 2), (115, 340, 62, 3)):   # small cover, far cover, undergrowth, Joshua trees, larger shrubs
            area = math.radians(1) * 0.5 * (rmax ** 2 - rmin ** 2)
            n = rng.poisson(area / per) if per else rng.poisson(1.5)
            r = np.sqrt(rng.uniform(rmin ** 2, rmax ** 2, n)) if per else rng.uniform(rmin, rmax, n)
            yaw = deg + rng.uniform(0, 1, n)
            u, v, w, rot = rng.uniform(0, 1, (4, n)); sz = np.clip(rng.lognormal(0, 0.28, n), 0.55, 1.45)
            x, y = r * np.sin(np.radians(yaw)), r * np.cos(np.radians(yaw))
            if n == 0:
                continue
            s = L.slope(x, y)[0]; fl = L.sample(L.f, x, y); wd = wash_dist(x, y)
            patch = fbm(x / 60, y / 60, 3, 101); big = fbm(x / 300, y / 300, 2, 111)
            c = (yaw + 180) % 360 - 180; back = ss(95, 125, np.abs(c))      # the plain behind the visitor keeps its cover longer
            thin = (1 - 0.8 * ss(500, 2100, r)) * (1 - back) + (1 - 0.6 * ss(700, 2600, r)) * back
            dens = (0.14 + 0.86 * ss(-0.45, 0.6, patch + 0.5 * big)) * (1 - 0.82 * ss(0.16, 0.5, s)) * thin + 0.25 * ss(3.8, 4.8, fl) * (s < 0.3)
            dens = dens * (0.25 + 0.75 * ss(1.5, 5.0, wd))
            if layer == 2:
                dens = dens * np.where(np.abs(c) < 15, 0.18, 1) * (s < 0.15)
            if layer == 3:
                dens = (0.35 + 0.65 * dens) * (0.55 + 0.45 * back) * ss(345, 200, r)
            ok = u < dens
            if layer == 0:
                p = np.where(big + 0.5 * v > 0.2, np.where(w < 0.5, 0, 1), np.where(w < 0.35, 0, np.where(w < 0.55, 1, np.where(w < 0.75, 3, np.where(w < 0.88, 4, 5)))))
                scale = np.where(p <= 1, 1.2, 1.1) * sz * (1 + 0.45 * ss(400, 900, r))
            elif layer == 1:
                p = np.select([w < 0.28, w < 0.48, w < 0.6, w < 0.7, w < 0.88], [2, 3, 4, 5, 6], 7); scale = np.where(p >= 6, 0.7, 0.95) * sz
            elif layer == 3:
                p = np.select([w < 0.18, w < 0.36, w < 0.46, w < 0.58, w < 0.66, w < 0.76, w < 0.88], [0, 1, 2, 3, 4, 5, 6], 7)
                scale = np.where(p <= 1, 2.0, np.where(p >= 6, 1.35, 1.75)) * np.clip(sz, 0.75, 1.3)
            else:
                p = 16 + (w * 3).astype(int); scale = 5.2 * np.clip(sz, 0.75, 1.3)
            p = np.where((p < 16) & (r > 380), p + 8, p)
            rows.append(np.stack([x, y, p, scale, rot * 6.283, np.where(p < 16, 0.5 + 0.25 * v + (0.12 if layer == 3 else 0), 0.9 + 0.2 * v)], 1)[ok])
    q = np.concatenate(rows)
    return q, L.height(q[:, 0], q[:, 1])


# ---------- Blender ----------
def tri_object(bpy, name, v, nrm, mats, matidx=None):
    me = bpy.data.meshes.new(name); n = len(v) // 3
    me.from_pydata(v.tolist(), [], np.arange(len(v)).reshape(-1, 3).tolist())
    for m in mats:
        me.materials.append(m)
    if matidx is not None:
        me.polygons.foreach_set("material_index", matidx)
    me.polygons.foreach_set("use_smooth", np.ones(n, bool))
    nrm = nrm / (np.linalg.norm(nrm, axis=1)[:, None] + 1e-6)
    me.normals_split_custom_set(nrm.tolist())
    return bpy.data.objects.new(name, me)


def lit(mat, colour, bump=False, translucent=0.0):
    """Diffuse; the haze comes in compose, from the distance."""
    nt = mat.node_tree; nt.nodes.clear(); N, K = nt.nodes.new, nt.links.new
    d = N("ShaderNodeBsdfDiffuse"); out = N("ShaderNodeOutputMaterial"); K(colour(nt), d.inputs[0])
    surf = d.outputs[0]
    if bump:
        g = N("ShaderNodeNewGeometry"); no = N("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 0.16
        no.inputs["Detail"].default_value = 4; no.inputs["Roughness"].default_value = 0.65
        b = N("ShaderNodeBump"); b.inputs["Distance"].default_value = 3.0; b.inputs["Strength"].default_value = 0.55
        K(g.outputs["Position"], no.inputs["Vector"]); K(no.outputs[0], b.inputs["Height"]); K(b.outputs[0], d.inputs["Normal"])
        cd, mr = N("ShaderNodeCameraData"), N("ShaderNodeMapRange")      # no bump on the near plain, it turns into bands there
        mr.inputs["From Min"].default_value, mr.inputs["From Max"].default_value, mr.inputs["To Max"].default_value = 800, 2200, 0.55
        K(cd.outputs["View Distance"], mr.inputs["Value"]); K(mr.outputs[0], b.inputs["Strength"])
    if translucent:
        t = N("ShaderNodeBsdfTranslucent"); K(d.inputs[0].links[0].from_socket, t.inputs[0])
        m = N("ShaderNodeMixShader"); m.inputs[0].default_value = translucent; K(surf, m.inputs[1]); K(t.outputs[0], m.inputs[2]); surf = m.outputs[0]
    K(surf, out.inputs[0])
    return mat


PLANT_GAIN = [np.ones(3)]


def plant_colour(c1, c2):
    def f(nt):
        N, K = nt.nodes.new, nt.links.new
        oi = N("ShaderNodeObjectInfo"); r = N("ShaderNodeValToRGB")
        r.color_ramp.elements[0].color = (*lin(c1) * 0.95 * PLANT_GAIN[0], 1); r.color_ramp.elements[1].color = (*np.minimum(lin(c2) * 1.15 * PLANT_GAIN[0], 1), 1)
        K(oi.outputs["Random"], r.inputs[0]); return r.outputs[0]
    return f


def attr_colour(nt):
    a = nt.nodes.new("ShaderNodeAttribute"); a.attribute_name = "Col"; return a.outputs[0]


def new_mat(bpy, name):
    m = bpy.data.materials.new(name)
    if m.node_tree is None:
        m.use_nodes = True
    return m


def point(light, yaw, pitch):
    from mathutils import Vector
    a, p = math.radians(yaw), math.radians(pitch)
    light.rotation_euler = Vector((math.sin(a) * math.cos(p), math.cos(a) * math.cos(p), math.sin(p))).to_track_quat("Z", "Y").to_euler()


def setup(bpy, tone, width, spp):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; cy = sc.cycles
    cy.device = "CPU"; cy.samples = spp; cy.use_adaptive_sampling = True; cy.adaptive_threshold = 0.02
    cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.denoising_input_passes = "RGB_ALBEDO_NORMAL"
    cy.max_bounces = 2; cy.diffuse_bounces = 1; cy.transmission_bounces = 1; cy.transparent_max_bounces = 2
    cy.caustics_reflective = cy.caustics_refractive = False; cy.pixel_filter_type = "BLACKMAN_HARRIS"; cy.filter_width = 1.3
    sc.render.threads_mode = "FIXED"; sc.render.threads = 4      # less memory while Cycles builds its scene
    sc.render.film_transparent = True; sc.render.use_persistent_data = False
    sc.view_settings.view_transform = "Standard"
    sc.render.image_settings.file_format = "OPEN_EXR"; sc.render.image_settings.color_mode = "RGBA"; sc.render.image_settings.color_depth = "16"
    sc.render.resolution_y = width // 8; sc.render.resolution_percentage = 100
    w = bpy.data.worlds.new("W"); sc.world = w
    if w.node_tree is None:
        w.use_nodes = True
    w.node_tree.nodes.clear(); bg = w.node_tree.nodes.new("ShaderNodeBackground"); wo = w.node_tree.nodes.new("ShaderNodeOutputWorld")
    bg.name = "Sky"; bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = 1; w.node_tree.links.new(bg.outputs[0], wo.inputs[0])
    ld = bpy.data.lights.new("Sun", "SUN"); ld.energy = SUN_SCALE; ld.color = (1, 1, 1); ld.angle = math.radians(0.6)
    lo = bpy.data.objects.new("Sun", ld); sc.collection.objects.link(lo)
    point(lo, tone["yaw"], tone["pitch"])
    cd = bpy.data.cameras.new("Cam"); cd.type = "PANO"; cd.clip_end = 20000; cd.clip_start = 0.1
    co = bpy.data.objects.new("Cam", cd); sc.collection.objects.link(co); sc.camera = co; co.location = (0, 0, EYE)
    return sc, co


def aim(sc, co, width, i):
    """Camera for slice i, with PAD extra pixels on both sides."""
    px = width // NSLICE; half = (px / 2 + PAD) * 360 / width; mid = -180 + (i + 0.5) * 360 / NSLICE
    sc.render.resolution_x = px + 2 * PAD
    co.rotation_euler = (math.pi / 2, 0, -math.radians(mid))
    c = co.data if hasattr(co.data, "longitude_min") else co.data.cycles
    c.panorama_type = "EQUIRECTANGULAR"
    c.longitude_min, c.longitude_max = -math.radians(half), math.radians(half)
    c.latitude_min, c.latitude_max = math.radians(EL0), math.radians(EL1)
    return mid


def load_exr(bpy, path):
    im = bpy.data.images.load(path); im.colorspace_settings.name = "Linear Rec.709"
    w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)   # bottom row first, premultiplied


def selftest(bpy, args):
    sc, co = setup(bpy, TONES["midday"], 2048, 8); sc.cycles.use_denoising = False
    m = new_mat(bpy, "E"); m.node_tree.nodes.clear(); e = m.node_tree.nodes.new("ShaderNodeEmission"); o = m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(e.outputs[0], o.inputs[0])
    marks = [(-31.6, 5), (-25, 15), (-40, -2)]
    for yaw, el in marks:
        x, y = polar(yaw, 100 * math.cos(math.radians(el)))
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, location=(x, y, EYE + 100 * math.sin(math.radians(el)))); bpy.context.object.data.materials.append(m)
    i = int(148 / 360 * NSLICE); aim(sc, co, 2048, i); sc.render.filepath = WORK + "/cache/selftest.exr"; bpy.ops.render.render(write_still=True)
    a = load_exr(bpy, sc.render.filepath)[:, PAD:-PAD, 3]
    for yaw, el in marks:
        X = (yaw + 180) / 360 * 2048 - i * 2048 / NSLICE; Y = (el - EL0) / (EL1 - EL0) * 256
        ys, xs = np.nonzero(a > 0.5); near = np.hypot(xs + .5 - X, ys + .5 - Y) < 8
        log("mark", yaw, el, "expected", round(X, 1), round(Y, 1), "found", xs[near].mean() + .5 if near.any() else None, ys[near].mean() + .5 if near.any() else None)


def render(bpy, args):
    tone = TONES[args.tone]; W = args.width; L = Land()
    d = "%s/%s_%d" % (WORK + "/layers", args.tone, W); os.makedirs(d, exist_ok=True); layers = ("sun", "sky", "dist") + (("fill",) if "fill" in tone else ())
    todo = [i for i in (args.slices or range(NSLICE)) if args.force or not os.path.exists("%s/%s_%02d.exr" % (d, layers[-1], i))]
    sc, co = setup(bpy, tone, W, args.spp); PLANT_GAIN[0] = np.array(tone["plant"])
    far = new_mat(bpy, "Distance"); far.node_tree.nodes.clear(); N, K = far.node_tree.nodes.new, far.node_tree.links.new
    c, m, e, o = N("ShaderNodeCameraData"), N("ShaderNodeMath"), N("ShaderNodeEmission"), N("ShaderNodeOutputMaterial")
    m.operation = "DIVIDE"; m.inputs[1].default_value = 10000.0; K(c.outputs["View Distance"], m.inputs[0]); K(m.outputs[0], e.inputs[0]); K(e.outputs[0], o.inputs[0])
    ground = lit(new_mat(bpy, "Ground"), attr_colour, bump=True)
    protos = bpy.data.collections.new("Protos"); sc.collection.children.link(protos); rng = np.random.default_rng(5)
    mats = [lit(new_mat(bpy, "Plant%d" % i), plant_colour(a, b), translucent=0.35) for i, (_, a, b) in enumerate(PLANTS)]
    bark = lit(new_mat(bpy, "Bark"), plant_colour("#6E5642", "#806650")); jl = lit(new_mat(bpy, "JLeaf"), plant_colour("#CDD3A0", "#DADBAE"), translucent=0.35)
    for lod, nt in ((0, 900), (8, 70)):
        for i, (k, _, _) in enumerate(PLANTS):
            v, n = shrub_mesh(rng, k, nt); protos.objects.link(tri_object(bpy, "p%02d" % (i + lod), v, n, [mats[i]]))
    for i in range(3):
        b, lv, ln = joshua_mesh(rng); t = b.reshape(-1, 3, 3); fn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0])
        idx = np.r_[np.zeros(len(t), int), np.ones(len(lv) // 3, int)]
        protos.objects.link(tri_object(bpy, "p%02d" % (16 + i), np.concatenate([b, lv]), np.concatenate([np.repeat(fn, 3, 0), ln]), [bark, jl], idx))
    for o in protos.objects:
        o.location = (0, 0, -9000)
    ng = bpy.data.node_groups.new("Scatter", "GeometryNodeTree"); N, K = ng.nodes.new, ng.links.new
    ng.interface.new_socket("Geometry", in_out="INPUT", socket_type="NodeSocketGeometry"); ng.interface.new_socket("Geometry", in_out="OUTPUT", socket_type="NodeSocketGeometry")
    gi, go, ip, ci, e2r = N("NodeGroupInput"), N("NodeGroupOutput"), N("GeometryNodeInstanceOnPoints"), N("GeometryNodeCollectionInfo"), N("FunctionNodeEulerToRotation")
    ci.inputs["Collection"].default_value = protos; ci.inputs["Separate Children"].default_value = True; ci.inputs["Reset Children"].default_value = True
    ip.inputs["Pick Instance"].default_value = True
    for nm, ty, to in (("pid", "INT", ip.inputs["Instance Index"]), ("rot", "FLOAT_VECTOR", e2r.inputs[0]), ("scl", "FLOAT_VECTOR", ip.inputs["Scale"])):
        a = N("GeometryNodeInputNamedAttribute"); a.data_type = ty; a.inputs["Name"].default_value = nm; K(a.outputs["Attribute"], to)
    K(gi.outputs[0], ip.inputs["Points"]); K(ci.outputs[0], ip.inputs["Instance"]); K(e2r.outputs[0], ip.inputs["Rotation"]); K(ip.outputs[0], go.inputs[0])

    q = 8192 / W if W < 8192 else 1.0
    q = min(q, 2.0)
    radii = [84.0]
    while radii[-1] < 6750:
        r = radii[-1]; radii.append(r * (1 + q * (0.010 if r < 600 else 0.004 if r < 1000 else 0.0026)))
    radii = np.array(radii, np.float32)
    m = 320; gx, gy = np.meshgrid(np.linspace(-6700, 6700, m), np.linspace(-6700, 6700, m)); gz = L.height(gx, gy)
    gq = (np.arange(m - 1)[:, None] * m + np.arange(m - 1)).ravel(); gq = np.stack([gq, gq + 1, gq + m + 1, gq + m], 1)
    gq = gq[np.hypot(gx, gy).ravel()[gq].min(1) > 600]; gc = np.degrees(np.arctan2(gx, gy)).ravel()[gq]; gv = np.stack([gx, gy, gz - 5], -1).reshape(-1, 3)
    for i in todo:
        t = time.time(); mid = aim(sc, co, W, i); hw = 180 / NSLICE + (2.5 if tone["pitch"] > 20 else 4.0)
        gw = 180 / NSLICE + 1.5; yaw = np.radians(np.arange(mid - gw, mid + gw, 0.044 * q)).astype(np.float64)
        R, Y = np.meshgrid(radii, yaw, indexing="ij"); x, y = (R * np.sin(Y)).astype(np.float32), (R * np.cos(Y)).astype(np.float32)
        nr, nc = x.shape; z = L.height(x, y); s = L.slope(x, y)[0]
        z += ss(0.2, 0.6, s) * (15 * (ridged(x / 95, y / 95, 5, 121) - 0.5) + 1.2 * fbm(x / 9, y / 9, 2, 131))
        col = np.ones((nr, nc, 4), np.float32); col[..., :3] = land_colour(L, tone, x, y, z, s, L.sample(L.f, x, y), R.astype(np.float32))
        me = bpy.data.meshes.new("Land"); me.vertices.add(nr * nc); me.vertices.foreach_set("co", np.stack([x, y, z], -1).astype(np.float32).ravel())
        a = (np.arange(nr - 1)[:, None] * nc + np.arange(nc - 1)).astype(np.int32).ravel()
        nq = len(a); me.loops.add(nq * 4); me.loops.foreach_set("vertex_index", np.stack([a, a + nc, a + nc + 1, a + 1], 1).ravel()); me.polygons.add(nq)
        me.polygons.foreach_set("loop_start", np.arange(0, nq * 4, 4, dtype=np.int32)); me.update(calc_edges=True)
        me.polygons.foreach_set("use_smooth", np.ones(nq, bool))
        at = me.attributes.new("Col", "FLOAT_COLOR", "POINT"); at.data.foreach_set("color", col.ravel()); me.materials.append(ground)
        land = bpy.data.objects.new("Land", me); sc.collection.objects.link(land); del x, y, z, s, col, a, R, Y
        # the land outside this slice, coarse and unseen, only to cast long shadows into it
        keep = (np.abs((gc - mid + 180) % 360 - 180) > gw).all(1)
        om = bpy.data.meshes.new("Around"); om.from_pydata(gv.tolist(), [], gq[keep].tolist()); om.materials.append(ground)
        around = bpy.data.objects.new("Around", om); around.visible_camera = False; sc.collection.objects.link(around)
        p, pz = scatter(L, mid - hw, mid + hw)
        away = np.abs((np.degrees(np.arctan2(p[:, 0], p[:, 1])) - mid + 180) % 360 - 180) - 180 / NSLICE
        need = away < np.degrees(16 / np.hypot(p[:, 0], p[:, 1])) + 0.3      # outside the slice, only plants whose shadow can reach it
        p, pz = p[need], pz[need]; n = len(p)
        pm = bpy.data.meshes.new("Pts"); pm.vertices.add(n); pm.vertices.foreach_set("co", np.stack([p[:, 0], p[:, 1], pz - 0.03], 1).astype(np.float32).ravel())
        pm.attributes.new("pid", "INT", "POINT").data.foreach_set("value", p[:, 2].astype(np.int32))
        pm.attributes.new("rot", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([0 * p[:, 4], 0 * p[:, 4], p[:, 4]], 1).astype(np.float32).ravel())
        pm.attributes.new("scl", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", np.stack([p[:, 3], p[:, 3], p[:, 3] * p[:, 5]], 1).astype(np.float32).ravel())
        pts = bpy.data.objects.new("Pts", pm); sc.collection.objects.link(pts); md = pts.modifiers.new("S", "NODES"); md.node_group = ng
        sun, sky = bpy.data.objects["Sun"], sc.world.node_tree.nodes["Sky"].inputs[1]
        for layer in layers:
            if not args.force and os.path.exists("%s/%s_%02d.exr" % (d, layer, i)):
                continue
            point(sun, *(tone["fill"] if layer == "fill" else (tone["yaw"], tone["pitch"])))
            sun.hide_render = layer not in ("sun", "fill"); sky.default_value = 1.0 if layer == "sky" else 0.0
            sc.view_layers[0].material_override = far if layer == "dist" else None
            sc.cycles.use_denoising = layer != "dist"; sc.cycles.samples = args.spp if layer != "dist" else 16
            sc.render.filepath = "%s/%s_%02d.exr" % (d, layer, i); bpy.ops.render.render(write_still=True)
        import resource
        log("slice", i, "yaw", mid, "quads", nq, "plants", n, "%.0fs" % (time.time() - t), "peak MB", resource.getrusage(resource.RUSAGE_SELF).ru_maxrss // 2 ** 20)
        for o in (land, pts, around):
            m = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(m)


def write_png(path, a):
    """a: top row first, uint8, 3 or 4 channels."""
    h, w, c = a.shape; raw = np.empty((h, w * c + 1), np.uint8); raw[:, 0] = 2; f = a.reshape(h, -1)
    raw[0, 1:] = f[0]; raw[1:, 1:] = f[1:] - f[:-1]
    ch = lambda t, b: struct.pack(">I", len(b)) + t + b + struct.pack(">I", zlib.crc32(t + b))
    with open(path, "wb") as o:
        o.write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0)) + ch(b"sRGB", b"\0") + ch(b"IDAT", zlib.compress(raw.tobytes(), 6)) + ch(b"IEND", b""))


def soft(c, a, b):
    """Soft limit on the strongest channel, scaling all three, so highlights keep their hue; the strongest lose a little colour."""
    m = np.maximum(c.max(-1, keepdims=True), 1e-5)
    k = np.where(m > a, a + b * (1 - np.exp(-(np.maximum(m, a) - a) / b)), m) / m
    grey = c @ np.array([0.21, 0.72, 0.07], np.float32)
    return ((c + (grey[..., None] - c) * 0.45 * (1 - k)) * k).astype(np.float32)


def srgb(c):
    c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def picture(bpy, path):
    im = bpy.data.images.load(path); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    a = a.reshape(h, w, 4)[..., :3]; return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def horizon(sky, width):
    """The sky's colour from 3 to 9 degrees up, column by column, averaged over some 20 degrees sideways."""
    h, w = sky.shape[:2]; el = -8 + (np.arange(h) + 0.5) / h * 98
    b = sky[(el > 3) & (el < 9)].mean(0); n = w // 36
    c = np.cumsum(np.concatenate([np.zeros((1, 3)), b[-n:], b, b[:n]]), 0); b = (c[2 * n + 1:] - c[:-2 * n - 1]) / (2 * n + 1)
    return b[(np.arange(width) + 0.5).astype(int) * w // width]


def compose(bpy, args):
    W, H = args.width, args.width // 8; tone = TONES[args.tone]; nm = args.tone.capitalize()
    load = lambda name: np.concatenate([load_exr(bpy, "%s/%s_%d/%s_%02d.exr" % (WORK + "/layers", args.tone, W, name, i))[:, PAD:-PAD] for i in range(NSLICE)], 1)
    c3 = lambda k: np.array(tone[k], np.float32)
    white = load("sun"); al = np.clip(white[..., 3], 0, 1); un = np.maximum(al, 1e-4)[..., None]; white = white[..., :3] / un
    dist = load("dist"); dist = dist[..., 0] / np.maximum(dist[..., 3], 1e-4) * 10000
    el = EL0 + (np.arange(H) + 0.5) / H * (EL1 - EL0); far = ss(1000, 1700, dist)
    turn = np.abs(((np.arange(W) + 0.5) / W * 360 - 180 - tone["yaw"] + 180) % 360 - 180)      # degrees beside the sun
    log("highest opaque row at", round(el[np.where(al.max(1) > 0.5)[0].max()], 2), "deg")

    grey = ss(1.7, 1.25, white[..., 0] / np.maximum(white[..., 2], 1e-4)) if args.tone == "midday" else 1
    sun = white * c3("sun") * tone["sun_i"] * (1 + (far * ss(0.2, 0.9, el)[:, None] * grey)[..., None] * (c3("rock") - 1))
    sun = sun * (1 + (ss(85, 120, turn)[None] * far)[..., None] * (tone["front"] - 1)); del white, grey
    if "fill" in tone:
        warm = lin(tone["fill_i"][0]); ahead = ss(35, 55, turn) * ss(125, 95, turn)
        sun = sun + (load("fill")[..., :3] / un @ LUM * ahead * far * tone["fill_i"][1])[..., None] * warm / warm.max()
    shade = load("sky")[..., :3] / un * c3("shade") * tone["shade_i"]

    sky = picture(bpy, SKIES % nm); air = horizon(sky, W)
    haze = tone["most"] * (1 - np.exp(-np.maximum(dist - tone["start"], 0) / (tone["km"] * 1000)))
    haze = (1 - (1 - haze) * (1 - tone["low"] * (1 - np.exp(-dist / 2000)) * ss(1.6, 0.2, el)[:, None]))[..., None]
    rgb = (sun + shade) * (1 - haze) + air[None] * tone["air"] * haze
    rgb = (rgb * (1 + far[..., None] * (tone["far"] - 1)) * (1 + ss(1700, 500, dist)[..., None] * (c3("plain") - 1))).astype(np.float32)
    if tone["roll"]:
        rgb = soft(rgb, *tone["roll"])
    ranges(tone, rgb, sun, shade, al, dist, el); del sun, shade, haze

    solid = al > 0.35
    # bleed: every clear pixel takes the nearest solid colour of its column (below the skyline first, then above for the bottom)
    idx = np.where(solid, np.arange(H)[:, None], -1); idx = np.maximum.accumulate(idx, 0)
    first = np.argmax(solid, 0); idx = np.where(idx < 0, first[None], idx)
    rgb = np.take_along_axis(rgb, idx[..., None], 0)
    e = lambda m: -math.degrees(math.atan(EYE / m))
    al = al * ss(e(90), e(130), el)[:, None]; al[el <= e(90)] = 0; al[al < 0.004] = 0
    out = np.concatenate([srgb(rgb), al[..., None]], -1)[::-1]; o8 = (out * 255 + 0.5).astype(np.uint8)
    folder = OUT if W == 8192 else WORK + "/draft"; os.makedirs(folder, exist_ok=True)
    names = ["%s/T_Ring_%s_%s.png" % (folder, nm, e) for e in "LR"]
    write_png(names[0] + ".part", o8[:, :W // 2]); write_png(names[1] + ".part", o8[:, W // 2:])
    for f in names:
        os.replace(f + ".part", f)
    seam = np.abs(o8[:, 0].astype(int) - o8[:, -1]).mean(); inner = np.abs(o8[:, W // 4].astype(int) - o8[:, W // 4 - 1]).mean()
    log("seam difference", seam, "ordinary neighbour columns", inner)
    # on its sky, 180 degrees each: ahead above behind
    h, w = sky.shape[:2]; back = sky[np.clip(((el[::-1] + 8) / 98 * h).astype(int), 0, h - 1)][:, (np.arange(W) + 0.5).astype(int) * w // W]
    pv = (np.clip(out[..., :3] * out[..., 3:] + srgb(back) * (1 - out[..., 3:]), 0, 1) * 255 + 0.5).astype(np.uint8)
    write_png("%s/preview_%s.png" % (folder, args.tone), np.concatenate([np.roll(pv, -W // 4 * k, 1)[:, :W // 2] for k in (1, -1)], 0))
    import resource
    log("peak MB", resource.getrusage(resource.RUSAGE_SELF).ru_maxrss // 2 ** 20)


def ranges(tone, rgb, sun, shade, al, dist, el):
    """Prints the colours of sunny and shaded slopes and how much brighter the sunny ones are."""
    yaw = (np.arange(rgb.shape[1]) + 0.5) / rgb.shape[1] * 360 - 180; share = (sun @ LUM) / np.maximum((sun + shade) @ LUM, 1e-5)
    name = lambda v: "#%02X%02X%02X" % tuple((srgb(v) * 255 + 0.5).astype(int))
    for where, a, b in (("ahead", -22, 22), ("left", -85, -45), ("right", 30, 80), ("behind", 140, 180)):
        m = (al > 0.99) & (dist > 1500) & (el[:, None] > 0.9) & ((yaw > a) & (yaw < b))[None]; low, high = np.percentile(share[m], (25, 75))
        lit_up, dark = np.median(rgb[m & (share >= high)], 0), np.median(rgb[m & (share <= low)], 0)
        log("ranges", where, "sunny", name(lit_up), "shaded", name(dark), "ratio %.2f" % (lit_up @ LUM / (dark @ LUM)))


T0 = time.time()
if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--tone", default="midday", choices=list(TONES)); ap.add_argument("--width", type=int, default=8192)
    ap.add_argument("--stage", default="all"); ap.add_argument("--spp", type=int, default=64)
    ap.add_argument("--slices", type=int, nargs="*"); ap.add_argument("--force", action="store_true")
    args = ap.parse_args(sys.argv[sys.argv.index("--") + 1:])
    import bpy
    os.makedirs(WORK + "/cache", exist_ok=True)
    if args.stage == "selftest":
        selftest(bpy, args)
    if args.stage == "terrain" or (args.stage == "all" and not os.path.exists(WORK + "/cache/h.npy")):
        terrain()
    if args.stage == "kinds":       # rock kinds only, when a range changes colour but not shape
        np.save(WORK + "/cache/kinds.npy", np.stack(envelope(*grid(1024))[1:]).astype(np.float16))
    if args.stage in ("render", "all"):
        render(bpy, args)
    if args.stage in ("compose", "all"):
        compose(bpy, args)
