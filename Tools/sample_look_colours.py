"""Measures the average colours of the front view and compares them with Docs/art/LookTarget.md.

  python3 Tools/sample_look_colours.py <folder with bookmark stills> [<earlier folder>] [--boxes]

Reads tone_*_1_front.png as written by WorldReview.Capture_Bookmarks (1280 x 960) and prints a Markdown table: the
colour now, the target, and the distance between them (CIE76 dE: below 5 is hard to tell apart, above 25 is a different
colour). With an earlier folder it also says whether each colour moved towards its target. --boxes writes the front views
with the sampled areas outlined to Art/Work/colour_boxes/. The targets were judged by eye, so they are a direction, not
exact values. Standard library only.
"""
import os
import struct
import sys
import zlib

SIZE = (1280, 960)
# Areas of the front view (x0, y0, x1, y1): free of clouds, plants, the slab and the tone panel in the baseline stills.
AREAS = {
    "sky top": (0, 0, 380, 60),
    "horizon": (400, 285, 880, 318),
    "far mountains": (420, 345, 860, 400),
    "near ground": (300, 640, 980, 790),
}
TARGETS = {
    "tone_1_dawn": {"sky top": "4A5A8C", "horizon": "F2B48A", "far mountains": "7A6F8E", "near ground": "A89484"},
    "tone_2_midday": {"sky top": "2F6DB5", "horizon": "B9CDE0", "far mountains": "7D8AA6", "near ground": "C8B08C"},
    "tone_3_sunset": {"sky top": "3B3566", "horizon": "F08A3C", "far mountains": "8A4E52", "near ground": "C9925E"},
}


def read_png(path):
    """8-bit, non-interlaced RGB or RGBA PNG -> (width, height, channels, rows)."""
    with open(path, "rb") as f:
        data = f.read()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(path + " is not a PNG")
    pos, packed = 8, []
    while pos < len(data):
        length, kind = struct.unpack(">I4s", data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if kind == b"IHDR":
            width, height, depth, colour, _, _, interlace = struct.unpack(">IIBBBBB", body)
            if depth != 8 or colour not in (2, 6) or interlace:
                raise ValueError(path + ": only 8-bit RGB/RGBA without interlacing")
            channels = 3 if colour == 2 else 4
        elif kind == b"IDAT":
            packed.append(body)
    raw, stride = zlib.decompress(b"".join(packed)), width * channels
    rows, previous = [], bytearray(stride)
    for y in range(height):
        start = y * (stride + 1)
        method, line = raw[start], bytearray(raw[start + 1:start + 1 + stride])
        for i in range(stride):
            left = line[i - channels] if i >= channels else 0
            up = previous[i]
            if method == 1:
                line[i] = (line[i] + left) & 255
            elif method == 2:
                line[i] = (line[i] + up) & 255
            elif method == 3:
                line[i] = (line[i] + (left + up) // 2) & 255
            elif method == 4:
                corner = previous[i - channels] if i >= channels else 0
                p = left + up - corner
                a, b, c = abs(p - left), abs(p - up), abs(p - corner)
                line[i] = (line[i] + (left if a <= b and a <= c else up if b <= c else corner)) & 255
        rows.append(line)
        previous = line
    return width, height, channels, rows


def write_png(path, width, height, channels, rows):
    def chunk(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))
    header = struct.pack(">IIBBBBB", width, height, 8, 2 if channels == 3 else 6, 0, 0, 0)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                + chunk(b"IDAT", zlib.compress(b"".join(b"\0" + bytes(r) for r in rows), 6)) + chunk(b"IEND", b""))


def average(image, box):
    _, _, channels, rows = image
    x0, y0, x1, y1 = box
    count = (x1 - x0) * (y1 - y0)
    return tuple(sum(sum(rows[y][x0 * channels + c:x1 * channels:channels]) for y in range(y0, y1)) / count for c in range(3))


def lab(rgb):
    linear = [v / 255 / 12.92 if v / 255 <= 0.04045 else ((v / 255 + 0.055) / 1.055) ** 2.4 for v in rgb]
    r, g, b = linear
    xyz = ((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047, 0.2126 * r + 0.7152 * g + 0.0722 * b,
           (0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883)
    fx, fy, fz = (v ** (1 / 3) if v > 0.008856 else 7.787 * v + 16 / 116 for v in xyz)
    return 116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz)


def distance(a, b):
    return sum((p - q) ** 2 for p, q in zip(lab(a), lab(b))) ** 0.5


def from_hex(text):
    return tuple(int(text[i:i + 2], 16) for i in (0, 2, 4))


def to_hex(rgb):
    return "#%02X%02X%02X" % tuple(int(round(v)) for v in rgb)


def measure(folder, tone, boxes=False):
    image = read_png(os.path.join(folder, tone + "_1_front.png"))
    if image[:2] != SIZE:
        raise ValueError("%s is %d x %d, expected %d x %d" % ((tone,) + image[:2] + SIZE))
    found = {name: average(image, box) for name, box in AREAS.items()}
    if boxes:
        width, height, channels, rows = image
        for x0, y0, x1, y1 in AREAS.values():
            edge = [(x, y) for x in range(x0, x1) for y in (y0, y1 - 1)] + [(x, y) for y in range(y0, y1) for x in (x0, x1 - 1)]
            for x, y in edge:
                rows[y][x * channels:x * channels + 3] = b"\xff\x00\xff"
        out = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Art", "Work", "colour_boxes")
        os.makedirs(out, exist_ok=True)
        write_png(os.path.join(out, tone + ".png"), width, height, channels, rows)
    return found


def main():
    folders = [a for a in sys.argv[1:] if not a.startswith("--")]
    if len(folders) not in (1, 2):
        sys.exit(__doc__)
    earlier = folders[1] if len(folders) == 2 else None
    print("| Tone | Area | Now | Target | dE |" + (" Before | dE before | Closer? |" if earlier else ""))
    print("|---|---|---|---|---|" + ("---|---|---|" if earlier else ""))
    for tone, targets in TARGETS.items():
        now = measure(folders[0], tone, "--boxes" in sys.argv)
        before = measure(earlier, tone) if earlier else None
        for area, target in targets.items():
            gap = distance(now[area], from_hex(target))
            line = "| %s | %s | %s | #%s | %.0f |" % (tone[7:], area, to_hex(now[area]), target, gap)
            if before:
                old = distance(before[area], from_hex(target))
                line += " %s | %.0f | %s |" % (to_hex(before[area]), old, "yes" if gap < old - 1 else "no" if gap > old + 1 else "same")
            print(line)


if __name__ == "__main__":
    main()
