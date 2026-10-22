# -*- coding: utf-8 -*-
"""Symulacja pierwszych minut gry "Mój Ogródek" na mapie (nowy profil), wg portu silnik.py.

Model gracza: co `reakcja` sekund patrzy na ogród i wykonuje dostępne akcje (jak dymek MapaGra.Nastepna):
  zbierz dojrzałe -> sprzedaj na straganie (każda partia = 1 transakcja) -> posadź puste -> podlej, gdy NeedsWater
  -> odbierz rozdział Kroniki -> kup parę rabat przy tabliczce, gdy stać i stopień pozwala.
Strategie:
  'samouczek'   : szybkie gatunki startu mapy (tulip, daisy, tulip, radish, pansy, daisy), nowe rabaty = daisy.
  'sprytny'     : gracz zmienia gatunek pustych rabat na najlepszy odblokowany szybki gatunek (Zmień gatunek, karta 5).
  'sprytny+halina': jak wyżej + realizuje prośby Haliny; bezpłatna wymiana najwyżej raz na 30 min.
Czas: start o 10:00 lokalnie (dzień), pogoda zastępcza 18°C bez deszczu (GardenCultivationClock.FallbackWeather).
"""
import math, sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from silnik import *

SEED = 31051987   # UnityGardenSave.seed stanu autorskiego. Od B8 nowy profil gracza losuje własny seed (NativeGarden.Awake),
                  # stały 31051987 zostaje w profilu walidacyjnym (testy, MapaScenariusz, *Evidence) — tu jako powtarzalna próbka.

