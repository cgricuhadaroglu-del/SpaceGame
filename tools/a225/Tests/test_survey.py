"""Verify the catalogue used in flight, on the chart and in the hangar."""
import csv
import json
from pathlib import Path
import unittest

HOME = Path(__file__).resolve().parents[1]
GAME = HOME.parents[1] / 'game'
GRID = HOME / 'grid'


class SurveyCatalogue(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.galaxy = json.loads((GAME / 'data/galaxy.json').read_text(encoding='utf8'))
        # Orun posts can be in territory owned by another faction.
        cls.styles = {'orun'} | {f['artStyle'] for f in cls.galaxy['factions'] if f['kind'] != 'None'}

    def test_planet_types_match_surface_atlas(self):
        planets = {p['id'] for p in self.galaxy['planetTypes']}
        self.assertEqual(planets, {p.stem[9:] for p in GRID.glob('pr_terra_*.svg')})
        self.assertEqual(len(planets), 6)
        for layer in ('limb_disc','limb_halo','limb_ring_front','limb_ring_back','limb_shadow',
                      'clime_cirrus','clime_storm','clime_giant','clime_moon'):
            self.assertTrue((GRID / f'pr_{layer}.svg').is_file(), layer)

    def test_ports_and_cruisers_have_matching_fittings(self):
        self.assertEqual(len(self.styles), 6)
        for style in self.styles:
            with self.subTest(style=style):
                source = GAME / f'data/ships/{style}_cruiser.json'
                ship = json.loads(source.read_text(encoding='utf8'))
                self.assertEqual(ship['id'], source.stem)
                self.assertEqual(ship.get('look') or ship['race'], style)
                parts = {p.stem for p in GRID.glob(f'pr_fleet_{style}_*.svg')}
                self.assertEqual(parts, {f'pr_fleet_{style}_{suffix}'
                                         for suffix in ('helm', 'lamp', 'core', 'plate')})
                for suffix in ('', '_core'):
                    self.assertTrue((GRID / f'pr_civic_{style}{suffix}.svg').is_file())

    def test_hangar_labels_are_complete_in_both_languages(self):
        with (GAME / 'locale/strings.csv').open(encoding='utf-8-sig', newline='') as handle:
            rows = [r for r in csv.reader(handle) if r]
        keys = {'GRID_CULTURES','GRID_CULTURE_SHIP','GRID_CULTURE_PORT'}
        for style in self.styles:
            keys.update((f'GRID_CIVIC_{style.upper()}', f'SHIP_{style.upper()}_CRUISER'))
        for key in keys:
            matches = [r for r in rows if r[0] == key]
            self.assertEqual(len(matches), 1, key)
            self.assertEqual(len(matches[0]), 3, key)
            for value in matches[0][1:]:
                self.assertTrue(value.strip() and '{' not in value, key)
