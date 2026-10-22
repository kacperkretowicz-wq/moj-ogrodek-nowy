# -*- coding: utf-8 -*-
"""Port 1:1 wzorów logiki "Mój Ogródek" (Unity C#) do Pythona — tylko do symulacji audytu.

Źródła (korzeń repo, cztery katalogi wyżej):
- GardenCultivationRules.cs  (StepMoisture, StepStress, GrowthRate, GrowthAfterStep, RollHarvest, ItemUnitPrice)
- GardenCultivationClock.cs  (kroki 5000 ms, pogoda zastępcza 18/0/8/45)
- EmberGardenRng.cs          (Mulberry32 + FNV-1a)
- GardenProgressionRules.cs / GardenProgressionSourceData.cs (poziomy, odblokowania, prezenty, premia L*5)
- NativeGarden.cs            (sadzenie, podlewanie +30, zbiór, punkty opieki, NeedsWater)
- GardenStall.cs, GardenNeighborOrders.cs, GardenExpansion.cs, GardenStory (Kronika)
"""
import math, json, re, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from katalog import cat as CATALOG, ROOT as ROOT_REPO

RULES = {c['id']: c for c in CATALOG}

# ---------------- RNG (EmberGardenRng.cs) ----------------
M32 = 0xFFFFFFFF
class Rng:
    def __init__(self, seed):
        self.state = (seed & M32) or 1
    def next(self):
        self.state = (self.state + 0x6d2b79f5) & M32
        t = self.state
        t = ((t ^ (t >> 15)) * (t | 1)) & M32
        t ^= (t + (((t ^ (t >> 7)) * (t | 61)) & M32)) & M32
        return ((t ^ (t >> 14)) & M32) / 4294967296.0
    def int(self, lo, hi):
        return int(math.floor(lo + self.next() * (hi - lo + 1)))
    def pick(self, lst):
        return lst[int(math.floor(self.next() * len(lst)))]

def hash_string(text):
    h = 2166136261
    for ch in text.encode('utf-16-le').decode('utf-16-le'):
        h = ((h ^ ord(ch)) * 16777619) & M32
    return h

# ---------------- reguły uprawy ----------------
WATER_DOSE, RAIN_GAIN, DRAIN_ABOVE, DRAIN_RATE, STRESS_MARGIN = 30, 18, 85, 4, 10
GIFT_MIN = .42
DEFAULT_MOIST = 20
STEP_MS = 5000
FALLBACK = (18, 0, 8, 45)   # temp, rain, wind, cloud
RAIN = (16, 1, 14, 82)

def evap_factor(temp):
    return max(.25, min(2.2, .35 + (temp - 5) / 25))

def growth_temp(temp):
    return .3 if temp < 2 else .65 if temp < 8 else 1 if temp <= 27 else .85 if temp <= 33 else .65

def growth_rate(moist, lo, hi, sun, w):
    temp, rain, wind, cloud = w
    wet = 1
    if moist < lo or moist > hi:
        wet = .15 if (moist < lo - STRESS_MARGIN or moist > hi + STRESS_MARGIN) else .5
    sunlight = 1
    sunny = cloud < 40 and rain == 0
    if sun == 'sun':
        sunlight = 1.1 if sunny else (.9 if cloud >= 70 else 1)
    if sun == 'half' and sunny and temp > 28:
        sunlight = .85
    return wet * growth_temp(temp) * sunlight

def step_moisture(moist, dry, w, hour, dt):
    temp, rain, wind, cloud = w
    night = hour < 6 or hour >= 21
    ev = dry * evap_factor(temp) * (1 + min(.5, wind / 100)) * (.75 if cloud >= 70 else 1) * (.6 if night else 1)
    r = rain if rain > 0 else 0
    v = moist - ev * dt + r * RAIN_GAIN * dt
    if v > DRAIN_ABOVE:
        v -= DRAIN_RATE * dt
    return max(0, min(100, v))

def step_stress(stress, total, kind, moist, lo, hi, dt):
    out = 'dry' if moist < lo - STRESS_MARGIN else 'wet' if moist > hi + STRESS_MARGIN else None
    if out:
        return stress + dt, total + dt, out
    return (max(0, stress - dt * 2) if stress > 0 else stress), total, kind

def quality_for_roll(stress_total, roll):
    if stress_total < 1:
        return 'grand' if roll < .25 else 'fine' if roll < .7 else 'plain'
    return 'fine' if roll < .35 else 'plain'

