"""Uruchom z root repo: python Docs/Evidence/Mapa/qa/ai/test_maska.py."""
import contextlib
import io
import os
from pathlib import Path
import sys
import unittest
from unittest.mock import patch
from uuid import uuid4

import cv2
import numpy as np

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[5]
sys.path.insert(0, str(ROOT / 'Tools/Mapa'))
import wyostrz


@contextlib.contextmanager
def scratch():
    p = Path(__file__).resolve().parent / ('maska-test-' + uuid4().hex)
    p.mkdir()
    assert p.resolve().is_relative_to(ROOT)
    try:
        yield p
    finally:
        for child in p.iterdir():
            child.unlink()
        p.rmdir()


class MaskaTests(unittest.TestCase):
    def setUp(self):
        self.base = np.full((8, 12, 3), 20, np.uint8)
        self.alt = np.full((8, 12, 3), 200, np.uint8)

    def test_zero_zachowuje_base_co_do_bajtu(self):
        np.testing.assert_array_equal(wyostrz.mieszaj(self.base, self.alt, np.zeros((8, 12))), self.base)

    def test_one_wybiera_alternate_co_do_bajtu(self):
        np.testing.assert_array_equal(wyostrz.mieszaj(self.base, self.alt, np.ones((8, 12))), self.alt)

    def test_polowa_i_maska_lokalna(self):
        m = np.zeros((8, 12), np.float32)
        m[:, 4:8] = 0.5
        m[:, 8:] = 1
        out = wyostrz.mieszaj(self.base, self.alt, m)
        np.testing.assert_array_equal(out[:, :4], self.base[:, :4])
        self.assertTrue((out[:, 4:8] == 110).all())
        np.testing.assert_array_equal(out[:, 8:], self.alt[:, 8:])

    def test_range_i_wartosci_nieskonczone_odrzucane(self):
        for value in (-0.01, 1.01, np.nan, np.inf):
            with self.subTest(value=value), self.assertRaises(ValueError):
                wyostrz.mieszaj(self.base, self.alt, np.full((8, 12), value))

    def test_resolution_nie_jest_skrycie_przeskalowywane(self):
        with self.assertRaises(ValueError):
            wyostrz.mieszaj(self.base, self.alt, np.zeros((2, 3)))
        with self.assertRaises(ValueError):
            wyostrz.mieszaj(self.base, self.alt[:4], np.zeros((8, 12)))

    def test_wejscia_nie_sa_mutowane(self):
        b, a = self.base.copy(), self.alt.copy()
        mask = np.full((8, 12), 0.5)
        wyostrz.mieszaj(self.base, self.alt, mask)
        np.testing.assert_array_equal(self.base, b)
        np.testing.assert_array_equal(self.alt, a)
        self.assertTrue((mask == 0.5).all())

    def test_cli_mieszania_nie_potrzebuje_env_i_nie_uruchamia_modelu(self):
        with scratch() as p:
            cv2.imwrite(str(p / 'base.png'), self.base)
            cv2.imwrite(str(p / 'alt.png'), self.alt)
            cv2.imwrite(str(p / 'mask.png'), np.full((8, 12), 255, np.uint8))
            args = ['--base', str(p / 'base.png'), '--alternate', str(p / 'alt.png'),
                    '--mask', str(p / 'mask.png'), '--output', str(p / 'out.png')]
            with patch.dict(os.environ, {}, clear=True), patch.object(wyostrz.subprocess, 'run', side_effect=AssertionError('Model nie może ruszyć')), contextlib.redirect_stdout(io.StringIO()):
                wyostrz.main(args)
            np.testing.assert_array_equal(cv2.imread(str(p / 'out.png')), self.alt)
            with self.assertRaises(FileExistsError):
                wyostrz.mieszaj_pliki(p / 'base.png', p / 'alt.png', p / 'mask.png', p / 'out.png')
            for protected in (p / 'base.png', p / 'alt.png', p / 'mask.png', wyostrz.REF_AI, wyostrz.REF):
                with self.subTest(protected=protected), self.assertRaises(ValueError):
                    wyostrz.mieszaj_pliki(p / 'base.png', p / 'alt.png', p / 'mask.png', protected)


if __name__ == '__main__':
    unittest.main()
