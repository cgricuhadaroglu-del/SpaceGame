"""Package contract for the square module renderer."""
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import grid_build
import tilebook


class GridTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def test_all_objects_and_variants_are_square_cells(self):
        grid_build.art(self.root)
        assets = self.root / "Grid"
        names = {p.stem for p in assets.glob("*.svg")}
        parts = {json.loads(p.read_text(encoding="utf-8-sig"))["id"]
                 for p in (grid_build.repo / "game/data/parts").glob("*.json")}
        self.assertTrue(parts and parts <= names)
        self.assertTrue({"focus", "shield", "gate", "gate_frame", "suit", "rock"} <= names)
        self.assertTrue(any("@" in n for n in names))
        for file in assets.iterdir():
            if file.name in {"modules.txt", "fleet.json", "labels.csv"}:
                continue
            self.assertEqual(file.suffix, ".svg", file)
            rects = ET.parse(file).findall(".//{*}rect")
            self.assertTrue(rects, file)
            for r in rects:
                self.assertEqual(r.attrib["width"], r.attrib["height"], file)

    def test_blocks_cover_the_source_run_exactly(self):
        for w, h in ((12, 8), (4, 17), (13, 5), (1, 1)):
            block = ET.Element("rect", x="2", y="3", width=str(w), height=str(h))
            cells = set()
            for group in tilebook.expand_run(block):
                for square in group.iter("rect"):
                    x, y, side = (int(square.attrib[k]) for k in ("x", "y", "width"))
                    self.assertEqual(side, int(square.attrib["height"]))
                    for i in range(side):
                        for j in range(side):
                            self.assertNotIn((x+i, y+j), cells)
                            cells.add((x+i, y+j))
            self.assertEqual(cells, {(2+i, 3+j) for i in range(w) for j in range(h)})

    def test_no_curves_bitmaps_links_or_skew(self):
        doc = self.root / "check.svg"
        for extra in ('<image href="poster.png"/>', '<use href="#missing"/>', '<path d="M0 0"/>',
                      '<circle r="2"/>', '<rect width="1" height="1" rx="1"/>',
                      '<use href="outside.svg#tile"/>', '<g transform="scale(1 2)"/>',
                      '<g transform="rotate(45)"/>', '<g fill="url(#blur)"/>'):
            with self.subTest(extra=extra), self.assertRaises(ValueError):
                doc.write_text('<svg width="32" height="32" viewBox="0 0 32 32">'
                               '<rect width="1" height="1"/>' + extra + '</svg>')
                tilebook.compile_cells(doc)

    def test_non_square_or_ragged_plans_are_rejected(self):
        for rows in ("AA\nA", "AAA\nAAA", "Z.\n."):
            (self.root / "test.tiles").write_text("part 64 64\n" + rows)
            with self.subTest(rows=rows), self.assertRaises(ValueError):
                list(tilebook.read_maps(self.root))
