"""The last stage of quest_kit.py (run through it, not on its own): FBX files and textures for Unity.

  <out>/Models/Blanche_World.fbx     every part of the world, UV0 = photo, UV1 = light, vertex colour R = wind
  <out>/Models/Blanche_Items.fbx     the ingredients to pick up
  <out>/Sky/T_Sky_Blanche_*.png     the three skies (they live in Assets/Perfume/Textures/Sky)
  <out>/Textures/T_Blanche_*.png     photos (1-2K) and the baked light (R = sun, G = sky, both / LIGHT_TOP)
"""
OUT = args[2]
LIGHT_TOP = 1.25  # brightest value the 8-bit light textures hold (Perfume/Blanche multiplies it back)
SRC = os.path.join(HERE, "sources")
for sub in ("Models", "Textures", "Sky"):
    os.makedirs(os.path.join(OUT, sub), exist_ok=True)
tex_out = lambda n: os.path.join(OUT, "Textures", f"T_Blanche_{n}.png")
bake = lambda kind, light: np.load(os.path.join(work, f"{kind}_{light}.np" + ("z" if kind == "verts" else "y")))
lum = lambda a: a[..., :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
to_srgb = lambda c: np.where(c < .0031308, 12.92 * c, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)
to_linear = lambda c: np.where(c < .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)


def soften(a, times):
    for _ in range(times):
        a = (a * 4 + sum(np.roll(a, s, ax) for s in (1, -1) for ax in (0, 1))) / 8
    return a


def wide(a, n):
    """Mean over n x n pixels, wrapping round."""
    for ax in (0, 1):
        c = np.cumsum(np.concatenate([a, np.take(a, range(n), ax)], ax), ax)
        a = np.roll((np.take(c, range(n, c.shape[ax]), ax) - np.take(c, range(c.shape[ax] - n), ax)) / n, n // 2, ax)
    return a


# ---- light textures. A light smoothing takes the bake's grain out; cloth folds and shadow edges are far wider.
for kind, name, times in (("linen", "LinenLight", 2), ("ground", "GroundLight", 2)):
    sun, sky = bake(kind, "sun"), bake(kind, "sky")
    if sky.shape != sun.shape:
        sky = np.repeat(np.repeat(sky, sun.shape[0] // sky.shape[0], 0), sun.shape[1] // sky.shape[1], 1)
        sky = soften(sky, 6)
    sun, sky = soften(sun, times), soften(sky, times + 4)
    if kind == "linen":  # crumpled white cloth lights its own hollows, far beyond the two bounces of the bake
        i = json.load(open(os.path.join(work, "quest.json")))["linen"].index("Linen in Basket")
        n = LIGHT // 3
        cell = np.s_[i // 3 * n:(i // 3 + 1) * n, i % 3 * n:(i % 3 + 1) * n]
        sun[cell], sky[cell] = soften(sun[cell], 6), soften(sky[cell], 6)
        sky[cell] = sky[cell] / (1 - 0.85 * (1 - np.clip(sky[cell], 0, 1)))
        sun[cell] = sun[cell] * 0.85 + 0.16
    print("LIGHTMAP", name, sun.shape, "sun", np.percentile(sun, [5, 50, 95]).round(2), "sky", np.percentile(sky, [5, 50, 95]).round(2), flush=True)
    save_png(np.clip(np.dstack([sun, sky, np.zeros_like(sun)]) / LIGHT_TOP, 0, 1), tex_out(name), "Non-Color")

# ---- photos
photo_path = lambda a, k: os.path.join(SRC, a, "textures", f"{a}_{k}.jpg")
grey = lum(to_linear(load(photo_path("rough_linen", "diff_2k"), (1024, 1024))[..., :3]))
ramp = lambda x, xs, ys: np.stack([np.interp(x, xs, [y[i] for y in ys]) for i in range(3)], -1)
yarn = grey / wide(grey, 201)  # the weave without the photo's own light and dark areas
save_png(to_srgb(ramp(yarn, np.percentile(yarn, (1, 50, 99)), ((0.56, 0.545, 0.51), (0.83, 0.82, 0.795), (0.95, 0.945, 0.93)))), tex_out("Linen"))
hin = to_linear(load(photo_path("hinoki_planks", "diff_2k"))[..., :3])
g3 = lum(hin)[..., None]
save_png(to_srgb(np.clip((g3 + (hin - g3) * 0.72) * 1.55, 0, 0.92)), tex_out("Hinoki"))
save_png(load(photo_path("hinoki_planks", "nor_gl_2k"), (1024, 1024), "Non-Color")[..., :3], tex_out("Hinoki_Normal"), "Non-Color")
save_png(load(photo_path("rough_linen", "nor_gl_2k"), (1024, 1024), "Non-Color")[..., :3], tex_out("Linen_Normal"), "Non-Color")
save_png(load(photo_path("wicker_basket_01", "diff_2k"), (1024, 1024))[..., :3], tex_out("Basket"))
save_png(load(os.path.join(work, "T_Blanche_Plants.png")), tex_out("Plants"))
# The meadow: bare, blurred spots are filled from another part of the same picture, and it is lit evenly.
m = to_linear(load(os.path.join(work, "T_Blanche_Meadow.png"))[..., :3])
detail = wide(np.abs(lum(m) - wide(lum(m), 9)), 41)
bare = wide(np.clip((0.80 - detail / np.median(detail)) / 0.15, 0, 1), 61)
fill = np.clip(bare * 3, 0, 1)[..., None]
print("MEADOW bare share", float((fill > 0.5).mean()), flush=True)
m = m * (1 - fill) + np.roll(m, (410, 330), (0, 1)) * fill
m = m * (lum(m).mean() / wide(lum(m), 255))[..., None]
save_png(to_srgb(np.clip(m * 0.085 / lum(m).mean() * np.array([1.12, 1.0, 0.75]), 0, 1)), tex_out("Meadow"))

# ---- meshes
verts = {k: bake("verts", k) for k in ("sun", "sky")}
items = np.load(os.path.join(work, "items.npz"))
for o in list(bpy.data.collections["QUEST"].objects) + list(bpy.data.collections["ITEMS"].objects):
    me = o.data
    if o.name == "Meadow" and sum(p.normal.z for p in me.polygons) < 0:
        me.flip_normals()  # Unity draws and touches a ground only from the side it faces
    layer = me.uv_layers["Light"].data
    if o.name in verts["sun"]:
        a, b = verts["sun"][o.name], verts["sky"][o.name]
    elif o.name in items:
        a, b = np.ones(len(me.vertices)), items[o.name]
    else:
        a = None
    if a is not None:
        idx = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", idx)
        layer.foreach_set("uv", np.stack([a[idx], b[idx]], -1).astype(np.float32).ravel())
    me.uv_layers.active = me.uv_layers[0]
    for c in [c.name for c in me.color_attributes if c.name != "Sway"]:
        me.color_attributes.remove(me.color_attributes[c])
    me.materials.clear()
    mat = bpy.data.materials.new(o.name)
    me.materials.append(mat)
bpy.data.objects.remove(bpy.data.objects["Stand Caster"])
for coll, name in (("QUEST", "Blanche_World"), ("ITEMS", "Blanche_Items")):
    bpy.ops.object.select_all(action="DESELECT")
    c = bpy.data.collections[coll]
    c.hide_render = False
    for o in c.objects:
        o.hide_set(False)
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Models", name + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="OFF", colors_type="LINEAR",
                             add_leaf_bones=False, path_mode="STRIP", use_mesh_modifiers=False)

# ---- three skies from one photo (alps_field): the sun stays where the shadows were baked, light and colour change
W, H, LO, SUN_AZ, SUN_U = 4096, 1024, -8.0, -38.0, 0.5996
hdr = load(os.path.join(SRC, "alps_field", "alps_field_4k.hdr"))[..., :3]  # row 0 = straight down
hh, hw = hdr.shape[:2]
el = LO + (np.arange(H) + 0.5) / H * (90 - LO)
az = ((np.arange(W) + 0.5) / W - 0.5) * 360
row = np.clip((el + 90) / 180 * hh - 0.5, 0, hh - 1.001)
col = ((SUN_U + (az - SUN_AZ) / 360) % 1) * hw - 0.5
r0, c0 = np.floor(row).astype(int), np.floor(col).astype(int)
fr, fc = (row - r0)[:, None, None], (col - c0)[None, :, None]
c0, c1 = c0 % hw, (c0 + 1) % hw
sky = (hdr[r0][:, c0] * (1 - fc) + hdr[r0][:, c1] * fc) * (1 - fr) + (hdr[r0 + 1][:, c0] * (1 - fc) + hdr[r0 + 1][:, c1] * fc) * fr
sky = np.minimum(sky, 60)
az_, el_ = np.radians(az)[None, :], np.radians(el)[:, None]
sa, se = math.radians(SUN_AZ), math.radians(41.8)
towards = np.clip(np.cos(el_) * np.cos(se) * np.cos(az_ - sa) + np.sin(el_) * math.sin(se), -1, 1)[..., None]
low = np.exp(-np.maximum(np.degrees(el_), 0) / 14)[..., None]
base = np.median(lum(sky)[(el > 15) & (el < 60)])
print("SKY median", base, "sun found at az", az[np.argmax(lum(sky).max(0))], "el", el[np.argmax(lum(sky).max(1))], flush=True)
for tone, exposure, saturation, tint, haze, haze_amount, glow in (
        ("Top", 0.76, 1.02, (0.98, 1.0, 1.04), (0.98, 1.10, 1.22), 0.30, (1.0, 0.96, 0.90)),
        ("Heart", 0.72, 1.15, (1.0, 1.0, 1.0), (0.98, 1.06, 1.14), 0.12, (1.0, 0.97, 0.90)),
        ("Base", 0.86, 0.80, (1.13, 1.0, 0.86), (1.62, 1.32, 0.98), 0.40, (1.0, 0.78, 0.48))):
    c = sky / base * 0.36 * exposure / 0.66 * np.array(tint)
    grey_ = lum(c)[..., None]
    c = np.maximum(grey_ + (c - grey_) * saturation, 0)
    c = c * (1 - haze_amount * low) + np.array(haze) * 0.62 * haze_amount * low
    c = c + np.array(glow) * (0.30 if tone == "Base" else 0.14) * np.maximum(towards, 0) ** 10
    c = 1 - np.exp(-c * 1.35)
    print("SKY", tone, "horizon", to_srgb(c[(el > 0.5) & (el < 4)].reshape(-1, 3).mean(0)).round(3), "ahead 1 deg below", to_srgb(c[(el > -3) & (el < -1)].reshape(-1, 3).mean(0)).round(3), "top", to_srgb(c[el > 60].reshape(-1, 3).mean(0)).round(3), flush=True)
    save_png(to_srgb(c).astype(np.float32), os.path.join(OUT, "Sky", f"T_Sky_Blanche_{tone}.png"))
print("EXPORT done", {f: os.path.getsize(os.path.join(OUT, s, f)) // 1024 for s in ("Models", "Textures", "Sky") for f in os.listdir(os.path.join(OUT, s))}, flush=True)
