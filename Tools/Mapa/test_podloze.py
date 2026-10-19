"""Podłoże odsłaniane ruchem kępy: prawdziwe ROI 074/075 z płotem plot-8 i syntetyczne grupy."""
import unittest

import numpy as np
from scipy import ndimage

import buduj
from common import TOOLS


def jasnosc(bgr):
    return (0.114 * bgr[..., 0] + 0.587 * bgr[..., 1] + 0.299 * bgr[..., 2]).astype(np.float64)


class PodlozeOdslonieciaTests(unittest.TestCase):
    def setUp(self):
        d = np.load(TOOLS / 'Fixtures/podloze074.npz')
        self.src, self.lab, self.grupy = d['source'], d['labels'], d['grupy']
        self.nazwy = d['nazwy'].tolist()
        self.gmask = {'sciezka': d['sciezka'], 'woda': d['woda']}

    def grupa(self, nazwa):
        return int(self.grupy[self.nazwy.index(nazwa) + 1])

    def test_static_ground_and_determinism(self):
        a = buduj.ground_layer(self.src, self.lab, self.gmask, self.grupy)
        b = buduj.ground_layer(self.src, self.lab, self.gmask, self.grupy)
        np.testing.assert_array_equal(a, b)
        known = self.lab == 0
        np.testing.assert_array_equal(a[known], self.src[known])  # złożenie statyczne nadal max 0
        self.assertEqual(self.grupa('drzewo-iglaste-074'), self.grupa('drzewo-iglaste-075'))

    def test_strip_next_to_fence_continues_fence_not_bright_class_tone(self):
        """Przyczyna kremowego śladu 074: pod brzegiem korony przy płocie stał jasny ton trawy."""
        stare = buduj.ground_layer(self.src, self.lab, self.gmask)
        nowe = buduj.ground_layer(self.src, self.lab, self.gmask, self.grupy)
        G = self.grupy[self.lab]
        G[self.lab == 0] = 0
        pine, fence = G == self.grupa('drzewo-iglaste-074'), G == self.grupa('plot-8')
        pas = pine & (ndimage.distance_transform_edt(~fence) <= 6)
        kontekst = fence & (ndimage.distance_transform_edt(~pine) <= 6)
        self.assertGreater(int(pas.sum()), 300)
        ctx = jasnosc(self.src)[kontekst].mean()
        przed, po = abs(jasnosc(stare)[pas].mean() - ctx), abs(jasnosc(nowe)[pas].mean() - ctx)
        self.assertGreater(przed, 50)          # V7: pas ~136 przy płocie ~75
        self.assertLess(po, przed * 0.65)      # po poprawce ~108 (pełny obraz 107,7)
        self.assertLess(po, 40)
        # Poza obiektami nic się nie zmienia.
        np.testing.assert_array_equal(nowe[G == 0], stare[G == 0])

    def test_group_segments_are_not_context_for_each_other(self):
        """Segment tej samej kępy rusza się razem z nią — nie może zabarwić pasa pod sąsiednim segmentem."""
        H, W = 90, 120
        img = np.zeros((H, W, 3), np.uint8)
        img[:] = (60, 180, 120)                     # trawa
        lab = np.zeros((H, W), np.int32)
        lab[20:70, 30:60] = 1
        lab[20:70, 60:90] = 2
        img[lab == 1] = (40, 110, 40)
        img[lab == 2] = (30, 30, 220)               # czerwony drugi segment
        gmask = {'sciezka': np.zeros((H // 3, W // 3), bool), 'woda': np.zeros((H // 3, W // 3), bool)}
        jedna = buduj.ground_layer(img, lab, gmask, np.array([0, 1, 1], np.int32))
        osobne = buduj.ground_layer(img, lab, gmask, np.array([0, 1, 2], np.int32))
        brzeg = (slice(25, 65), slice(55, 60))      # pas segmentu 1 przy segmencie 2
        czerwien = lambda g: float(g[brzeg][..., 2].astype(np.float64).mean() - g[brzeg][..., 1].mean())
        self.assertLess(czerwien(jedna), 0)         # wspólna kępa: kontekst to trawa
        self.assertGreater(czerwien(osobne), 0)     # osobny obiekt za kępą: pas go kontynuuje
        np.testing.assert_array_equal(jedna[lab == 0], img[lab == 0])


    def test_photo_edge_rows_keep_class_fill_for_forest_seam(self):
        """las.py przedłuża ostatni wiersz podłoża w las: przy krawędzi zdjęcia bez kontynuacji sąsiada."""
        H, W = 120, 90
        img = np.zeros((H, W, 3), np.uint8)
        img[:] = (60, 180, 120)
        lab = np.zeros((H, W), np.int32)
        lab[60:, 20:50] = 1                          # drzewo dotyka dolnej krawędzi
        lab[60:, 50:56] = 2                          # ciemny sąsiad (obrys) obok
        img[lab == 1] = (40, 110, 40)
        img[lab == 2] = (90, 60, 10)
        gmask = {'sciezka': np.zeros((H // 3, W // 3), bool), 'woda': np.zeros((H // 3, W // 3), bool)}
        stare = buduj.ground_layer(img, lab, gmask)
        nowe = buduj.ground_layer(img, lab, gmask, np.array([0, 1, 2], np.int32))
        np.testing.assert_array_equal(nowe[-24:], stare[-24:])
        self.assertFalse(np.array_equal(nowe[60:80], stare[60:80]))

    def test_aa_ring_moves_with_sprite_and_ground_below_has_no_outline(self):
        """Duchy obrysu: ciemny AA konturu leżący na podłożu jedzie ze sprite'em, a podłoże pod nim
        kontynuuje trawę. Teksele pierścienia, których sprite nie pokrywa, zostają pikselem zdjęcia."""
        H, W = 150, 150                              # obiekt dalej niż ODSL_KRAWEDZ od krawędzi zdjęcia
        img = np.zeros((H, W, 3), np.uint8)
        img[:] = (60, 180, 120)
        lab = np.zeros((H, W), np.int32)
        lab[55:95, 55:95] = 1
        img[lab == 1] = (40, 110, 40)
        ring = (ndimage.distance_transform_edt(lab == 0) <= 2) & (lab == 0)
        img[ring] = (20, 25, 20)                     # ciemny obrys poza segmentacją
        gmask = {'sciezka': np.zeros((H // 3, W // 3), bool), 'woda': np.zeros((H // 3, W // 3), bool)}
        wl = buduj.pierscien_aa(lab)
        self.assertTrue((wl[ring] == 1).all())
        pokryte = wl.copy()
        pokryte[:, :75] = 0                          # lewej połowy sprite nie pokrywa (np. przycięta alfa)
        g = buduj.ground_layer(img, lab, gmask, np.array([0, 1], np.int32), pokryte)
        prawy, lewy = ring & (pokryte == 1), ring & (pokryte == 0)
        self.assertGreater(float(jasnosc(g)[prawy].mean()), 120)   # pod obrysem trawa, nie ciemny ślad
        np.testing.assert_array_equal(g[lewy], img[lewy])
        dalej = (lab == 0) & (pokryte == 0)
        np.testing.assert_array_equal(g[dalej], img[dalej])


if __name__ == '__main__':
    unittest.main()