class Gra:
    def __init__(self, strategia, reakcja=20):
        self.s = strategia; self.reakcja = reakcja
        self.coins = 120; self.care = 0; self.wisdom = 0; self.harvests = 0; self.dew = 0
        self.cycle = 7   # ResetState+Ensure przydzieliło cycleId 1..6 sześciu (wtedy jeszcze posadzonym) rabatom
        self.unlocked = ["rose", "daisy", "sunflower", "lavender", "pansy", "tulip", "radish"]
        self.harvested_species = []
        self.celebrated = 1
        self.tutorial_gift = False
        self.seeds = {}; self.lots = {}   # (species, quality) -> count
        self.beds = []
        for i, sp in enumerate(["tulip", "daisy", "tulip", "radish", "pansy", "daisy"]):
            self.beds.append(dict(species=sp, planted=False, growth=0., moisture=24 if i % 2 == 0 else 42,
                                  stress=0., stressTotal=0., kind=None, cycle=0, gift=False))
        self.chapter = 0; self.progress = [0, 0, 0]; self.claimed = []
        self.order_seq = 0; self.order = None; self.orders_done = 0; self.swaps = 0; self.next_swap = 0
        self.served = 0; self.sold = 0
        self.t = 0.0; self.log = []; self.events = []
        self.advance_progression(announce=False)
        self.new_order()

    # --- pomocnicze ---
    def level(self): return wisdom_level(self.wisdom + self.care)
    def can_grow(self, sp):
        s = SPECIES_D.get(sp)
        return s is not None and s['supported'] and sp in RULES and sp in self.unlocked
    def add_care(self, p): self.care += p; self.advance_progression()
    def advance_progression(self, announce=True):
        lvl = self.level()
        for s in SPECIES:
            if s['supported'] and s['id'] not in self.unlocked and eligible(s, self.harvests, lvl):
                self.unlocked.append(s['id']); self.events.append((self.t, 'odkryto ' + s['id']))
        if lvl > self.celebrated:
            bonus = sum(L * 5 for L in range(self.celebrated + 1, lvl + 1))
            for L in range(self.celebrated + 1, lvl + 1):
                g = plantable_gift(gift(L), self.unlocked)
                if g: self.seeds[g] = self.seeds.get(g, 0) + 1
            self.coins += bonus; self.celebrated = lvl
            self.events.append((self.t, f'awans na stopień {lvl} (+{bonus} monet)'))
    def record(self, kind, amount=1):
        if self.chapter >= len(STORY): return
        ch = STORY[self.chapter]
        for i, task in enumerate(ch['tasks']):
            if task['stateCheck'] or task['kind'] != kind: continue
            self.progress[i] = min(task['count'], self.progress[i] + amount)
    def task_progress(self, i):
        task = STORY[self.chapter]['tasks'][i]
        if not task['stateCheck']: return self.progress[i]
        k = task['kind']
        actual = len(self.beds) if k == 'plots' else self.dew if k == 'dew' else self.level() if k == 'wisdom' else len(self.harvested_species) if k == 'species' else 0
        return min(actual, task['count'])
    def can_claim(self):
        if self.chapter >= len(STORY): return False
        ch = STORY[self.chapter]
        return all(self.task_progress(i) >= t['count'] for i, t in enumerate(ch['tasks']))
    def claim(self):
        ch = STORY[self.chapter]
        self.claimed.append(ch['id']); self.chapter += 1
        self.progress = [0] * (len(STORY[self.chapter]['tasks']) if self.chapter < len(STORY) else 0)
        r = ch['reward']; self.wisdom += r.get('wisdom', 0); self.dew += r.get('dew', 0); self.coins += r.get('coins', 0)
        self.events.append((self.t, f"Kronika: odebrano '{ch['title']}' (+{r.get('coins',0)} monet, +{r.get('wisdom',0)} Mądrości)"))
        self.advance_progression()
    def new_order(self):
        pool = [f for f in SOURCE_FLOWER_ORDER if self.can_grow(f)]
        self.order_seq += 1
        self.order = new_order(SEED, self.order_seq, pool)
    def inventory(self, sp): return sum(c for (s, q), c in self.lots.items() if s == sp)

    # --- symulacja czasu (GardenCultivationClock.Advance, krok 5 s) ---
    def step(self):
        dt = STEP_MS / 3600000.0
        hour = (10 + self.t / 3600.0) % 24
        w = FALLBACK
        for b in self.beds:
            if not b['planted']: continue
            r = RULES[b['species']]
            b['moisture'] = step_moisture(b['moisture'], r['dryRate'], w, hour, dt)
            b['stress'], b['stressTotal'], b['kind'] = step_stress(b['stress'], b['stressTotal'], b['kind'], b['moisture'], r['moistureMin'], r['moistureMax'], dt)
            rate = growth_rate(b['moisture'], r['moistureMin'], r['moistureMax'], r['sun'], w)
            minutes = GIFT_MIN if b['gift'] else r['growMinutes']
            if b['growth'] < 1: b['growth'] = min(1, b['growth'] + (dt * 60 * rate) / minutes)
        self.t += 5

    # --- akcje gracza ---
    def best_species(self):
        # zysk/minutę dla jednej rabaty (cena zwykła, średni plon, wieloletnie: odrost 55% czasu)
        best, val = None, -1
        for sp in self.unlocked:
            if sp not in RULES or not self.can_grow(sp): continue
            r = RULES[sp]
            if r['seedPrice'] > self.coins and self.seeds.get(sp, 0) == 0: continue
            y = (r['yieldMin'] + r['yieldMax']) / 2 * r['productPrice'] * 1.31
            per = r['growMinutes'] * (.55 if r['family'] == 'perennial' else 1)
            cost = 0 if r['family'] == 'perennial' else r['seedPrice']
            v = (y - cost) / per
            if v > val: best, val = sp, v
        return best
    def plant(self, b):
        sp = b['species']
        if not (self.can_grow(sp) and self.seeds.get(sp, 0) > 0):
            sp = next((s for s, n in self.seeds.items() if n > 0 and self.can_grow(s)), sp)
        if not self.can_grow(sp): return False
        if self.seeds.get(sp, 0) > 0: self.seeds[sp] -= 1
        else:
            if self.coins < RULES[sp]['seedPrice']: return False
            self.coins -= RULES[sp]['seedPrice']
        b['species'] = sp
        self.cycle += 1
        b.update(planted=True, growth=0., moisture=DEFAULT_MOIST, stress=0., stressTotal=0., kind=None, cycle=self.cycle)
        b['gift'] = (not self.tutorial_gift) and self.harvests == 0 and sp == 'daisy'
        if b['gift']: self.tutorial_gift = True
        self.add_care(2); self.record('plant')
        return True
    def water(self, b):
        if not b['planted'] or b['growth'] >= 1: return False
        before = b['moisture']; b['moisture'] = min(100, b['moisture'] + 30)
        if needs_water(before, RULES[b['species']]): self.add_care(2)
        self.record('water')
        return True
    def harvest(self, b):
        r = RULES[b['species']]
        n, q = roll_harvest(SEED, b['cycle'], r['yieldMin'], r['yieldMax'], r['tolerance'], b['stressTotal'])
        self.lots[(b['species'], q)] = self.lots.get((b['species'], q), 0) + n
        self.harvests += 1
        if b['species'] not in self.harvested_species: self.harvested_species.append(b['species'])
        self.add_care(harvest_points(r['rarity'])); self.record('harvest')
        if r['family'] == 'perennial':
            self.cycle += 1; b.update(growth=.45, stress=0., stressTotal=0., kind=None, cycle=self.cycle, gift=False)
        else:
            b.update(planted=False, growth=0., gift=False)
        return n, q
    def sell_all(self):
        served_visit = False
        for (sp, q), c in list(self.lots.items()):
            if c <= 0: continue
            if self.s.endswith('+halina') and self.order and self.order['item'] == sp: continue
            total = unit_price(RULES[sp]['productPrice'], q) * c
            self.coins += total; self.lots[(sp, q)] = 0
            self.sold += total; served_visit = True
            self.record('sell', total)
        if served_visit:
            self.served += 1; self.record('serve', 1)
    def halina(self):
        # Jedna bezpłatna wymiana na 30 minut; realizacja prośby nie resetuje tego terminu.
        if not self.order: return
        if self.inventory(self.order['item']) < self.order['count'] and self.t >= self.next_swap:
            have_any = any(self.inventory(f) >= 2 for f in SOURCE_FLOWER_ORDER)
            if have_any:
                self.new_order(); self.swaps += 1; self.next_swap = self.t + 1800
        if self.inventory(self.order['item']) >= self.order['count']:
            left = self.order['count']
            for q in ['weak', 'plain', 'fine', 'grand']:   # ConsumeCheapest
                k = (self.order['item'], q); take = min(left, self.lots.get(k, 0)); self.lots[k] = self.lots.get(k, 0) - take; left -= take
            self.orders_done += 1; self.add_care(15); self.record('order')
            self.coins += self.order['reward']
            self.events.append((self.t, f"Halina: {self.order['count']}x {self.order['item']} -> +{self.order['reward']} monet, +15 pkt"))
            self.new_order()
    def buy_pair(self):
        n = len(self.beds)
        if self.harvests == 0: return False
        for before, lvl in PAIRS:
            if n == before and self.level() >= lvl and self.coins >= expansion_price(n):
                self.coins -= expansion_price(n)
                for _ in range(2):
                    self.beds.append(dict(species='daisy', planted=False, growth=0., moisture=DEFAULT_MOIST, stress=0., stressTotal=0., kind=None, cycle=0, gift=False))
                self.record('plots', 2)
                self.events.append((self.t, f'kupiono parę rabat -> {len(self.beds)} rabat ({expansion_price(n)} monet)'))
                return True
        return False
    def act(self):
        for b in self.beds:
            if b['planted'] and b['growth'] >= 1: self.harvest(b)
        if self.s.endswith('+halina'): self.halina()
        self.sell_all()
        if self.can_claim(): self.claim()
        while self.buy_pair(): pass
        for b in self.beds:
            if not b['planted']:
                if self.s.startswith('sprytny'):
                    best = self.best_species()
                    if best: b['species'] = best
                elif self.s.startswith('stokrotki'):
                    b['species'] = 'daisy'
                self.plant(b)
        for b in self.beds:
            if b['planted'] and b['growth'] < 1 and needs_water(b['moisture'], RULES[b['species']]): self.water(b)

    def snapshot(self):
        lvl = self.level(); pts = self.wisdom + self.care
        ch = STORY[self.chapter] if self.chapter < len(STORY) else None
        tasks = ''
        if ch: tasks = '; '.join(f"{t['text']} {self.task_progress(i)}/{t['count']}" for i, t in enumerate(ch['tasks']))
        return dict(min=round(self.t / 60), monety=self.coins, pkt=pts, stopien=lvl, zbiory=self.harvests, rabaty=len(self.beds),
                    rozdzial=(ch['title'] if ch else 'koniec'), zadania=tasks, gatunki=len(self.harvested_species), prosby=self.orders_done)

