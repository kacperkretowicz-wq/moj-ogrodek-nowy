# -*- coding: utf-8 -*-
"""Czas rozdziałów Kroniki 1.0 (B1) na porcie symulacja.py. Wynik tylko na ekran: python3 -I kronika.py [GardenStorySource.json]

Gracz "kolekcjoner": jak samouczek, ale na pustej rabacie sadzi najpierw kwiat z prośby Haliny, potem odblokowany,
jeszcze niezebrany gatunek (najkrótszy). Prośby Haliny z jedną darmową wymianą na 30 min (decyzja B4), bukiet z 2 łodyg
i prezent dla Haliny, gdy zadanie tego chce, królik w deszczu co 2 h (decyzja B11), obsługa = 1 klient na wizytę (B11).
'samouczek' to gatunki rabat bez zmian (jak w symulacja.py) plus prośby Haliny.
"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import symulacja as S
from silnik import RULES, SOURCE_FLOWER_ORDER
FLOWERS = {'daisy','pansy','sunflower','marigold','chamomile','mint','tulip','daffodil','lavender','rose','hydrangea','peony','iris','sage','zinnia','dahlia','wild_rose','bellflower','carnation'}
SUPPORTED = {'plant','water','harvest','sell','serve','observe','order','bouquet','gift','drain','plots','dew','wisdom','species'}

class Kolekcjoner(S.Gra):
    def __init__(self, strategia, reakcja=20, halina=True, wymiana=True, pary=None):
        self.use_halina = halina; self.wymiana = wymiana; self.last_swap = -1e9; self.last_guest = -1e9
        self.bouquets = 0; self.gifts = 0; self.observed = 0; self.visits = 0
        super().__init__(strategia, reakcja)
    def wants(self, kind):
        if self.chapter >= len(S.STORY): return False
        for i, t in enumerate(S.STORY[self.chapter]['tasks']):
            if t['kind'] == kind and self.task_progress(i) < t['count']: return True
        return False
    def sell_all(self):
        sold = False
        for (sp, q), c in list(self.lots.items()):
            if c <= 0: continue
            if self.use_halina and self.order and self.order['item'] == sp: continue
            if sp in FLOWERS and (self.wants('bouquet') or self.wants('gift')) and self.inventory(sp) <= 3: continue
            total = S.unit_price(RULES[sp]['productPrice'], q) * c
            self.coins += total; self.lots[(sp, q)] = 0; self.sold += total; self.record('sell', total); sold = True
        if sold: self.visits += 1; self.served += 1; self.record('serve', 1)
    def take(self, sp, n):
        for q in ['weak', 'plain', 'fine', 'grand']:
            k = (sp, q); t = min(n, self.lots.get(k, 0)); self.lots[k] = self.lots.get(k, 0) - t; n -= t
    def extras(self):
        # bukiet: 2 łodygi kwiatów
        while (self.wants('bouquet') or self.wants('gift')) :
            sp = next((f for f in FLOWERS if self.inventory(f) >= 2), None)
            if not sp: break
            self.take(sp, 2); self.bouquets += 1; self.record('bouquet')
            if self.wants('gift'): self.gifts += 1; self.record('gift')
            else: pass   # sprzedany bukiet: pomijamy cenę (mała)
        # królik w deszczu: co 2 h od ostatniego odbioru
        if self.wants('observe') and self.t - self.last_guest >= 7200:
            self.last_guest = self.t; self.observed += 1; self.record('observe'); self.coins += 12
    def halina(self):
        if not self.order: return
        if self.inventory(self.order['item']) < self.order['count'] and self.wymiana and self.t - self.last_swap >= 1800:
            self.new_order(); self.swaps += 1; self.last_swap = self.t
        if self.inventory(self.order['item']) >= self.order['count']:
            self.take(self.order['item'], self.order['count'])
            self.orders_done += 1; self.add_care(15); self.record('order'); self.coins += self.order['reward']
            self.new_order()
    def act(self):
        for b in self.beds:
            if b['planted'] and b['growth'] >= 1: self.harvest(b)
        if self.use_halina: self.halina()
        self.extras()
        self.sell_all()
        while self.can_claim(): self.claim()
        while self.buy_pair(): pass
        planted_now = {b['species'] for b in self.beds if b['planted']}
        for b in self.beds:
            if not b['planted']:
                o = self.order['item'] if (self.use_halina and self.order) else None
                if o and self.can_grow(o) and o not in planted_now and self.inventory(o) < self.order['count'] and (self.seeds.get(o, 0) > 0 or RULES[o]['seedPrice'] <= self.coins):
                    b['species'] = o
                elif self.s == 'kolekcjoner':
                    cands = [sp for sp in self.unlocked if self.can_grow(sp) and sp not in self.harvested_species and sp not in planted_now
                             and (self.seeds.get(sp, 0) > 0 or RULES[sp]['seedPrice'] <= self.coins)]
                    if cands:
                        b['species'] = min(cands, key=lambda sp: RULES[sp]['growMinutes'])
                    elif b['species'] not in ('daisy','radish','chives','tulip','cucumber'):
                        b['species'] = 'daisy'
                if self.plant(b): planted_now.add(b['species'])
        for b in self.beds:
            if b['planted'] and b['growth'] < 1 and S.needs_water(b['moisture'], RULES[b['species']]): self.water(b)

def run(story, strat, reakcja, godziny, **kw):
    S.STORY = story
    g = Kolekcjoner(strat, reakcja, **kw); nxt = 0; claims = {}; stuck = None
    while g.t <= godziny * 3600:
        if g.t >= nxt: g.act(); nxt = g.t + reakcja
        for i, c in enumerate(g.claimed): claims.setdefault(i + 1, round(g.t / 60))
        g.step()
    return claims, g

if __name__ == '__main__':
    path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(S.ROOT_REPO, 'Assets/Data/GardenStorySource.json')
    story = json.load(open(path, encoding='utf-8'))['chapters']
    for ch in story:
        bad = [t['kind'] for t in ch['tasks'] if t['kind'] not in SUPPORTED]
        if bad: print('NIEOBSŁUGIWANE', ch['id'], bad)
    konf = [('kolekcjoner', 20, 48, {}), ('kolekcjoner', 120, 48, {}), ('kolekcjoner', 600, 72, {}), ('kolekcjoner', 3*3600, 120, {}), ('samouczek', 20, 48, {}), ('samouczek', 3*3600, 168, {})]
    for strat, r, h, kw in konf:
        claims, g = run(story, strat, r, h, **kw)
        cur = story[g.chapter] if g.chapter < len(story) else None
        prog = '; '.join(f"{t['text']} {g.task_progress(i)}/{t['count']}" for i, t in enumerate(cur['tasks'])) if cur else 'koniec'
        print(f'== {strat} co {r}s, {h} h: rozdziały (min):', ' '.join(f'{k}:{v}' for k, v in claims.items()))
        print(f'   koniec: st.{g.level()} rabaty {len(g.beds)} gatunki {len(g.harvested_species)} zbiory {g.harvests} prośby {g.orders_done} wizyty {g.visits} bukiety {g.bouquets} królik {g.observed} | rozdz. {g.chapter+1}: {prog}')
