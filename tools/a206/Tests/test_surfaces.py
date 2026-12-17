"""The rendering profile is data-only and cannot change the fitted ship."""
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import grid_build


class SurfaceTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        source = grid_build.root / 'grid'
        (self.root/'plans.json').write_bytes((source/'plans.json').read_bytes())
        self.table = json.loads((source/'surfaces.json').read_bytes())

    def validate(self):
        (self.root/'surfaces.json').write_text(json.dumps(self.table), encoding='utf8')
        grid_build.check_surfaces(self.root)

    def test_all_fitted_materials_have_valid_physical_parameters(self):
        self.validate()
        self.assertLess(self.table['truss'][0], self.table['armor_plate'][0])
        self.assertLess(self.table['corridor'][0], self.table['reactor_small'][0])
        self.assertLess(self.table['bridge'][1], self.table['cargo_bay'][1])

    def test_missing_profile_is_rejected(self):
        del self.table['laser']
        with self.assertRaisesRegex(ValueError,'laser'):
            self.validate()

    def test_invalid_parameter_cannot_enter_the_distribution(self):
        for item in ([0,.5,.5], [.5,1.1,.5], [1,1], [1,True,1], [1,.5,float('nan')]):
            with self.subTest(item=item):
                self.table['plate'] = item
                with self.assertRaisesRegex(ValueError,'plate'):
                    self.validate()