def run(strategia, minuty=60, reakcja=20, punkty=(5, 10, 15, 20, 30, 45, 60, 90, 120, 180, 240)):
    g = Gra(strategia, reakcja)
    out = []
    next_act = 0
    total = minuty * 60
    while g.t <= total:
        if g.t >= next_act:
            g.act(); next_act = g.t + reakcja
        if any(abs(g.t - p * 60) < 2.5 for p in punkty if p <= minuty): out.append(g.snapshot())
        g.step()
    return g, out

if __name__ == '__main__':
    wyniki = {}
    for strat in ['samouczek', 'sprytny', 'sprytny+halina']:
        g, snaps = run(strat, minuty=240)
        wyniki[strat] = dict(snaps=snaps, events=[(round(t / 60, 1), e) for t, e in g.events])
        print('=' * 100); print('STRATEGIA', strat)
        for s in snaps:
            print(f"{s['min']:>4} min | monety {s['monety']:>5} | pkt {s['pkt']:>5} st. {s['stopien']:>2} | zbiory {s['zbiory']:>4} | rabaty {s['rabaty']:>2} | gatunki {s['gatunki']:>2} | prośby {s['prosby']:>3} | {s['rozdzial']}: {s['zadania']}")
        print('-- zdarzenia (pierwsze 40):')
        for t, e in wyniki[strat]['events'][:40]: print(f'   {t:>6} min  {e}')
    json.dump(wyniki, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'wyniki_symulacji.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
