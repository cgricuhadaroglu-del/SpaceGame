"""Contract between the flight models, the current workshop and FleetFinishTests."""
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import grid_build


class FleetFinishTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with TemporaryDirectory() as output:
            grid_build.plans(grid_build.root / 'grid', Path(output))
            cls.fleet = json.loads((Path(output) / 'fleet.json').read_text(encoding='utf8'))

    def test_only_appearance_changes_from_contract(self):
        # Released Grid/fleet.json without its paint and finish. Part order is
        # significant: damage, crew buffers and orders reference part indices.
        path = grid_build.repo / 'tests/Uzay.Sim.Tests/Fixtures/fleet-contract.json'
        baseline = json.loads(path.read_text(encoding='utf8'))
        self.assertEqual(12, len(baseline))
        self.assertEqual(len(baseline), len({ship['id'] for ship in baseline}))
        self.assertEqual([s['id'] for s in baseline], [s['id'] for s in self.fleet])
        for original, current in zip(baseline, self.fleet):
            with self.subTest(ship=current['id']):
                self.assertEqual(original, {k: v for k, v in current.items() if k != 'deck'})
                self.assertEqual({'paint', 'finish'}, set(current['deck']))

    def test_each_finish_is_bound_to_its_own_ship(self):
        for ship in self.fleet:
            with self.subTest(ship=ship['id']):
                key = ship['nameKey'].removeprefix('GRID_').lower()
                self.assertEqual('deck_' + key, ship['id'])
                self.assertEqual(key, ship['deck'].get('finish'))
                self.assertTrue(any(m['layer'] == 0 for m in ship['deck']['paint']))
                self.assertTrue(any(m['layer'] == 1 and m['motif'] for m in ship['deck']['paint']))
