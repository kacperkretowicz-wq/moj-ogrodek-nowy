"""Lokalny regresyjny fixture iglaka: własność, granice, źródło i wspólna stopa."""
import unittest

import numpy as np

from common import TOOLS, load_json
import sylwetka074 as pine


class Sylwetka074Tests(unittest.TestCase):
    def setUp(self):
        rule = load_json(TOOLS / 'sylwetka074.json')
        self.meta = [{'id': f'fixture-{k}', 'box': [0, 0, 0, 0], 'podstawa': [0, 0]} for k in range(1, 371)]
        for k, identifier in ((79, 'plot-8'), (349, 'drzewo-lisciaste-165'), (351, pine.TARGET),
                              (354, pine.SECOND), (364, 'drzewo-lisciaste-174'), (370, 'drzewo-lisciaste-179')):
            self.meta[k - 1] = {'id': identifier, 'box': rule['obiekty'][identifier], 'podstawa': [0, 0]}
        data = np.load(TOOLS / 'Fixtures/sylwetka074.npz')
        self.roi = (slice(1452, 1734), slice(1290, 1503))
        self.image = np.zeros((1734, 1503, 3), np.uint8)
        self.labels = np.zeros(self.image.shape[:2], np.int32)
        self.image[self.roi] = data['source']
        self.labels[self.roi] = data['labels']

    def test_crown_holes_and_trunk_belong_to_same_pine_without_fence_or_grass(self):
        result, report = pine.popraw(self.image, self.labels, self.labels, self.meta, 3)
        for x, y, donor in ((487, 546, 79), (486, 542, 79), (462, 564, 370), (466, 564, 370)):
            self.assertEqual(self.labels[y * 3 + 1, x * 3 + 1], donor)
            self.assertEqual(result[y * 3 + 1, x * 3 + 1], 351)
        self.assertEqual(result[1545, 1454], self.labels[1545, 1454])  # brown post tongue
        self.assertEqual(result[1605, 1467], 0)  # grass wrongly owned by old 075 returns to ground
        self.assertEqual(report['kontur_texele'], 25522)
        # V4: prawdziwa zewnętrzna AA korony rusza się z drzewem; trawa przy pniu nie.
        self.assertIn(int(result[1672, 1348]), (351, 354))
        self.assertNotIn(int(result[1681, 1363]), (351, 354))
        # V5 obejmuje również pewne dolne/prawe AA, bez oliwkowej trawy.
        for x, y in ((1443, 1675), (1437, 1678), (1466, 1658), (1471, 1589)):
            self.assertIn(int(result[y, x]), (351, 354))
        for x, y in ((1472, 1589), (1473, 1595), (1477, 1611), (1478, 1611)):
            self.assertNotIn(int(result[y, x]), (351, 354))
        self.assertTrue(pine.przyjecia_poprawne(self.labels, result, self.meta, 3))
        mask = pine.dane(self.meta)[3]
        alpha = np.full(mask.shape, 255, np.uint8)
        pine.przytnij_alfe(alpha, pine.TARGET, 1290, 1452)
        np.testing.assert_array_equal(alpha > 0, mask)
        pine.przytnij_alfe(alpha, 'plot-8', 1290, 1452)
        self.assertFalse(alpha.any())
        neighbour = np.full(mask.shape, 128, np.uint8)
        pine.przytnij_alfe(neighbour, 'drzewo-lisciaste-179', 1290, 1452)
        self.assertFalse(neighbour[mask].any())
        self.assertTrue(np.all(neighbour[~mask] == 128))
        library, pivot = pine.biblioteka(self.image)
        self.assertEqual(int((library[..., 3] == 255).sum()), 25522)
        self.assertTrue(0 < pivot[0] < 1)
        self.assertTrue(0 <= pivot[1] < 0.02)

    def test_no_change_outside_roi_or_source_inputs(self):
        image_before, labels_before = self.image.copy(), self.labels.copy()
        result, _ = pine.popraw(self.image, self.labels, self.labels, self.meta, 3)
        changed = result != self.labels
        changed[self.roi] = False
        self.assertFalse(changed.any())
        np.testing.assert_array_equal(self.image, image_before)
        np.testing.assert_array_equal(self.labels, labels_before)

    def test_source_or_metadata_change_requires_review(self):
        self.meta[78]['box'] = [0, 0, 1, 1]
        with self.assertRaisesRegex(ValueError, 'box plot-8'):
            pine.popraw(self.image, self.labels, self.labels, self.meta, 3)
        self.meta[78]['box'] = load_json(TOOLS / 'sylwetka074.json')['obiekty']['plot-8']
        self.image[1500, 1400, 0] ^= 1
        with self.assertRaisesRegex(ValueError, 'źródło pikseli'):
            pine.popraw(self.image, self.labels, self.labels, self.meta, 3)

    def test_unknown_owner_and_migration_outside_contour_fail(self):
        self.labels[1640, 1462] = 2
        with self.assertRaisesRegex(ValueError, 'właściciel'):
            pine.popraw(self.image, self.labels, self.labels, self.meta, 3)
        altered = self.labels.copy()
        altered[100, 100] = 351
        self.assertFalse(pine.przyjecia_poprawne(self.labels, altered, self.meta, 3))

    def test_only_two_pine_segments_share_foot_and_sorting_reference(self):
        result = pine.metadane(self.meta)
        self.assertEqual(result[350]['podstawa'], [465.67, 572])
        self.assertEqual(result[353]['podstawa'], [465.67, 572])
        self.assertEqual(result[369]['podstawa'], [0, 0])
        self.assertEqual(self.meta[350]['podstawa'], [0, 0])


if __name__ == '__main__':
    unittest.main()
