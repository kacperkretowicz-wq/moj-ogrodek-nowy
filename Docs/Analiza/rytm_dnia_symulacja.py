# -*- coding: utf-8 -*-
"""Rytm dnia (23.10.2026): świeży plon, dojrzała roślina bez kary za czekanie i prezent dnia — symulacja przed/po.

Model gracza i reguły: Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/symulacja.py (port 1:1 C#, seed 31051987), gracz
„z wizytami”: Docs/Analiza/krzywa_cen_symulacja.py. Warianty:
  przed     : dziś — dojrzała roślina dalej schnie i zbiera stres (podlać jej nie można), jakość spada przy czekaniu;
  bez kary  : dojrzała roślina czeka bez schnięcia i stresu (GardenCultivationClock.Advance pomija ją w kroku);
  świeży≥60 : + jeden stopień jakości, gdy zbiór najwyżej 2 h po dojrzeniu, tylko gatunki rosnące ≥ 60 min;
  świeży    : jak wyżej dla wszystkich gatunków (porównanie, niewdrożone);
  + prezent : świeży≥60 + prezent dnia przy każdej wizycie co ≥ 20 h od poprzedniego, od rozdziału 1 Kroniki:
              15 + 5·min(stopień, 10) monet i 2 paczki nasion gatunku najczęstszego na rabatach (GardenDailyGift). W grze prezent jest przy powrocie do ogrodu; tu przy pierwszej akcji po 20 h, więc gracz
              aktywny (jedna sesja 4 h) dostaje jeden prezent zaraz po rozdziale 1 — to górna granica.
Wszyscy gracze podlewają według podpowiedzi (NeedsWater), także „z wizytami” (w krzywa_cen_symulacja podlewali zawsze).

Uruchom: PYTHONUTF8=1 python Docs/Analiza/rytm_dnia_symulacja.py   (pisze rytm_dnia_symulacja.json obok)
"""
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[0] / 'Evidence' / 'Zestaw-2026-10-19' / 'audyt-logiki'))
sys.path.insert(0, str(HERE))
import symulacja as S  # noqa: E402
from silnik import RULES, STEP_MS, FALLBACK, GIFT_MIN, step_moisture, step_stress, growth_rate, roll_harvest  # noqa: E402
from krzywa_cen_symulacja import Wizyty  # noqa: E402

SWIEZY_OKNO_S = 2 * 3600
SWIEZY_PROG_MIN = 60
PREZENT_CO_S = 20 * 3600
WYZEJ = {'weak': 'plain', 'plain': 'fine', 'fine': 'grand', 'grand': 'grand'}

WARIANTY = {
    'przed': dict(bez_kary=False, swiezy=None, prezent=False),
    'bez kary': dict(bez_kary=True, swiezy=None, prezent=False),
    'świeży≥60': dict(bez_kary=True, swiezy=SWIEZY_PROG_MIN, prezent=False),
    'świeży': dict(bez_kary=True, swiezy=0, prezent=False),
    'świeży≥60 + prezent': dict(bez_kary=True, swiezy=SWIEZY_PROG_MIN, prezent=True),
}


