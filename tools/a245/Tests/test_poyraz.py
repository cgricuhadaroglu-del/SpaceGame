"""Keep the .NET integration fixture identical to the ship selected in the workshop."""
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import grid_build


class PoyrazTests(unittest.TestCase):
    def test_workshop_poyraz_matches_simulation_fixture(self):
        with TemporaryDirectory() as folder:
            grid_build.plans(grid_build.root / 'grid', Path(folder))
            fleet = json.loads((Path(folder) / 'fleet.json').read_text(encoding='utf8'))

        self.assertEqual(['deck_poyraz'], [b['id'] for b in fleet if b['deck'].get('finish') == 'poyraz'])
        fixture = grid_build.repo / 'tests/Uzay.Sim.Tests/Fixtures/poyraz.json'
        self.assertEqual([json.loads(fixture.read_text(encoding='utf8'))],
                         [b for b in fleet if b['id'] == 'deck_poyraz'])
