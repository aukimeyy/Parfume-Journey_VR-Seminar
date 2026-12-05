"""Traces the Byredo Mojave Ghost front photo row by row and derives real-world dimensions.

Run:  /Applications/Blender.app/Contents/MacOS/Blender -b -P Tools/Blender/trace_reference.py
Input:  Assets/Perfume/Reference~/MojaveGhost/front.jpg (2000 x 2000 studio shot, light grey ground)
Output: Docs/validation/trace.json and a printed summary.

Method (same as the brief, repeated independently):
- Silhouette: per pixel row, the leftmost and rightmost pixel that differs from the ground.
- Scale: the glass body (everything below the cap) is treated as round; its outer volume in
  pixel units is the sum of pi*(w/2)^2 per row. A real outer volume of 147-168 cm3 (about 108 ml
  brim capacity plus 40-60 cm3 of glass from the 322-350 g gross weight) gives mm per pixel.
- Label: the neutral (unsaturated) light area inside the body; text: dark pixels inside it.
"""
import json
import math
import os

import bpy
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PHOTO = os.path.join(ROOT, "Assets", "Perfume", "Reference~", "MojaveGhost", "front.jpg")
OUT = os.path.join(ROOT, "Docs", "validation")

img = bpy.data.images.load(PHOTO)
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1, :, :3]  # row 0 = top
srgb = px  # Blender stores loaded JPEG pixels as linear floats; convert to sRGB for thresholds
srgb = np.where(px <= 0.0031308, px * 12.92, 1.055 * np.power(np.clip(px, 0, 1), 1 / 2.4) - 0.055)

ground = np.median(np.concatenate([srgb[:80].reshape(-1, 3), srgb[-80:].reshape(-1, 3)]), axis=0)
diff = np.abs(srgb - ground).max(axis=2)
mask = diff > 0.035

rows = np.where(mask.sum(axis=1) > 3)[0]
top, bottom = int(rows.min()), int(rows.max())
left = np.full(h, -1)
right = np.full(h, -1)
for y in range(top, bottom + 1):
    xs = np.where(mask[y])[0]
    if xs.size > 3:
        left[y], right[y] = xs.min(), xs.max()
width = np.where(left >= 0, right - left + 1, 0)

# Cap: black pixels. Body: rows below the cap's last black row.
dark = srgb.max(axis=2) < 0.18
# The cap is the first unbroken run of rows with many black pixels (label text comes later).
dark_rows = dark.sum(axis=1) > 40
cap_top = int(np.argmax(dark_rows))
cap_bottom = cap_top
while cap_bottom + 1 < h and dark_rows[cap_bottom + 1]:
    cap_bottom += 1
cap_width = int(width[cap_top:cap_bottom + 1].max())
# Straight part of the cap: rows whose black width is within 1 % of the widest black row.
black_w = np.array([np.ptp(np.where(dark[y])[0]) + 1 if dark[y].any() else 0 for y in range(h)])
cap_black_max = black_w[cap_top:cap_bottom + 1].max()
straight = [y for y in range(cap_top, cap_bottom + 1) if black_w[y] >= 0.99 * cap_black_max]
cap_straight_top = min(straight)

# Body: the widest region below the cap; its top is where the width jumps up.
below = range(cap_bottom + 1, bottom + 1)
body_w = max(width[y] for y in below)
body_top = next(y for y in below if width[y] >= 0.9 * body_w)
collar_rows = [y for y in range(cap_bottom + 1, body_top) if width[y] > 0]
collar_w = int(np.median([width[y] for y in collar_rows])) if collar_rows else 0

# Volume of the glass part (collar + body) in pixel units, treated as round.
vol_px = sum(math.pi * (width[y] / 2.0) ** 2 for y in range(cap_bottom + 1, bottom + 1))
targets = {"low": 147.0, "mid": 157.5, "high": 168.0}  # cm3
mm_per_px = {k: (v * 1000.0 / vol_px) ** (1 / 3) for k, v in targets.items()}
s = mm_per_px["mid"]

# Label: neutral light pixels inside the body.
sat = srgb.max(axis=2) - srgb.min(axis=2)
val = srgb.max(axis=2)
cx = int((left[body_top + 20] + right[body_top + 20]) / 2)
neutral = (sat < 0.02) & (val > 0.80) & (val < 0.985)
def run_through(y, x0):
    """Width (left, right) of the run of neutral pixels in row y that contains column x0."""
    if not neutral[y, x0]:
        return None
    l = x0
    while l > 0 and neutral[y, l - 1]:
        l -= 1
    r = x0
    while r < w - 1 and neutral[y, r + 1]:
        r += 1
    return l, r


