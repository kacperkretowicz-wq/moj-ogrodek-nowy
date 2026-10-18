"""Regression for library crops from atlas pages with different heights."""
from pathlib import Path
import unittest
from unittest.mock import patch

import cv2
import numpy as np

import unity
import polana


class AtlasLibraryTests(unittest.TestCase):
    def test_library_reads_each_page_with_its_own_height(self):
        art = Path('atlas-test-fixture')
        page0 = np.full((8, 6, 4), (10, 20, 30, 255), np.uint8)
        page1 = np.full((5, 6, 4), (90, 80, 70, 255), np.uint8)
        page0[5:7, 2:5, :3] = (11, 22, 33)
        page1[2:4, 2:5, :3] = (99, 88, 77)
        page1[2, 2, 3] = 128
        pages = {str(art / f'Obiekty/mapa_obiekty_{number}.png'): page
                 for number, page in enumerate((page0, page1))}
        sprites = [dict(id=f'fixture-{number}', typ='fixture', zrodlo='adnotacja', strona=number,
                        rect=dict(x=2, y=1, w=3, h=2), pivot=dict(x=0.5, y=0.2))
                   for number in range(2)]
        written = {}
        def capture(path, pixels, *args):
            written[path] = pixels.copy()
            return True
        with patch.object(unity, 'ART', art), patch.object(unity, 'load_json', return_value=[]), \
                patch.object(unity, 'ensure'), patch.object(unity, 'write'), \
                patch.object(Path, 'glob', return_value=[]), \
                patch.object(cv2, 'imread', side_effect=lambda path, *args: pages[path]), \
                patch.object(cv2, 'imwrite', side_effect=capture):
            exported = unity.export_library(dict(sprite=sprites), np.zeros((1, 1), np.int32))
        self.assertEqual(len(exported), 2)
        for number, expected in enumerate((page0[5:7, 2:5], page1[2:4, 2:5])):
            expected = expected.copy()
            expected[expected[..., 3] < 255] = 0
            np.testing.assert_array_equal(written[str(art / f'Biblioteka/fixture_fixture-{number}.png')], expected)


class SignTests(unittest.TestCase):
    def test_replacement_digits_stay_on_plank_and_ignore_dark_post(self):
        image = np.zeros((250, 220, 4), np.uint8)
        image[10:140, 10:210] = (120, 180, 230, 255)
        image[140:240, 94:126] = (20, 30, 50, 255)
        cv2.putText(image, '4', (82, 104), cv2.FONT_HERSHEY_SIMPLEX, 2, (5, 10, 15, 255), 7)
        result = polana.tabliczka(image, '13')
        self.assertTrue(np.any(result[10:140] != image[10:140]))
        np.testing.assert_array_equal(result[140:], image[140:])
        dark = (result[..., :3].max(axis=2) < 95) & (result[..., 3] == 255)
        yy, xx = np.nonzero(dark[:140])
        self.assertLessEqual(int(np.ptp(yy)), 60)
        self.assertGreater(int(np.ptp(yy)), 30)


if __name__ == '__main__':
    unittest.main()
