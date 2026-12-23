"""Turns blender-flora's distribution.json (and blender-environment's wash_cobbles.json) into the flat scatter rules
the Unity builder reads (Assets/Perfume/Models/MojaveFlora/scatter_rules.json). Run: python3 -I Tools/Art/convert_flora_rules.py"""
import json, sys

FLORA = 'Art/Incoming/blender-flora/distribution.json'
COBBLES = 'Art/Incoming/blender-environment/wash_cobbles.json'
OUT = 'Assets/Perfume/Models/MojaveFlora/scatter_rules.json'

d = json.load(open(FLORA))
bands = d['distance_bands_m']
rules, fixed = [], []
for name, s in d['species'].items():
    lod = s.get('lod_m', {})
    # LOD ends in metres from the standing spot, in order; the last LOD is used up to "cull_beyond".
    ends = [v[1] for k, v in lod.items() if k.startswith('LOD')]
    cull = lod.get('cull_beyond', ends[-1] if ends else 400)
    if 'suggested_instances' in s:
        for i in s['suggested_instances']:
            fixed.append({'species': name, 'asset': i['asset'], 'x': i['xz'][0], 'z': i['xz'][1], 'scale': i.get('scale', 1),
                          'yaw': i.get('rotation_y_deg', 0), 'lodEnds': ends, 'cull': cull, 'rock': False})
        continue
    dens = s.get('density_per_100m2', {})
    used = [bands[b] for b in s.get('bands', ['near']) if b in bands]
    inner = min(b[0] for b in used) if used else 6.15
    outer = min(max(b[1] for b in used) if used else 50, cull)
    wash = dens.get('near_wash', dens.get('wash_band_3m', 0))
    band = 3.0 if 'wash_band_3m' in dens else d['wash']['near_wash_band_m']
    plain = dens.get('plain', 0)
    # Budget (lead, after measuring 157k triangles in the front view): plants turn into flat cards sooner.
    if name == 'creosote':
        ends = [10, 20, ends[-1]]
    # Budget and round-1 review (stones too many, too even; 41k of the scene's 161k triangles): lighter detail sooner,
    # half the loose stones on the open plain. The wash keeps its cobbles.
    if name == 'boulders':
        ends = [8, ends[1], ends[-1]]
    if name == 'small_rocks':
        ends, plain = [6, ends[1], ends[-1]], plain * 0.5
    if name == 'cobbles':
        ends, plain = [5, ends[1], ends[-1]], plain * 0.5
    if name == 'mojave_yucca':
        ends = [9, 20, ends[-1]]
    if name == 'cholla':
        ends = [7, ends[1], ends[-1]]
    if name == 'boulders':                      # budget: about 55 boulders out to 120 m instead of about 340 out to 300 m
        outer = min(outer, 120.0)
    if 'near_ring_6.15_to_12m' in dens:          # pebbles: a ring of small stones just beyond the standing area
        plain, wash, outer = dens['near_ring_6.15_to_12m'], dens['near_ring_6.15_to_12m'], 12.0
    cluster = s.get('cluster', {'size': [1, 1], 'radius_m': 0})
    scale = s.get('scale') or [min(v[0] for v in s['scale_per_asset'].values()), max(v[1] for v in s['scale_per_asset'].values())]
    sink = s.get('sink_fraction_of_height')
    rules.append({
        'species': name, 'assets': s['assets'], 'weights': s.get('weights', [1] * len(s['assets'])),
        'spacing': s.get('min_distance_m', 1.0), 'otherSpacing': min(0.8, s.get('min_distance_m', 1.0)),
        'clusterMin': cluster['size'][0], 'clusterMax': cluster['size'][1], 'clusterRadius': cluster.get('radius_m', 0),
        'densityWash': wash, 'densityPlain': plain, 'washBand': band, 'innerRadius': inner, 'outerRadius': outer,
        'scaleMin': scale[0], 'scaleMax': scale[1], 'tiltMax': s.get('tilt_deg', [0, 0])[1],
        'sinkMin': sink[0] if sink else 0, 'sinkMax': sink[1] if sink else 0,
        'sinkMetres': (s.get('sink_m') or [0, 0])[1], 'scaleMins': [s['scale_per_asset'][a][0] for a in s['assets']] if 'scale_per_asset' in s else [],
        'scaleMaxs': [s['scale_per_asset'][a][1] for a in s['assets']] if 'scale_per_asset' in s else [],
        'lodEnds': ends, 'cull': cull, 'rock': name in ('boulders', 'small_rocks', 'cobbles', 'pebbles'),
    })

