"""Offline: python -m unittest discover -s Tools/Mapa -p test_kepy.py.

Testuje sąsiedztwo/kolor, wspólne parametry całego drzewa i zachowanie masek,
bez przebudowy atlasów ani uruchamiania Unity.
"""
import unittest

import numpy as np

from kepy import grupuj


def obiekt(n, kategoria='drzewo_lisciaste', zrodlo='segmentacja'):
    return {'id': f'drzewo-{n}', 'kategoria': kategoria, 'zrodlo': zrodlo}


class KepyTests(unittest.TestCase):
    def setUp(self):
        self.labels = np.zeros((80, 80), np.int32)
        # Jedna korona pocięta na trzy nierówne segmenty, dwa różne pivoty.
        self.labels[10:35, 20:60] = 1
        self.labels[35:60, 20:40] = 2
        self.labels[35:60, 40:60] = 3
        self.image = np.full((80, 80, 3), (45, 125, 75), np.uint8)
        self.meta = [obiekt(i) for i in range(1, 4)]

    def test_cala_korona_ma_te_same_parametry_i_wspolna_najnizsza_podstawe(self):
        r = grupuj(self.labels, self.image, self.meta)
        self.assertEqual(len(r), 3)
        self.assertEqual(r['drzewo-1'], r['drzewo-2'])
        self.assertEqual(r['drzewo-2'], r['drzewo-3'])
        self.assertEqual(r['drzewo-1']['podstawa_wiatru'], -0.2)
        self.assertEqual(r['drzewo-1']['wysokosc_kepy'], 0.5)

    def test_kolor_lab_rozdziela_dotykajace_sie_drzewa(self):
        self.image[self.labels == 3] = (175, 60, 155)
        r = grupuj(self.labels, self.image, self.meta)
        self.assertEqual(r['drzewo-1'], r['drzewo-2'])
        self.assertNotEqual(r['drzewo-1']['kepa_wiatru'], r['drzewo-3']['kepa_wiatru'])

    def test_podloze_i_styk_naroznikiem_nie_lacza_drzew(self):
        labels = np.zeros_like(self.labels)
        labels[5:20, 5:20] = 1
        labels[20:35, 20:35] = 2
        labels[5:20, 40:55] = 3
        r = grupuj(labels, self.image, self.meta)
        self.assertEqual(len({x['kepa_wiatru'] for x in r.values()}), 3)

    def test_adnotacja_kamien_i_trzcina_nie_dolaczaja_do_korony(self):
        for kat, zrodlo in [('dom', 'adnotacja'), ('kamien', 'segmentacja'), ('trzcina', 'segmentacja')]:
            with self.subTest(kat=kat):
                meta = [obiekt(1), obiekt(2), obiekt(3, kat, zrodlo)]
                r = grupuj(self.labels, self.image, meta)
                self.assertEqual(r['drzewo-1'], r['drzewo-2'])
                if kat == 'trzcina':
                    self.assertNotEqual(r['drzewo-1']['kepa_wiatru'], r['drzewo-3']['kepa_wiatru'])
                else:
                    self.assertNotIn('drzewo-3', r)

    def test_wyczyszczone_piksele_nie_podnosza_wysokosci_ani_podstawy(self):
        clean = self.labels.copy()
        clean[55:] = 0
        r = grupuj(self.labels, self.image, self.meta, clean)
        self.assertEqual(r['drzewo-1']['podstawa_wiatru'], -0.15)
        self.assertEqual(r['drzewo-1']['wysokosc_kepy'], 0.45)

    def test_faza_sasiadujacych_drzewek_to_gladka_fala(self):
        labels = np.zeros_like(self.labels)
        labels[10:40, 10:30] = 1
        labels[10:40, 31:51] = 2
        r = grupuj(labels, self.image, self.meta[:2])
        diff = abs(r['drzewo-1']['faza_kepy'] - r['drzewo-2']['faza_kepy'])
        self.assertLess(min(diff, 1 - diff), 0.025)
        self.assertGreater(diff, 0)

    def test_grupowanie_jest_deterministyczne_i_nie_zmienia_etykiet_ani_obrazu(self):
        before_labels, before_image = self.labels.copy(), self.image.copy()
        a = grupuj(self.labels, self.image, self.meta)
        b = grupuj(self.labels, self.image, self.meta)
        self.assertEqual(a, b)
        np.testing.assert_array_equal(self.labels, before_labels)
        np.testing.assert_array_equal(self.image, before_image)

    def test_dlugiego_pasa_lasu_nie_laczy_w_jedna_kepe(self):
        labels = np.zeros((60, 420), np.int32)
        for i in range(10):
            labels[10:50, i * 40:(i + 1) * 40] = i + 1
        image = np.full((*labels.shape, 3), (45, 125, 75), np.uint8)
        r = grupuj(labels, image, [obiekt(i + 1) for i in range(10)])
        self.assertGreater(len({x['kepa_wiatru'] for x in r.values()}), 1)


if __name__ == '__main__':
    unittest.main()