def rytm(klasa):
    class Rytm(klasa):
        def ustaw(self, wariant):
            self.w = WARIANTY[wariant]
            self.swieze = 0
            self.prezenty = 0
            self.prezent_t = None
            return self

        def step(self):
            dt = STEP_MS / 3600000.0
            hour = (10 + self.t / 3600.0) % 24
            for b in self.beds:
                if not b['planted']:
                    continue
                if self.w['bez_kary'] and b['growth'] >= 1:
                    continue
                r = RULES[b['species']]
                b['moisture'] = step_moisture(b['moisture'], r['dryRate'], FALLBACK, hour, dt)
                b['stress'], b['stressTotal'], b['kind'] = step_stress(b['stress'], b['stressTotal'], b['kind'], b['moisture'], r['moistureMin'], r['moistureMax'], dt)
                rate = growth_rate(b['moisture'], r['moistureMin'], r['moistureMax'], r['sun'], FALLBACK)
                minutes = GIFT_MIN if b['gift'] else r['growMinutes']
                if b['growth'] < 1:
                    b['growth'] = min(1, b['growth'] + (dt * 60 * rate) / minutes)
                    if b['growth'] >= 1:
                        b['ready_t'] = self.t + 5
            self.t += 5

        def harvest(self, b):
            r = RULES[b['species']]
            n, q = roll_harvest(S.SEED, b['cycle'], r['yieldMin'], r['yieldMax'], r['tolerance'], b['stressTotal'])
            prog = self.w['swiezy']
            if prog is not None and r['growMinutes'] >= prog and b.get('ready_t') is not None and self.t - b['ready_t'] <= SWIEZY_OKNO_S:
                q = WYZEJ[q]
                self.swieze += 1
            b['ready_t'] = None
            self.lots[(b['species'], q)] = self.lots.get((b['species'], q), 0) + n
            self.harvests += 1
            if b['species'] not in self.harvested_species:
                self.harvested_species.append(b['species'])
            self.add_care(S.harvest_points(r['rarity']))
            self.record('harvest')
            if r['family'] == 'perennial':
                self.cycle += 1
                b.update(growth=.45, stress=0., stressTotal=0., kind=None, cycle=self.cycle, gift=False)
            else:
                b.update(planted=False, growth=0., gift=False)
            return n, q

        def prezent(self):
            if not self.w['prezent'] or self.chapter < 1:
                return
            if self.prezent_t is not None and self.t - self.prezent_t < PREZENT_CO_S:
                return
            # Nasiona gatunku, który gracz już uprawia (najczęstszy na rabatach). „Posadź” najpierw zużywa nasiona ze
            # Spiżarni, także innego gatunku, więc paczka obcego gatunku zajęłaby rabatę: losowy gatunek dał w 1. przebiegu
            # -14,5% monet w 4 h (róża 5 h zamiast tulipanów), szybki gatunek ≤ 60 min -15% u gracza „na noc”.
            licz = {}
            for b in self.beds:
                if self.can_grow(b['species']) and RULES[b['species']]['seedPrice'] > 0:
                    licz[b['species']] = licz.get(b['species'], 0) + 1
            if not licz:
                return
            sp = sorted(licz, key=lambda k: (-licz[k], k))[0]
            self.coins += 15 + 5 * min(self.level(), 10)
            self.seeds[sp] = self.seeds.get(sp, 0) + 2
            self.prezenty += 1
            self.prezent_t = self.t

        def water(self, b):
            # Wizyty z krzywa_cen_symulacja podlewają każdą rosnącą roślinę; w grze podpowiedź „Podlej” (NeedsWater).
            # Bez tego wieloletnia roślina, która czekała bez schnięcia, dostawała drugą dawkę i rosła w mokrej ziemi.
            if not S.needs_water(b['moisture'], RULES[b['species']]):
                return False
            return super().water(b)

        def act(self):
            self.prezent()
            super().act()
    return Rytm


def przebieg(gra, minuty):
    nastepny = 0
    while gra.t <= minuty * 60:
        if gra.t >= nastepny:
            gra.act()
            nastepny = gra.t + gra.reakcja
        gra.step()
    s = gra.snapshot()
    return dict(monety=s['monety'], stopien=s['stopien'], zbiory=s['zbiory'], rabaty=s['rabaty'], rozdzial=s['rozdzial'],
                sprzedane=gra.sold, swieze=gra.swieze, prezenty=gra.prezenty)


def scenariusze():
    G, W = rytm(S.Gra), rytm(Wizyty)
    return [
        ('samouczek, reakcja 20 s, 4 h', lambda: G('samouczek', 20), 240),
        ('sprytny, reakcja 20 s, 4 h', lambda: G('sprytny', 20), 240),
        ('wizyty co 1 h, 24 h', lambda: W(1), 24 * 60),
        ('wizyty co 3 h, 48 h', lambda: W(3), 48 * 60),
        ('wizyty co 8 h (noc), 72 h', lambda: W(8), 72 * 60),
        ('wizyty co 24 h, 7 dni', lambda: W(24), 7 * 24 * 60),
    ]


def main():
    wynik = {}
    for nazwa, gra, minuty in scenariusze():
        wynik[nazwa] = {}
        baza = None
        print(nazwa)
        for wariant in WARIANTY:
            r = przebieg(gra().ustaw(wariant), minuty)
            wynik[nazwa][wariant] = r
            baza = baza or r
            zmiana = (r['monety'] - baza['monety']) / max(1, baza['monety']) * 100
            print(f"  {wariant:<22} monety {r['monety']:>6} ({zmiana:+5.1f}%) | sprzedane {r['sprzedane']:>6} | stopień {r['stopien']:>2} | "
                  f"zbiory {r['zbiory']:>4} (świeże {r['swieze']:>3}) | rabaty {r['rabaty']:>2} | prezenty {r['prezenty']} | {r['rozdzial']}")
    (HERE / 'rytm_dnia_symulacja.json').write_text(json.dumps(wynik, ensure_ascii=False, indent=1), encoding='utf-8')


if __name__ == '__main__':
    main()