# A density that falls off between two distances (blender-flora's creosote_far_cards): four rings of stepped density,
# each following base x (1 - smoothstep(start, end, d)) at its middle. The planner's clusters give the patchiness.
def smoothstep(a, b, x):
    x = min(1.0, max(0.0, (x - a) / (b - a)))
    return x * x * (3 - 2 * x)

for rule in list(rules):
    s = d['species'][rule['species']]
    fall = s.get('density_falloff')
    if not fall:
        continue
    start, end = fall['start_m'], fall['end_m']
    # Full density up to where the fall-off starts, then the rings.
    if rule['innerRadius'] < start:
        rule['outerRadius'] = start
    else:
        rules.remove(rule)
    step = (end - start) / 4.0
    for i in range(4):
        inner, outer = start + i * step, start + (i + 1) * step
        keep = 1 - smoothstep(start, end, (inner + outer) / 2)
        ring = dict(rule, species=f"{rule['species']}_{i + 1}", innerRadius=inner, outerRadius=outer,
                    densityWash=rule['densityWash'] * keep, densityPlain=rule['densityPlain'] * keep)
        rules.append(ring)

# Phase 5.2: real relief just beyond the teleport floor, from the stones that are already there. Last in the list, so
# everything placed before them stays where it was.
BY_NAME = {r['species']: r for r in rules}
# The white flowers' coarse blocks read as litter in the wash; the ghost flower gets a model of its own in Phase 5.5.
BY_NAME['spring_flowers']['weights'] = [0, 1, 0]
for name, source, density, cluster, radius, outer, scales in (('near_cobbles', 'cobbles', 26, (2, 6), 0.7, 9.5, (0.45, 1.3)),
                                                              ('near_pebbles', 'pebbles', 150, (3, 9), 0.6, 9.0, (0.35, 1.3))):
    rules.append(dict(BY_NAME[source], species=name, densityWash=density, densityPlain=density, innerRadius=6.6, outerRadius=outer,
                      clusterMin=cluster[0], clusterMax=cluster[1], clusterRadius=radius, spacing=0.1, otherSpacing=0.12,
                      scaleMin=scales[0], scaleMax=scales[1], lodEnds=[8] + BY_NAME[source]['lodEnds'][1:]))

# Phase 5.4 (brought forward): the Mojave is stony and covered in knee-high shrubs, not a dune sea. Again last in the list.
def add(name, source, **changes):
    rules.append(dict(BY_NAME[source], species=name, **changes))

add('plain_cobbles', 'cobbles', densityWash=5, densityPlain=11, innerRadius=6.5, outerRadius=26, clusterMin=2, clusterMax=9, clusterRadius=1.6,
    spacing=0.15, otherSpacing=0.15, scaleMin=0.35, scaleMax=1.2, lodEnds=[4, 9, 40])
add('plain_rocks', 'small_rocks', densityWash=0.8, densityPlain=0.9, innerRadius=7.5, outerRadius=48, clusterMin=1, clusterMax=4, clusterRadius=1.8,
    scaleMin=0.4, scaleMax=1.2, lodEnds=[4, 14, 60])
add('dead_branches', 'cobbles', assets=['Twig_A', 'Twig_B', 'Twig_C'], weights=[0.45, 0.3, 0.25], densityWash=5, densityPlain=2.2, innerRadius=8.2,
    outerRadius=24, clusterMin=1, clusterMax=3, clusterRadius=0.9, spacing=0.4, otherSpacing=0.2, scaleMin=0.8, scaleMax=1.5, tiltMax=5,
    sinkMin=0.05, sinkMax=0.2, lodEnds=[9, 16, 40])
# More Joshua trees on the plain, the plant that says Mojave; the builder keeps the middle of the view free of them.
rules.append(dict(BY_NAME['mojave_yucca'], species='joshua_plain', assets=[f'JoshuaTree_{c}' for c in 'ABCDEFGHI'],
                  weights=[0.05, 0.07, 0.14, 0.14, 0.12, 0.12, 0.12, 0.12, 0.12],
                  densityWash=0.28, densityPlain=0.42, innerRadius=24, outerRadius=195, clusterMin=1, clusterMax=5, clusterRadius=14, spacing=5.5,
                  scaleMin=0.7, scaleMax=1.5, sinkMetres=0.15, lodEnds=[22, 55, 600], cull=600))
