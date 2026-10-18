"""Fizyczne sylwetki 086 i 050/051 na prawdziwych ROI: własność pikseli, guardy, alfa sąsiadów, kępa i stopa."""
import copy
import unittest
from unittest.mock import patch

import numpy as np

import kepy
import sylwetki
from common import TOOLS, load_json


class SylwetkiTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = dict(np.load(TOOLS / 'Fixtures/sylwetki086_050.npz'))
        cls.rules = load_json(TOOLS / 'sylwetki.json')

    def only(self, name):
        """Fixture ROI obejmuje fragmenty sąsiednich drzew: testujemy jedną regułę naraz."""
        wszystkie = sylwetki.reguly()
        return patch.object(sylwetki, 'reguly', lambda: {name: wszystkie[name]})

    def case(self, name):
        tag = name[-3:]
        x0, y0, x1, y1 = self.rules[name]['roi3']
        n = int(self.data['liczba'])
        meta = [{'id': f'fixture-{k}', 'box': [0, 0, 0, 0], 'podstawa': [0, 0]} for k in range(1, n + 1)]
        for k, identifier, box in zip(self.data[f'idx{tag}'], self.data[f'ids{tag}'], self.data[f'box{tag}']):
            meta[int(k) - 1] = {'id': str(identifier), 'box': [int(v) for v in box], 'podstawa': [0, 0]}
        img = np.zeros((y1, x1, 3), np.uint8)
        przed = np.zeros((y1, x1), np.int32)
        czyste = np.zeros((y1, x1), np.int32)
        img[y0:y1, x0:x1] = self.data[f'src{tag}']
        przed[y0:y1, x0:x1] = self.data[f'przed{tag}']
        czyste[y0:y1, x0:x1] = self.data[f'czyste{tag}']
        ids = {o['id']: k for k, o in enumerate(meta, 1)}
        return meta, img, przed, czyste, ids

    def test_086_keeps_pine_and_returns_front_leaves_rocks_and_bank(self):
        meta, img, przed, czyste, ids = self.case('drzewo-iglaste-086')
        with self.only('drzewo-iglaste-086'):
            out, raport = sylwetki.popraw(img, przed, czyste, meta, 3)
        r = self.rules['drzewo-iglaste-086']
        pine = [ids[i] for i in r['segmenty']]
        keep = sylwetki.reguly()['drzewo-iglaste-086'][1]
        x0, y0, x1, y1 = r['roi3']
        local = out[y0:y1, x0:x1]
        self.assertTrue(np.isin(local[keep], pine).all())
        self.assertFalse(np.isin(local[~keep], pine).any())
        self.assertEqual(raport['drzewo-iglaste-086']['texele'], 25395)
        leaves = ids['drzewo-lisciaste-207']
        # 207 przed: korona i pień sosny + liście drzewa z przodu; po: wyłącznie liście poza sylwetką.
        self.assertTrue(((czyste[y0:y1, x0:x1] == leaves) & keep).any())
        self.assertFalse((local[keep] == leaves).any())
        self.assertGreater(int((local == leaves).sum()), 8000)
        self.assertIn(int(out[2000, 2660]), pine)          # pień
        self.assertEqual(int(out[1880, 2725]), 0)          # kamienie przy rzece wracają do podłoża
        self.assertEqual(int(out[2010, 2715]), 0)          # półprzezroczysty brzeg rzeki
        self.assertNotIn(int(out[2050, 2600]), pine)       # liście drzewa z przodu
        # Poza ROI i źródło bez zmian.
        changed = out != czyste
        changed[y0:y1, x0:x1] = False
        self.assertFalse(changed.any())

    def test_050_takes_tip_and_trunk_but_leaves_remainders_to_donors(self):
        meta, img, przed, czyste, ids = self.case('drzewo-iglaste-050')
        with self.only('drzewo-iglaste-050'):
            out, _ = sylwetki.popraw(img, przed, czyste, meta, 3)
            allowed = sylwetki.dozwolone(przed, out, meta, 3)
        pine = [ids['drzewo-iglaste-050'], ids['drzewo-iglaste-051']]
        tip = ids['drzewo-lisciaste-082']
        self.assertEqual(int(czyste[770, 1305]), tip)       # czubek należał do liściastego 082
        self.assertIn(int(out[770, 1305]), pine)
        self.assertIn(int(out[1000, 1300]), pine)           # pień z krzewów 107/115
        self.assertGreater(int((out == tip).sum()), 0)      # reszta 082 (krzew) zostaje obiektem
        migr = (przed != out) & (out != 0)
        self.assertTrue((migr <= allowed).all())

    def test_guards_reject_changed_source_box_or_owner(self):
        meta, img, przed, czyste, ids = self.case('drzewo-iglaste-050')
        with self.only('drzewo-iglaste-050'):
            self._guards(meta, img, przed, czyste, ids)

    def _guards(self, meta, img, przed, czyste, ids):
        bad = img.copy()
        bad[700, 1200, 0] ^= 1
        with self.assertRaises(ValueError):
            sylwetki.popraw(bad, przed, czyste, meta, 3)
        meta2 = copy.deepcopy(meta)
        meta2[ids['drzewo-lisciaste-082'] - 1]['box'][0] += 1
        with self.assertRaises(ValueError):
            sylwetki.popraw(img, przed, czyste, meta2, 3)
        x0, y0 = self.rules['drzewo-iglaste-050']['roi3'][:2]
        stranger = przed.copy()
        stranger[770, 1305] = ids['drzewo-lisciaste-074'] if 'drzewo-lisciaste-074' in ids else 1
        with self.assertRaises(ValueError):
            sylwetki.popraw(img, stranger, czyste, meta, 3)
        with self.assertRaises(ValueError):
            sylwetki.popraw(img, przed, czyste, meta, 2)
        # Mapa testowa bez głównego segmentu reguły jest pomijana.
        other = [dict(o, id='x-' + o['id']) for o in meta]
        out, raport = sylwetki.popraw(img, przed, czyste, other, 3)
        self.assertEqual(raport, {})
        np.testing.assert_array_equal(out, czyste)

    def test_alpha_neighbours_do_not_carry_pine_and_segments_stay_inside(self):
        r = self.rules['drzewo-iglaste-052']
        keep = sylwetki.reguly()['drzewo-iglaste-052'][1]
        x0, y0 = r['roi3'][:2]
        alpha = np.full(keep.shape, 255, np.uint8)
        sylwetki.przytnij_alfe(alpha, 'drzewo-iglaste-053', x0, y0)
        np.testing.assert_array_equal(alpha > 0, keep)
        neighbour = np.full(keep.shape, 128, np.uint8)
        sylwetki.przytnij_alfe(neighbour, 'drzewo-lisciaste-107', x0, y0)
        # 107 sąsiaduje z obiema sosnami: zero w masce 052 i w nachodzącej masce 050, reszta nietknięta.
        r50 = self.rules['drzewo-iglaste-050']
        keep50 = sylwetki.reguly()['drzewo-iglaste-050'][1]
        union = keep.copy()
        ax0, ay0 = max(x0, r50['roi3'][0]), max(y0, r50['roi3'][1])
        ax1, ay1 = min(r['roi3'][2], r50['roi3'][2]), min(r['roi3'][3], r50['roi3'][3])
        union[ay0 - y0:ay1 - y0, ax0 - x0:ax1 - x0] |= keep50[ay0 - r50['roi3'][1]:ay1 - r50['roi3'][1], ax0 - r50['roi3'][0]:ax1 - r50['roi3'][0]]
        self.assertFalse(neighbour[union].any())
        self.assertTrue((neighbour[~union] == 128).all())

    def test_metadata_foot_and_closed_wind_cluster(self):
        meta = [{'id': i, 'podstawa': [0, 0]} for i in ('drzewo-iglaste-050', 'drzewo-iglaste-051', 'drzewo-lisciaste-082')]
        out = sylwetki.metadane(meta)
        self.assertEqual(out[0]['podstawa'], self.rules['drzewo-iglaste-050']['podstawa'])
        self.assertEqual(out[1]['podstawa'], out[0]['podstawa'])
        self.assertEqual(out[2]['podstawa'], [0, 0])
        # Zamknięta kępa: podobny sąsiad nie dołącza do drzewa, choć łączy go długa granica.
        L = np.zeros((40, 60), np.int32)
        L[5:35, 5:20], L[5:35, 20:35], L[5:35, 35:50] = 1, 2, 3
        obraz = np.zeros((40, 60, 3), np.uint8)
        obraz[L > 0] = (60, 140, 70)
        m = [{'id': f'drzewo-{k}', 'zrodlo': 'segmentacja', 'kategoria': 'drzewo_iglaste', 'box': [0, 0, 0, 0]} for k in (1, 2, 3)]
        otwarte = kepy.grupuj(L, obraz, m)
        self.assertEqual(len({v['kepa_wiatru'] for v in otwarte.values()}), 1)
        zamkniete = kepy.grupuj(L, obraz, m, zamkniete=[[1, 2]])
        self.assertEqual(zamkniete['drzewo-1']['kepa_wiatru'], zamkniete['drzewo-2']['kepa_wiatru'])
        self.assertNotEqual(zamkniete['drzewo-3']['kepa_wiatru'], zamkniete['drzewo-1']['kepa_wiatru'])

    def test_mask_files_are_guarded(self):
        for name, r in self.rules.items():
            mask = sylwetki.reguly()[name][1]
            self.assertEqual(int(mask.sum()), r['texele'])
            self.assertEqual(set(r['segmenty']) | set(r['dawcy']), set(r['obiekty']))
            self.assertFalse(set(r['segmenty']) & set(r['dawcy']))


if __name__ == '__main__':
    unittest.main()