def roll_harvest(seed, cycle, ymin, ymax, tol, stress_total):
    rng = Rng(hash_string(f"{seed}:{cycle}:harvest"))
    count = rng.int(ymin, ymax)
    q = 'plain' if stress_total > tol / 2 else quality_for_roll(stress_total, rng.next())
    return count, q

QMULT = {'weak': .6, 'plain': 1, 'fine': 1.3, 'grand': 1.7}
def unit_price(base, q):
    return max(1, math.floor(base * QMULT[q] + .5))

def needs_water(moist, r):
    return moist < r['moistureMin'] or (moist < r['moistureMin'] + STRESS_MARGIN and moist + WATER_DOSE <= r['moistureMax'])

# ---------------- progresja ----------------
src = open(os.path.join(ROOT_REPO, 'Assets/Scripts/GardenProgressionSourceData.cs'), encoding='utf-8').read()
LEVELS = [(int(a), int(b)) for a, b in re.findall(r'new GardenWisdomLevel\((\d+), (\d+),', src)]
SPECIES = []
for m in re.finditer(r'new GardenSpeciesUnlock\("([^"]+)", "[^"]+", "(\w+)", (\d+), (\d+), (true|false), (\d+), (true|false), (true|false)\)', src):
    SPECIES.append(dict(id=m.group(1), group=m.group(2), harvests=int(m.group(3)), level=int(m.group(4)),
                        greenhouse=m.group(5) == 'true', dew=int(m.group(6)), storyOnly=m.group(7) == 'true', supported=m.group(8) == 'true'))
SPECIES_D = {s['id']: s for s in SPECIES}

def wisdom_level(points):
    idx = 0
    while idx + 1 < len(LEVELS) and points >= LEVELS[idx + 1][1]:
        idx += 1
    return LEVELS[idx][0]

def gift(level):
    return {2: 'basil', 4: 'zinnia', 6: 'bellflower', 8: 'carnation', 10: 'sage', 12: 'lucky_bamboo', 14: 'fig', 16: 'sapphire_iris', 18: 'silver_edelweiss', 20: 'tree_of_life'}.get(level)

def plantable_gift(intended, unlocked):
    def can_plant(sp):
        s = SPECIES_D.get(sp)
        return s is not None and s['supported'] and not s['greenhouse'] and not s['storyOnly'] and s['dew'] == 0 and sp in RULES and sp in unlocked
    if intended is None: return None
    if can_plant(intended): return intended
    return next((sp for sp in reversed(unlocked) if can_plant(sp)), None)

def eligible(s, harvests, level):
    return (not s['storyOnly']) and s['harvests'] < 900 and (harvests >= s['harvests'] or (s['level'] > 1 and level >= s['level']))

def harvest_points(rarity):
    return 25 if rarity == 'mythic' else 14 if rarity == 'exotic' else 8 if rarity == 'rare' else 4

def expansion_price(count):
    return 40 + max(0, count - 6) * 20

# Pary rabat na mapie (scena MapaOgrodu: m01, m04, m10, m13, m15)
PAIRS = [(6, 1), (8, 4), (10, 7), (12, 13), (14, 15)]   # (liczba rabat przed zakupem, stopień)

def order_reward(price, count):
    return int(math.floor(max(1, price) * count * 1.6 + .5)) + 2

SOURCE_FLOWER_ORDER = ["daisy", "pansy", "sunflower", "tulip", "lavender", "rose"]
WISHES = ["na stół dla wnuków", "do wazonu w kuchni", "dla koleżanki z klubu", "na parapet", "na niedzielę", "dla sąsiada z naprzeciwka"]

def new_order(seed, seq, pool):
    rng = Rng(hash_string(f"{seed}:order:{seq}"))
    remaining = rng.next() * len(pool) * 3
    pick = pool[0]
    for f in pool:
        remaining -= 3
        if remaining <= 0:
            pick = f
            break
    count = rng.int(2, 3)
    return dict(id=seq, item=pick, count=count, reward=order_reward(RULES[pick]['productPrice'], count), wish=rng.pick(WISHES))

STORY = json.load(open(os.path.join(ROOT_REPO, 'Assets/Data/GardenStorySource.json'), encoding='utf-8'))['chapters']
STATE_KINDS_MAPPED = {'plots', 'dew', 'wisdom', 'species'}   # GardenStory.TaskProgress:85
