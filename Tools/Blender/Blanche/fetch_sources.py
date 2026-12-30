"""Downloads the Blanche world's Poly Haven sources (all CC0) into sources/ and checks their MD5.

Run:  python Tools/Blender/Blanche/fetch_sources.py     (files already there and intact are kept)
"""
import hashlib
import json
import os
import urllib.request
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "sources")
ASSETS = {"alps_field": "4k", "rough_linen": "2k", "hinoki_planks": "2k", "wicker_basket_01": "2k", "grass_medium_01": "1k"}


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=60).read()


def listing(asset, res):
    d = json.loads(get("https://api.polyhaven.com/files/" + asset))
    if "hdri" in d:
        f = d["hdri"][res]["hdr"]
        return [(f"{asset}/{os.path.basename(f['url'])}", f)]
    g = d["gltf"][res]["gltf"]
    return [(f"{asset}/{os.path.basename(g['url'])}", g)] + [(f"{asset}/{p}", f) for p, f in g.get("include", {}).items()]


def fetch(item):
    rel, f = item
    path = os.path.normpath(os.path.join(HERE, rel))
    assert path.startswith(HERE + os.sep) and f["url"].startswith("https://dl.polyhaven.org/"), (rel, f["url"])
    if not (os.path.exists(path) and hashlib.md5(open(path, "rb").read()).hexdigest() == f["md5"]):
        data = get(f["url"])
        assert hashlib.md5(data).hexdigest() == f["md5"], "damaged download: " + rel
        os.makedirs(os.path.dirname(path), exist_ok=True)
        open(path, "wb").write(data)
    return f"{rel}  {os.path.getsize(path) / 1e6:.1f} MB  ok"


with ThreadPoolExecutor(6) as pool:
    files = [x for a in ASSETS.items() for x in listing(*a)]
    print("\n".join(pool.map(fetch, files)))
