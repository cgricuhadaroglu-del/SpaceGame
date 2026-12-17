"""Godot metadata is deleted exactly once when a script is retired."""
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase
from unittest.mock import patch
import importlib.util

spec = importlib.util.spec_from_file_location('delivery', Path(__file__).resolve().parents[2] / 'astra/astra.py')
delivery = importlib.util.module_from_spec(spec)
spec.loader.exec_module(delivery)


class DeliveryTests(TestCase):
    def test_sidecar_only_and_similarly_named_files_survive_filter(self):
        self.assertEqual(delivery.deletion_roots(['a.cs.uid', 'b.cs', 'b.cs.uid', 'b.cs.import',
                                                  'c.import', 'b.cs.uid.bak', 'b.cs']),
                         ['a.cs.uid', 'b.cs', 'b.cs.uid.bak', 'c.import'])

    def test_apply_old_manifest_with_both_script_and_uid(self):
        with TemporaryDirectory() as tmp, patch.object(delivery, 'ROOT', tmp):
            root = Path(tmp)
            pkg = root / 'patch'
            pkg.mkdir()
            (pkg / 'TESLIM.md').write_text('\n'.join(delivery.TESLIM_HEADS), encoding='utf8')
            (pkg / 'SILINECEK.txt').write_text('Moon.cs\nMoon.cs.uid\n', encoding='utf8')
            for name in ['Moon.cs', 'Moon.cs.uid', 'Moon.cs.import', 'Other.cs.uid']:
                (root / name).touch()
            with redirect_stdout(StringIO()):
                self.assertEqual(delivery.cmd_teslim(str(pkg), True), 0)
            self.assertEqual(sorted(x.name for x in root.iterdir()), ['Other.cs.uid', 'patch'])