# Label rows: a neutral run through the centre that is as wide as the label. The clear glass base
# under the label is also colourless but spans the whole body, so its rows are wider and excluded.
first = next(y for y in range(body_top, bottom) if neutral[y, cx - 150:cx + 150].mean() > 0.9)
probe = first + 15  # above the first text line (BYREDO starts about 55 px down)
label_left, label_right = run_through(probe, cx)
label_w = label_right - label_left + 1
# A label row is blank just inside both label edges and not blank just outside them (glass).
# Text never reaches the edges, and the clear base slab is blank outside the edges too.
lab_rows = []
for y in range(first, bottom):
    inside = neutral[y, label_left + 4] and neutral[y, label_right - 4]
    outside = not neutral[y, max(0, label_left - 10)] or not neutral[y, min(w - 1, label_right + 10)]
    if inside and outside:
        lab_rows.append(y)
    elif lab_rows and y - lab_rows[-1] > 8:
        break
label_top, label_bottom = min(lab_rows), max(lab_rows)

# Text lines: dark pixels inside the label.
text = (val < 0.35)[label_top:label_bottom + 1, label_left:label_right + 1]
text_rows = np.where(text.sum(axis=1) > 0)[0]
lines, cur = [], [text_rows[0]]
for r in text_rows[1:]:
    if r - cur[-1] > 6:
        lines.append(cur)
        cur = [r]
    else:
        cur.append(r)
lines.append(cur)
line_info = []
for ln in lines:
    sub = text[ln[0]:ln[-1] + 1]
    cols = np.where(sub.sum(axis=0) > 0)[0]
    line_info.append({"top_px": int(ln[0]), "cap_px": int(ln[-1] - ln[0] + 1), "width_px": int(cols.max() - cols.min() + 1)})

body_d_mm = body_w * s
radius = body_d_mm / 2
proj_w = (label_right - label_left + 1) * s
arc = 2 * radius * math.asin(min(1.0, proj_w / (2 * radius)))  # wrapped width of a projected chord


def arc_of(width_px):
    chord = width_px * s
    return 2 * radius * math.asin(min(1.0, chord / (2 * radius)))


result = {
    "image": [w, h], "ground_rgb": [round(float(c), 3) for c in ground],
    "mm_per_px": {k: round(v, 4) for k, v in mm_per_px.items()},
    "px": {"top": top, "bottom": bottom, "cap_top": cap_top, "cap_bottom": cap_bottom, "cap_straight_top": cap_straight_top,
           "body_top": body_top, "body_w": int(body_w), "cap_w": cap_width, "collar_w": collar_w,
           "label": [int(label_left), int(label_top), int(label_right), int(label_bottom)]},
    "mm": {
        "total_height": round((bottom - top + 1) * s, 1),
        "body_diameter": round(body_d_mm, 1),
        "body_height": round((bottom - body_top + 1) * s, 1),
        "cap_height": round((cap_bottom - cap_top + 1) * s, 1),
        "cap_diameter": round(cap_width * s, 1),
        "cap_straight": round((cap_bottom - cap_straight_top + 1) * s, 1),
        "cap_dome": round((cap_straight_top - cap_top) * s, 1),
        "collar_width": round(collar_w * s, 1),
        "collar_gap": round(max(0, body_top - cap_bottom - 1) * s, 1),
        "label_projected_width": round(proj_w, 1),
        "label_arc_width": round(arc, 1),
        "label_height": round((label_bottom - label_top + 1) * s, 1),
        "label_bottom_above_glass_bottom": round((bottom - label_bottom) * s, 1),
        "label_top_below_body_top": round((label_top - body_top) * s, 1),
        "lines": [{"cap_height": round(li["cap_px"] * s, 1), "arc_width": round(arc_of(li["width_px"]), 1),
                   "top_from_label_top": round(li["top_px"] * s, 1)} for li in line_info],
    },
    "volume_px3": round(vol_px),
}
os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, "trace.json"), "w") as f:
    json.dump(result, f, indent=2)
print("TRACE", json.dumps(result["mm"]))
print("SCALE", json.dumps(result["mm_per_px"]))
print("PX", json.dumps(result["px"]))
