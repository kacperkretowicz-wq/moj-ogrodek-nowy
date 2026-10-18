"""Regresje blankow 8/12 na rzeczywistych pikselach, przez eksport atlasu PNG+.meta."""
import hashlib
from pathlib import Path
import shutil
import uuid
from contextlib import contextmanager
import unittest
from unittest.mock import patch

import cv2
import numpy as np
import yaml

from common import TOOLS
import tabliczki
import unity


@contextmanager
def fixture_directory():
    logs = (TOOLS.parents[1] / 'Logs').resolve()
    folder = logs / ('test-tabliczka-' + uuid.uuid4().hex)
    folder.mkdir(parents=True)
    try:
        yield folder
    finally:
        if not folder.resolve().is_relative_to(logs):
            raise ValueError('Folder testowy poza Logs')
        shutil.rmtree(folder)


class PusteTabliczkiTests(unittest.TestCase):
    def check_board(self, identifier, size, pivot, halo):
        with np.load(TOOLS / 'Fixtures/tabliczki8_12.npz') as data:
            source = data[identifier.replace('-', '_')]
        original = source.copy()
        blank, mask = tabliczki.bez_liczby(source, identifier)
        self.assertEqual(source.shape[1::-1], size)
        self.assertEqual(int((source[..., 3] == 128).sum()), halo)
        np.testing.assert_array_equal(source, original)
        np.testing.assert_array_equal(blank[..., 3], original[..., 3])
        np.testing.assert_array_equal(blank[~mask], original[~mask])
        self.assertGreater(int(np.any(blank[..., :3] != original[..., :3], axis=2).sum()), 1000)
        with self.assertRaisesRegex(ValueError, 'geometria'):
            tabliczki.bez_liczby(source[:-1], identifier)
        with fixture_directory() as root:
            target = root / 'Assets/Art/Mapa/Polana/tabliczki_bez_liczb.png'
            target.parent.mkdir(parents=True)
            cv2.imwrite(str(root / 'source.png'), source)
            s = dict(id=identifier, typ='tabliczka', liczba=identifier.split('-')[-1],
                     tekstura='source.png', rect=dict(w=size[0], h=size[1]),
                     pivot=dict(zip(('x', 'y'), pivot)))
            with patch.object(unity, 'ROOT', root), patch.object(unity, 'WORK', root / 'Work'):
                bindings = unity.export_blank_signs({'sprite': []}, [s])
            atlas = cv2.imread(str(target), cv2.IMREAD_UNCHANGED)
            meta = yaml.safe_load(Path(str(target) + '.meta').read_text(encoding='utf8'))['TextureImporter']
            self.assertEqual(meta['spriteMode'], 2)
            self.assertEqual(meta['spritePixelsToUnits'], 300)
            self.assertLessEqual(max(atlas.shape[:2]), 2048)
            sprite = meta['spriteSheet']['sprites'][0]
            rect = sprite['rect']
            self.assertEqual([rect['width'], rect['height']], list(size))
            self.assertEqual(sprite['pivot'], s['pivot'])
            top = atlas.shape[0] - rect['y'] - rect['height']
            actual = atlas[top:top + rect['height'], rect['x']:rect['x'] + rect['width']]
            np.testing.assert_array_equal(actual, blank)
            np.testing.assert_array_equal(actual[..., 3], original[..., 3])
            np.testing.assert_array_equal(actual[~mask], original[~mask])
            expected_id = unity.stable('mapa/tabliczka-bez-liczby/' + identifier)
            self.assertEqual(sprite['internalID'], expected_id)
            self.assertIn(f'fileID: {expected_id},', bindings[identifier])
            self.assertEqual(hashlib.sha256(actual[..., 3].tobytes()).digest(),
                             hashlib.sha256(original[..., 3].tobytes()).digest())

    def test_board8_keeps_complete_geometry_and_1319_halo_texels(self):
        self.check_board('tab-8', (213, 248), (0.484695, 0.004032), 1319)

    def test_board12_keeps_asymmetric_pivot_and_828_halo_texels(self):
        self.check_board('tab-12', (226, 313), (0.719027, 0.006390), 828)


if __name__ == '__main__':
    unittest.main()
