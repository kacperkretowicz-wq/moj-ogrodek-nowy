"""66 obejrzanych texeli brzegu 086; prawdziwe maski, bez Library i eksportu.

Fixture: ROI 1x [818,590,899,706], źródło 3x, etykiety po labels_2x
i mapa kandydatów koloru uczona na całym zdjęciu (2026-10-18).
points/colours_bgr to zatwierdzone punkty z niezależnej diagnozy runtime.
Podmieniamy tylko mapę kandydatów, zachowując rzeczywistą geometrię cleanup.
"""
import copy
import unittest
from unittest.mock import patch

import numpy as np

from common import TOOLS, load_json
from qa_wyciecia import cleaning_decisions
import wyciecia


OBJECTS = (
    (397, 'drzewo-lisciaste-198', [864, 592, 892, 630], 6),
    (411, 'drzewo-lisciaste-207', [820, 629, 897, 704], 60),
)


class ChronioneTexeleTests(unittest.TestCase):
    def setUp(self):
        with np.load(TOOLS / 'Fixtures/chronione086.npz') as data:
            x0, y0, x1, y1 = data['box3']
            self.image = np.zeros((y1, x1, 3), np.uint8)
            self.labels = np.zeros((y1, x1), np.int32)
            self.candidates = np.zeros((y1, x1), bool)
            self.image[y0:y1, x0:x1] = data['source']
            self.labels[y0:y1, x0:x1] = data['labels']
            self.candidates[y0:y1, x0:x1] = data['candidates']
            self.points = data['points']
            self.colours = data['colours_bgr']
        self.meta = [{'id': f'fixture-{k}', 'typ': 'fixture', 'zrodlo': 'adnotacja', 'box': [0, 0, 0, 0]}
                     for k in range(1, int(self.labels.max()) + 1)]
        for label, identifier, box, _ in OBJECTS:
            self.meta[label - 1] = {'id': identifier, 'typ': 'drzewo_lisciaste',
                                    'zrodlo': 'segmentacja', 'box': box.copy()}
        production = load_json(TOOLS / 'obiekty.json')['wyciecia_qa']
        self.rules = {identifier: copy.deepcopy(production[identifier]) for _, identifier, _, _ in OBJECTS}
        self.ground = {name: np.ones(self.labels.shape, np.uint8) for name in ('trawa', 'sciezka')}

    def clean(self, rules, scale=3):
        return wyciecia.dopracuj(self.image, self.labels, self.meta, scale, self.ground,
                                reguly=rules, z_raportem=True)

    def test_exactly_66_source_texels_return_to_original_owner_with_matching_qa_trace(self):
        x, y, owners = self.points.T
        np.testing.assert_array_equal(self.labels[y, x], owners)
        np.testing.assert_array_equal(self.image[y, x], self.colours)
        with patch.object(wyciecia, 'podobne_do_podloza', return_value=self.candidates):
            baseline, before_stats, _ = self.clean({})
            result, stats, trace = self.clean(self.rules)
        self.assertTrue(np.all(baseline[y, x] == 0))
        np.testing.assert_array_equal(result[y, x], owners)
        expected = baseline.copy()
        expected[y, x] = owners
        np.testing.assert_array_equal(result, expected)
        self.assertEqual(np.count_nonzero(result != baseline), 66)
        self.assertEqual(before_stats['oddane_podlozu'] - stats['oddane_podlozu'], 66)
        self.assertEqual(stats['oddane_podlozu'], np.count_nonzero((self.labels > 0) & (result == 0)))
        for label, identifier, box, count in OBJECTS:
            rule, decision = self.rules[identifier], trace[identifier]
            self.assertEqual(rule['tryb'], 'automat')
            self.assertEqual(rule['box'], box)
            self.assertEqual(rule['skala'], 3)
            expected_points = sorted(map(tuple, self.points[owners == label, :2].tolist()))
            self.assertEqual(sorted(map(tuple, rule['chronione_texele3'])), expected_points)
            self.assertEqual(decision['chronione_texele3_qa'], count)
            self.assertEqual(decision['przywrocono_px'], count)
            lost = int(np.count_nonzero((self.labels == label) & (result != label)))
            self.assertEqual(decision['oddano_px'], lost)
            self.assertEqual(decision['proponowane_oddanie'], round(lost / decision['piksele_wejscia'], 6))
        cleaning_decisions(self.labels, result, self.meta, trace)
        np.testing.assert_array_equal(self.labels[y, x], owners)
        np.testing.assert_array_equal(self.image[y, x], self.colours)

    def test_scale_box_and_source_owner_changes_require_review(self):
        with patch.object(wyciecia, 'podobne_do_podloza', return_value=self.candidates):
            with self.assertRaisesRegex(ValueError, 'skali 3'):
                self.clean(self.rules, scale=2)
            for label, identifier, _, _ in OBJECTS:
                with self.subTest(identifier=identifier, guard='box'):
                    self.meta[label - 1]['box'][0] += 1
                    with self.assertRaisesRegex(ValueError, f'Reguła wycięcia QA.*{identifier}'):
                        self.clean(self.rules)
                    self.meta[label - 1]['box'][0] -= 1
                x, y = self.rules[identifier]['chronione_texele3'][0]
                with self.subTest(identifier=identifier, guard='raw owner'):
                    self.labels[y, x] = 411 if label == 397 else 397
                    with self.assertRaisesRegex(ValueError, f'źródłowy właściciel.*{identifier}'):
                        self.clean(self.rules)
                    self.labels[y, x] = label

    def test_already_retained_texels_do_not_reduce_loss_twice(self):
        with patch.object(wyciecia, 'podobne_do_podloza', return_value=np.zeros_like(self.candidates)):
            result, stats, trace = self.clean(self.rules)
        np.testing.assert_array_equal(result, self.labels)
        self.assertEqual(stats['oddane_podlozu'], 0)
        for _, identifier, _, count in OBJECTS:
            self.assertEqual(trace[identifier]['chronione_texele3_qa'], count)
            self.assertEqual(trace[identifier]['przywrocono_px'], 0)
            self.assertEqual(trace[identifier]['oddano_px'], 0)
        cleaning_decisions(self.labels, result, self.meta, trace)


if __name__ == '__main__':
    unittest.main()
