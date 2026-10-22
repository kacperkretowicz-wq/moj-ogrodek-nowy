"""Małe testy kontraktów QA; bez Unity, assetów produkcyjnych i przebudowy mapy.

    python -m unittest discover -s Tools/Mapa -p test_qa_wyciecia.py
"""
from argparse import Namespace
from pathlib import Path
from types import SimpleNamespace
import unittest
from unittest.mock import patch

import cv2
import numpy as np

import qa_wyciecia as qa


class QaCutoutTests(unittest.TestCase):
    def test_atlas_rect_uses_bottom_origin_and_importer_pivot_ppu(self):
        image = np.arange(5 * 6 * 4, dtype=np.uint8).reshape(5, 6, 4)
        metadata = '''TextureImporter:
  spritePixelsToUnits: 200
  spriteSheet:
    sprites:
    - name: test
      rect: {x: 2, y: 1, width: 3, height: 2}
      pivot: {x: 0.2, y: 0.7}
'''
        with patch.object(qa.Inputs, 'track', side_effect=lambda path: path), \
                patch.object(qa, 'read_image', return_value=image), patch.object(Path, 'read_text', return_value=metadata):
            textures = qa.Textures(qa.Inputs())
            sprite, pivot, ppu, rect = textures.sprite('atlas.png', 'test')
            np.testing.assert_array_equal(sprite, image[2:4, 2:5])
            self.assertEqual(pivot, {'x': 0.2, 'y': 0.7})
            self.assertEqual(ppu, 200)
            self.assertEqual(rect, {'x': 2, 'y': 1, 'w': 3, 'h': 2})
            with self.assertRaisesRegex(ValueError, 'Brak sprite'):
                textures.sprite('atlas.png', 'missing')

    def test_region_uses_pivot_ppu_sorting_order_and_partial_alpha(self):
        lower = np.full((2, 2, 4), (0, 255, 0, 255), np.uint8)
        upper = np.full((2, 2, 4), (0, 0, 255, 128), np.uint8)
        base = dict(x=0.5, y=0.5, pivot={'x': 0.5, 'y': 0.5}, ppu=2)
        assets = [dict(base, id='upper', rgba=upper, kolejnosc=2), dict(base, id='lower', rgba=lower, kolejnosc=1)]
        result, identifiers = qa.render_region(assets, (0, 0, 1, 1), 2)
        self.assertEqual(identifiers, ['lower', 'upper'])
        np.testing.assert_array_equal(result, np.full((2, 2, 3), (0, 127, 128), np.uint8))

    def test_rejected_object_matches_production_and_drift_fails(self):
        labels = np.zeros((15, 15), np.int32)
        labels[3:12, 3:12] = 1
        metadata = [{'id': 'tree', 'typ': 'drzewo_lisciaste', 'zrodlo': 'segmentacja'}]
        candidates = np.ones_like(labels, bool)
        image = np.zeros((15, 15, 3), np.uint8)
        ground = {'trawa': np.ones_like(labels), 'sciezka': np.ones_like(labels)}
        with patch.object(qa.wyciecia, 'podobne_do_podloza', return_value=candidates):
            clean, stats, trace = qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly={}, z_raportem=True)
        decisions = qa.cleaning_decisions(labels, clean, metadata, trace)
        self.assertEqual(stats['pominiete'], 1)
        self.assertTrue(decisions['tree']['pominiety'])
        self.assertEqual(decisions['tree']['proponowane_oddanie'], 1.0)
        broken = clean.copy()
        broken[5, 5] = 0
        with self.assertRaisesRegex(RuntimeError, 'Ślad QA'):
            qa.cleaning_decisions(labels, broken, metadata, trace)

    def test_colour_model_matches_production_candidate_mask(self):
        rng = np.random.default_rng(123)
        image = rng.integers(0, 256, (50, 50, 3), dtype=np.uint8)
        labels = np.zeros((50, 50), np.int32)
        labels[10:40, 10:40] = 1
        grass = np.zeros_like(labels, np.uint8)
        grass[:, :25] = 1
        ground = {'trawa': grass, 'sciezka': 1 - grass}
        _, candidates, _ = qa.colour_model(image, labels, ground, 1)
        actual = qa.wyciecia.podobne_do_podloza(image, labels, (labels == 0) & (grass > 0),
                                             (labels == 0) & (grass == 0), [], 1)
        actual = cv2.morphologyEx(actual.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
        np.testing.assert_array_equal(candidates, actual)

    def test_review_rules_reassign_only_reviewed_object_and_guard_identity(self):
        labels = np.zeros((15, 15), np.int32)
        labels[3:12, 3:12] = 1
        metadata = [{'id': 'reviewed', 'typ': 'drzewo_lisciaste', 'zrodlo': 'segmentacja', 'box': [3, 3, 12, 12]}]
        image = np.zeros((15, 15, 3), np.uint8)
        ground = {'trawa': np.ones_like(labels), 'sciezka': np.ones_like(labels)}
        rule = {'reviewed': {'box': [3, 3, 12, 12], 'tryb': 'podloze', 'powod': 'review'}}
        with patch.object(qa.wyciecia, 'podobne_do_podloza', return_value=np.zeros_like(labels, bool)):
            clean, stats, trace = qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly=rule, z_raportem=True)
            self.assertFalse(clean.any())
            self.assertEqual(stats['podloze_qa'], 1)
            qa.cleaning_decisions(labels, clean, metadata, trace)
            rule['reviewed']['tryb'] = 'zachowaj'
            kept, stats = qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly=rule)
            np.testing.assert_array_equal(kept, labels)
            self.assertEqual(stats['zachowane_qa'], 1)
            rule['reviewed']['box'] = [0, 0, 1, 1]
            with self.assertRaisesRegex(ValueError, 'Reguła wycięcia QA'):
                qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly=rule)

    def test_road_rule_does_not_remove_wall_outside_reviewed_strip(self):
        labels = np.zeros((15, 15), np.int32)
        labels[3:12, 3:12] = 1
        metadata = [{'id': 'house', 'typ': 'dom', 'zrodlo': 'adnotacja', 'box': [3, 3, 12, 12]}]
        image = np.zeros((15, 15, 3), np.uint8)
        ground = {'trawa': np.ones_like(labels), 'sciezka': np.ones_like(labels)}
        rule = {'house': {'box': [3, 3, 12, 12], 'tryb': 'droga_brzeg',
                          'poly': [[3, 11], [4, 11], [4, 11], [3, 11]], 'maks_udzial': 0.04}}
        with patch.object(qa.wyciecia, 'podobne_do_podloza', return_value=np.ones_like(labels, bool)):
            clean, stats = qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly=rule)
        self.assertEqual(stats['oddane_podlozu'], 2)
        np.testing.assert_array_equal(clean[3:11, 3:12], labels[3:11, 3:12])
        self.assertEqual(clean[11, 3], 0)
        self.assertEqual(clean[11, 4], 0)

    def test_manual_contours_preserve_two_flower_islands_regardless_of_colour(self):
        labels = np.zeros((15, 15), np.int32)
        labels[3:12, 3:12] = 1
        metadata = [{'id': 'flowers', 'typ': 'drzewo_lisciaste', 'zrodlo': 'segmentacja', 'box': [3, 3, 12, 12]}]
        image = np.zeros((15, 15, 3), np.uint8)
        ground = {'trawa': np.ones_like(labels), 'sciezka': np.ones_like(labels)}
        rule = {'flowers': {'box': [3, 3, 12, 12], 'tryb': 'kontur',
                            'polys': [[[3, 3], [6, 3], [6, 6], [3, 6]], [[8, 8], [11, 8], [11, 11], [8, 11]]]}}
        with patch.object(qa.wyciecia, 'podobne_do_podloza', return_value=np.ones_like(labels, bool)):
            clean, stats, trace = qa.wyciecia.dopracuj(image, labels, metadata, 1, ground, reguly=rule, z_raportem=True)
        self.assertEqual(int((clean == 1).sum()), 32)
        self.assertEqual(stats['kontury_qa'], 1)
        self.assertEqual(clean[5, 5], 1)
        self.assertEqual(clean[9, 9], 1)
        self.assertEqual(clean[7, 7], 0)
        qa.cleaning_decisions(labels, clean, metadata, trace)

    def test_contour_rule_moves_sort_foot_from_removed_shadow_to_kept_object(self):
        metadata = [{'id': 'post', 'podstawa': [10.0, 40]}, {'id': 'other', 'podstawa': [5.0, 20]}]
        rule = {'post': {'box': [0, 0, 20, 40], 'tryb': 'kontur', 'podstawa': [12.5, 31],
                         'polys': [[[8, 10], [16, 10], [16, 31], [8, 31]]]}}
        result = qa.wyciecia.metadane(metadata, reguly=rule)
        self.assertEqual(result[0]['podstawa'], [12.5, 31])
        self.assertEqual(result[1]['podstawa'], [5.0, 20])
        self.assertEqual(metadata[0]['podstawa'], [10.0, 40])

    def test_production_shadow_contours_keep_their_foot_inside_the_contour(self):
        rules = qa.load_json(qa.TOOLS / 'obiekty.json')['wyciecia_qa']
        for identifier, rule in rules.items():
            if 'podstawa' not in rule:
                continue
            with self.subTest(identifier=identifier):
                self.assertEqual(rule['tryb'], 'kontur')
                x, y = rule['podstawa']
                points = np.concatenate([np.array(p, np.float64) for p in rule['polys']])
                self.assertTrue(points[:, 0].min() <= x <= points[:, 0].max())
                self.assertLessEqual(abs(y - points[:, 1].max()), 1.0)
                self.assertLess(y, rule['box'][3] + 1)

    def test_half_alpha_halo_is_excluded_and_intentional_green_is_not_flagged(self):
        rgba = np.full((12, 12, 4), (30, 170, 70, 128), np.uint8)
        rgba[3:9, 3:9, 3] = 255
        lookup = {name: np.full((qa.wyciecia.BINY,) * 3, 10.0) for name in ('trawa', 'droga')}
        args = Namespace(brzeg_px=1, min_piksele=1, prog_brzeg=0.35, prog_pole=0.25)
        tree = qa.metrics({'rgba': rgba, 'ppu': 100, 'typ': 'drzewo_lisciaste'}, lookup, args)
        bed = qa.metrics({'rgba': rgba, 'ppu': 100, 'typ': 'rabata_kwiatowa'}, lookup, args)
        self.assertEqual(tree['alfa_255_px'], 36)
        self.assertEqual(tree['alfa_polprzezroczysta_px'], 108)
        self.assertTrue(tree['duzy_udzial_podloza'])
        self.assertFalse(bed['duzy_udzial_podloza'])

    def test_inputs_detect_concurrent_rebuild(self):
        path = qa.ROOT / 'Library/qa-test-not-created'
        first = SimpleNamespace(st_size=6, st_mtime_ns=1)
        changed = SimpleNamespace(st_size=12, st_mtime_ns=2)
        with patch.object(Path, 'resolve', return_value=path), \
                patch.object(Path, 'stat', side_effect=[first, changed]), patch.object(Path, 'read_bytes', return_value=b'before'):
            inputs = qa.Inputs()
            inputs.track(path)
            with self.assertRaisesRegex(RuntimeError, 'zmieniło się'):
                inputs.report()


if __name__ == '__main__':
    unittest.main()