# Ughurlu, 22 Dec: busier, taller, less bare ground. Tall trees by hand (x right, z ahead), framing the mountains, over the
# rock face and on both sides; the builder leaves out any whose shadow would reach the slab.
for tree, x, z, scale, yaw in (('C', -11.5, 12, 1.5, 60), ('F', -7.5, 18.5, 1.05, 140), ('I', -14, 7.5, 1.05, 200), ('E', -20, 27, 1.3, 210), ('G', -13, 36, 1.35, 15),
                               ('I', 12.5, 15, 1.1, 100), ('E', 9, 21, 1.45, 250), ('G', 15.5, 9.5, 1.1, 330), ('F', 18, 30, 1.0, 45), ('A', 11, 37, 1.2, 190),
                               ('H', 16, 2, 1.2, 60), ('E', 22, -3, 1.2, 280), ('F', 14.5, -7, 0.95, 120), ('B', 11, 5, 1.2, 66),
                               ('D', -15.5, -2, 1.2, 170), ('G', -21, 3, 1.25, 300), ('C', -14, -9, 1.2, 95), ('H', -11, 2.5, 1.1, 283),
                               ('I', -19, -20, 1.1, 40), ('D', 18.5, -21, 1.4, 200), ('G', 10, -17, 1.2, 150), ('E', -12, -16, 1.3, 320)):
    fixed.append({'species': 'joshua_tall', 'asset': f'JoshuaTree_{tree}', 'x': x, 'z': z, 'scale': scale, 'yaw': yaw, 'lodEnds': [17, 45, 600], 'cull': 600, 'rock': False})
add('tall_creosote', 'creosote', densityWash=2.6, densityPlain=2.2, innerRadius=7.6, outerRadius=60, clusterMin=1, clusterMax=4, clusterRadius=4, spacing=2.2,
    scaleMin=1.15, scaleMax=1.9, lodEnds=[8, 18, 80])
add('tall_yucca', 'mojave_yucca', densityWash=0.4, densityPlain=0.6, innerRadius=7.4, outerRadius=110, clusterMin=1, clusterMax=3, clusterRadius=3, spacing=3.5,
    scaleMin=1.0, scaleMax=1.75, lodEnds=[8, 30, 150])
# Shrubs at the edge of the floor behind the visitor.
for shrub, x, z, scale, yaw in (('Gold', 5.6, -7.2, 1.35, 20), ('Bursage', 6.3, -6.7, 1.2, 200), ('Straw', 1.7, -6.75, 1.0, 75), ('Sage', 2.3, -6.6, 0.9, 310)):
    fixed.append({'species': 'back_shrub', 'asset': f'Shrub_{shrub}', 'x': x, 'z': z, 'scale': scale, 'yaw': yaw, 'lodEnds': [16, 36, 200], 'cull': 200, 'rock': False})
# The tall skirted yucca at the front left, a landmark close by.
fixed.append({'species': 'landmark_yucca', 'asset': 'Yucca_B', 'x': -5.9, 'z': 7.0, 'scale': 1.25, 'yaw': 30, 'lodEnds': [11, 30, 150], 'cull': 150, 'rock': False})
add('more_grass', 'galleta_grass', densityWash=16, densityPlain=18, innerRadius=6.3, outerRadius=22, clusterMin=3, clusterMax=9, clusterRadius=1.6, spacing=0.4,
    otherSpacing=0.25, scaleMin=0.7, scaleMax=1.6, lodEnds=[9, 40])
add('more_cholla', 'cholla', densityWash=0.1, densityPlain=0.4, innerRadius=8, outerRadius=70, scaleMin=0.9, scaleMax=1.5, lodEnds=[7, 20, 80])
# Low shrubs, build_mojave_shrubs.py: thick close by, single cards further out, thinning towards the horizon. In groups
# with bare ground between them.
for i, (inner, outer, plain, wash) in enumerate(((6.3, 13, 130, 170), (7.0, 30, 58, 110), (30, 80, 30, 40), (80, 130, 16, 18), (130, 195, 10, 10))):
    rules.append(dict(BY_NAME['creosote'], species=f'low_shrubs_{i}', assets=['Shrub_Bursage', 'Shrub_Sage', 'Shrub_Gold', 'Shrub_Straw'],
                      weights=[0.42, 0.24, 0.16, 0.18], densityWash=wash, densityPlain=plain, innerRadius=inner, outerRadius=outer, clusterMin=3, clusterMax=11,
                      clusterRadius=(1.8, 2.6, 5, 5, 5)[i], spacing=(0.4, 0.5, 0.55, 0.55, 0.55)[i], otherSpacing=0.22, scaleMin=(0.45, 0.45, 0.5, 0.45, 0.35)[i], scaleMax=(1.6, 1.6, 1.5, 1.2, 0.85)[i], tiltMax=4, sinkMetres=0.04,
                      lodEnds=[16, 36, 200], cull=200, low=True))
