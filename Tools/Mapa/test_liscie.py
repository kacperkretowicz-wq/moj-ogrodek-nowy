"""Regresja jasnych liści 018/024/026; bez Library i przebudowy mapy.

Fixture: ROI [558,17,670,89] w skali 3 z wzorzec_3x.png i etykiety.npy
po buduj.labels_2x; candidates to surowy wynik podobne_do_podloza uczony
na całym zdjęciu (2026-10-18). Podmieniamy tylko tę mapę kandydatów,
aby mały wycinek odtwarzał rzeczywiste decyzje globalnego modelu koloru.

    python -m unittest discover -s Tools/Mapa -p test_liscie.py
"""
import copy
import unittest
from unittest.mock import patch

import numpy as np

from common import TOOLS, load_json
import wyciecia


OBJECTS = (
    (118, 'drzewo-lisciaste-018', [564, 19, 647, 77]),
    (128, 'drzewo-lisciaste-024', [560, 37, 633, 87]),
    (130, 'drzewo-lisciaste-026', [631, 44, 668, 76]),
)
# Współrzędne zdjęcia 1x, rzeczywisty właściciel i BGR środka texela 3x.
SAMPLES = (
    (624, 45, 118, [63, 177, 155]),
    (629, 45, 118, [97, 202, 170]),
    (603, 49, 128, [122, 224, 200]),
    (610, 51, 128, [86, 214, 195]),
    (650, 50, 130, [79, 202, 176]),
    (652, 54, 130, [82, 198, 170]),
)


class JasneLiscieTests(unittest.TestCase):
    def setUp(self):
        with np.load(TOOLS / 'Fixtures/liscie018_024_026.npz') as data:
            self.image = data['source']
            self.labels = data['labels'].astype(np.int32)
            self.candidates = data['candidates']
            self.origin = data['origin'].astype(int)
            self.scale = int(data['scale'])
        self.meta = [{'id': f'fixture-{k}', 'typ': 'fixture', 'zrodlo': 'adnotacja', 'box': [0, 0, 0, 0]}
                     for k in range(1, int(self.labels.max()) + 1)]
        for label, identifier, box in OBJECTS:
            self.meta[label - 1] = {'id': identifier, 'typ': 'drzewo_lisciaste',
                                    'zrodlo': 'segmentacja', 'box': box.copy()}
        production = load_json(TOOLS / 'obiekty.json')['wyciecia_qa']
        self.rules = {identifier: production[identifier] for _, identifier, _ in OBJECTS}
        self.ground = {name: np.ones(self.labels.shape, np.uint8) for name in ('trawa', 'sciezka')}

    def test_real_leaves_lost_by_colour_model_keep_original_owner_and_pixels(self):
        image_before, labels_before = self.image.copy(), self.labels.copy()
        with patch.object(wyciecia, 'podobne_do_podloza', return_value=self.candidates):
            without_rules, _ = wyciecia.dopracuj(self.image, self.labels, self.meta, self.scale,
                                               self.ground, reguly={})
            kept, stats, trace = wyciecia.dopracuj(self.image, self.labels, self.meta, self.scale,
                                                 self.ground, reguly=self.rules, z_raportem=True)
        for x, y, label, bgr in SAMPLES:
            col, row = (np.array([x, y]) - self.origin) * self.scale + self.scale // 2
            with self.subTest(point=(x, y)):
                np.testing.assert_array_equal(self.image[row, col], bgr)
                self.assertEqual(self.labels[row, col], label)
                self.assertEqual(without_rules[row, col], 0)
                self.assertEqual(kept[row, col], label)
        self.assertEqual(stats['zachowane_qa'], 3)
        for _, identifier, box in OBJECTS:
            self.assertEqual(self.rules[identifier]['tryb'], 'zachowaj')
            self.assertEqual(self.rules[identifier]['box'], box)
            self.assertEqual(trace[identifier]['status'], 'zachowany_qa')
            self.assertEqual(trace[identifier]['oddano_px'], 0)
        np.testing.assert_array_equal(kept, labels_before)
        np.testing.assert_array_equal(self.labels, labels_before)
        np.testing.assert_array_equal(self.image, image_before)

    def test_each_reviewed_box_change_requires_new_review(self):
        for label, identifier, _ in OBJECTS:
            with self.subTest(identifier=identifier):
                changed = copy.deepcopy(self.meta)
                changed[label - 1]['box'][0] += 1
                with self.assertRaisesRegex(ValueError, f'Reguła wycięcia QA.*{identifier}'):
                    wyciecia.dopracuj(self.image, self.labels, changed, self.scale,
                                     self.ground, reguly=self.rules)


if __name__ == '__main__':
    unittest.main()