# Ankle-high tufts on the teleport floor itself and between the first shrubs, so the floor has no edge: only to look at, without a collider, none within 2.6 m of the standing spot.
rules.append(dict(rules[-1], species='floor_tufts', assets=['Tuft_A', 'Tuft_B', 'Tuft_C', 'Tuft_D'], densityWash=1500, densityPlain=1500, innerRadius=2.6, outerRadius=8.6,
                  clusterMin=14, clusterMax=44, clusterRadius=0.45, weights=[0.36, 0.26, 0.22, 0.16], spacing=0.055, otherSpacing=0.055, scaleMin=0.25, scaleMax=1.15,
                  sinkMetres=0.005, lodEnds=[200], floor=True))
rules.append(dict(rules[-1], species='floor_tufts_single', densityWash=700, densityPlain=700, clusterMin=1, clusterMax=4, clusterRadius=0.5))
# Broken twigs lying flat on the floor, at most a hand long; only to look at.
rules.append(dict(BY_NAME['cobbles'], species='floor_litter', assets=['Twig_A', 'Twig_B', 'Twig_C'], weights=[0.45, 0.3, 0.25], densityWash=130, densityPlain=130,
                  innerRadius=2.6, outerRadius=7.2, clusterMin=1, clusterMax=5, clusterRadius=0.5, spacing=0.12, otherSpacing=0.02, scaleMin=0.1, scaleMax=0.3,
                  tiltMax=2, sinkMin=0.15, sinkMax=0.3, lodEnds=[0.5, 1, 25], floor=True))
# Loose pebbles on the teleport floor, 1.5 to 4.5 cm wide (scale is the width in metres), half sunk, without a collider; none within 1.5 m of the standing spot.
rules.append(dict(BY_NAME['pebbles'], species='floor_pebbles', weights=[0, 0, 0, 0, 0, 0, 0, 0.06, 0.06, 0.44, 0.44],
                  densityWash=2300, densityPlain=2300, innerRadius=1.5, outerRadius=7.5, clusterMin=3, clusterMax=46,
                  clusterRadius=0.6, spacing=0.025, otherSpacing=0.03, scaleMin=0.01, scaleMax=0.048, tiltMax=12, sinkMin=0.25, sinkMax=0.5, lodEnds=[0.5, 2.6, 25], floor=True))

# The Joshua trees are what the visitor looks at: each keeps its fuller model a little longer.
# None becomes a flat card: a tree 80 m away still stands out against the plain, and the card was paler than its neighbours.
# Creosote and yucca keep their lighter model through the middle distance, where a card shows its fold; low shrubs their three crossed cards.
for r in rules + fixed:
    if r['species'].startswith('joshua_'):
        r['lodEnds'] = [26, 600]
    elif r['species'].startswith(('creosote', 'tall_creosote')) and 'far' not in r['species']:
        r['lodEnds'] = [r['lodEnds'][0], 34] + r['lodEnds'][2:]
    elif 'yucca' in r['species']:
        r['lodEnds'] = [r['lodEnds'][0], 40] + r['lodEnds'][2:]
    elif r['species'].startswith('low_shrubs'):
        r['lodEnds'] = [14, 50, 200]

# No dark basalt among the stones: on pale sand, and black in the shade, it reads as holes.
for r in rules:
    r['weights'] = [round(w * (0 if 'Basalt' in a else 1), 3) for a, w in zip(r['assets'], r['weights'])]

cob = json.load(open(COBBLES))
items = cob['cobbles'] if isinstance(cob, dict) else cob
wash_cobbles = [{'x': c['x'], 'y': c['y'], 'z': c['z'], 'scale': c['scale'], 'yaw': c['yaw']} for c in items]
json.dump({'note': 'Generated by Tools/Art/convert_flora_rules.py from the agents\' files; edit those and run it again.',
           'rules': rules, 'fixed': fixed, 'washCobbles': wash_cobbles}, open(OUT, 'w'), indent=1)
print(len(rules), 'rules,', len(fixed), 'fixed,', len(wash_cobbles), 'wash cobbles ->', OUT)
for r in rules:
    print(f"  {r['species']:15} {r['innerRadius']:6.2f}-{r['outerRadius']:6.1f} m  wash {r['densityWash']} plain {r['densityPlain']}  lods {r['lodEnds']}")
