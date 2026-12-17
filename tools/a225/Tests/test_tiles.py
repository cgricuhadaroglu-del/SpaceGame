"""Package contract for the square module renderer."""
import json
import re
from pathlib import Path
from itertools import combinations, permutations
import sys
from tempfile import TemporaryDirectory
import unittest
import xml.etree.ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import grid_build
import tilebook


def rendered_shapes(svg):
    """Follow only local references. Unused definitions must not affect coverage."""
    ids = {node.attrib["id"]: node for node in svg.iter() if "id" in node.attrib}
    used = set()
    active = set()

    def visit(node):
        if node in active:
            raise ValueError("Cyclic SVG instance")
        tag = node.tag.rsplit("}", 1)[-1]
        if tag == "defs" or float(node.get("opacity", 1)) == 0:
            return
        if tag == "use":
            ref = next(node.attrib[k] for k in tilebook.LINKS if k in node.attrib)
            active.add(node)
            visit(ids[ref[1:]])
            active.remove(node)
        elif tag in ("polygon", "rect"):
            used.add(tag)
        else:
            for child in node:
                visit(child)

    visit(svg)
    return used


class GridTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def test_all_objects_and_variants_use_grid_geometry(self):
        grid_build.art(self.root)
        assets = self.root / "Grid"
        names = {p.stem for p in assets.glob("*.svg")}
        parts = {}
        for path in (grid_build.repo / "game/data/parts").glob("*.json"):
            part = json.loads(path.read_text(encoding="utf-8-sig"))
            parts[part["id"]] = (part["width"], part["height"])
        self.assertTrue(parts and parts.keys() <= names)
        self.assertTrue({"focus", "shield", "gate", "gate_frame", "suit", "rock"} <= names)
        self.assertTrue(any("@" in n for n in names))
        for file in assets.iterdir():
            if file.name in {"modules.txt", "fleet.json", "labels.csv", "surfaces.json", "hull_light.gdshader"}:
                continue
            self.assertEqual(file.suffix, ".svg", file)
            document = ET.parse(file)
            root = document.getroot()
            w, h = int(root.get("width")), int(root.get("height"))
            _, _, vw, vh = map(float, root.get("viewBox").split())
            self.assertAlmostEqual(w * vh, h * vw, msg=file.name)
            base = file.stem.split("@")[0]
            if base in parts:
                cols, rows = parts[base]
                self.assertEqual(w * rows, h * cols, file.name)
            rects = document.findall(".//{*}rect")
            halves = document.findall(".//{*}polygon")
            self.assertEqual(rendered_shapes(document.getroot()), {"rect", "polygon"}, file)
            for triangle in halves:
                tilebook.check_triangle(triangle.get("points"))
            for r in rects:
                self.assertEqual(r.attrib["width"], r.attrib["height"], file)

    def test_overlays_use_grid_cells(self):
        hooks = grid_build.src / "Hooks"
        sources = list(hooks.glob("*.cs"))
        project = ET.parse(hooks / "SpaceNext.csproj")
        sources.extend(hooks / node.get("Include") for node in project.findall(".//Compile"))
        freeform = re.compile(r"\.Draw(?:Line|Polyline|Rect|Circle|Arc|Polygon|ColoredPolygon|Primitive)\s*\(")
        self.assertTrue(sources)
        for source in sources:
            self.assertNotRegex(source.read_text(), freeform, str(source))

    def test_inactive_shapes_do_not_count(self):
        svg = ET.fromstring('<svg><defs><g id="half"><polygon/></g></defs>'
                            '<rect/><use href="#half" opacity="0"/></svg>')
        self.assertEqual(rendered_shapes(svg), {"rect"})
        svg[-1].set("opacity", "1")
        self.assertEqual(rendered_shapes(svg), {"rect", "polygon"})
        with self.assertRaises(ValueError):
            rendered_shapes(ET.fromstring('<svg><g id="loop"><use href="#loop"/></g></svg>'))

    def test_compiler_rejects_empty_and_cyclic_instances(self):
        doc = self.root / "composition.svg"
        tile = '<rect width="1" height="1"/>'
        for body in (
            f'<defs><g id="unused">{tile}</g></defs>',
            f'<g opacity="0">{tile}</g>',
            f'<g fill-opacity="0">{tile}</g>',
            f'<g fill="none">{tile}</g>',
            f'<defs><g id="hidden">{tile}</g></defs><use href="#hidden" opacity="0"/>',
            f'<g id="a"><use href="#a"/></g>{tile}',
            f'{tile}<defs><g id="a"><use href="#b"/></g><g id="b"><use href="#a"/></g></defs>',
        ):
            with self.subTest(body=body):
                source = f'<svg width="4" height="4" viewBox="0 0 4 4">{body}</svg>'
                doc.write_text(source)
                with self.assertRaises(ValueError):
                    tilebook.compile_cells(doc)
                self.assertEqual(doc.read_text(), source)

    def test_compiler_accepts_reused_visible_instances(self):
        doc = self.root / "layers.svg"
        doc.write_text('<svg xmlns:xlink="http://www.w3.org/1999/xlink" '
                       'width="4" height="4" viewBox="0 0 4 4">'
                       '<defs><rect id="tile" width="1" height="1"/>'
                       '<g id="pair"><use href="#tile"/><use xlink:href="#tile" x="1"/></g></defs>'
                       '<use href="#pair" opacity="0"/>'
                       '<g fill="none" fill-opacity="0"><use href="#pair" fill="#ffeedd" fill-opacity="1"/></g>'
                       '<use href="#pair" y="1"/></svg>')
        self.assertEqual(tilebook.compile_cells(doc), (1, 0))
        self.assertEqual(rendered_shapes(ET.parse(doc).getroot()), {"rect"})

    def test_hull_markings_use_occupied_cells(self):
        source = grid_build.root / 'grid'
        grid_build.plans(source, self.root)
        fleet = json.loads((self.root / 'fleet.json').read_text())
        expected = json.loads((source/'plans.json').read_text())['plans']
        self.assertEqual({p['id'] for p in fleet}, {'deck_'+k.lower() for k in expected})
        for plan in fleet:
            accents = [p for p in plan['deck']['paint'] if p['layer'] == 1]
            self.assertTrue(accents, plan['id'])
            self.assertEqual(len({(p['x'], p['y']) for p in accents}), len(accents))
            for p in accents:
                self.assertNotEqual(plan['shape'][p['y']][p['x']], '.')
                self.assertIn(p['turn'], range(4))
                self.assertIn(p['motif'], range(1, 12))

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

    def test_all_corners_and_windings(self):
        for side in (0.25, 1, 5.5, 32):
            vertices = [(x-3, y+.5) for x in (0, side) for y in (0, side)]
            for corners in combinations(vertices, 3):
                for order in permutations(corners):
                    tilebook.check_triangle(" ".join(f"{x},{y}" for x, y in order))

    def test_only_half_squares_allowed(self):
        for bad in ("", "0,0 2,0", "0,0 4,0 0,3", "0,0 1,1 2,0", "0,0 2,0 1,2",
                    "0,0 0,1 1,1 1,0", "0,0 1,1 0,0", "0,0 1,1 2,2",
                    "0,0 0.3,0 0,0.3", "0,0 NaN,0 0,NaN", "0,0 1m,0 0,1"):
            with self.subTest(bad=bad), self.assertRaises(ValueError):
                tilebook.check_triangle(bad)

    def test_transformed_half_only(self):
        doc = self.root / "sample.svg"
        for transform in ("rotate(90 1 1)", "translate(2 4) scale(.75 -.75)",
                          "scale(-1 1) rotate(270)"):
            doc.write_text(f'<svg width="8" height="8" viewBox="0 0 8 8"><g transform="{transform}">'
                           '<polygon points="0,0 0,4 4,0"/></g></svg>')
            self.assertEqual(tilebook.compile_cells(doc), (0, 1))
        for transform in ("rotate(30)", "rotate(45)", "scale(0)", "scale(1 1.1)",
                          "scale(-2 1)", "matrix(1 1 0 1 0 0)", "translate(20 14) skewY(30)"):
            with self.subTest(transform=transform), self.assertRaises(ValueError):
                tilebook.check_transform(transform)

    def test_layers_cannot_bypass_shape_validation(self):
        doc = self.root / "layer.svg"
        for extra in ('<polygon points="1,1 3,1 1,6"/>', '<svg width="2" height="4"/>',
                      '<polygon points="0,0 4,0 0,4" stroke="red"/>',
                      '<g id="part"/><g id="part"/>', '<use href="outside#part"/>'):
            with self.subTest(layer=extra), self.assertRaises(ValueError):
                doc.write_text('<svg width="8" height="8" viewBox="0 0 8 8">'
                               '<defs><g id="test">' + extra + '</g></defs>'
                               '<use href="#test"/><rect width="3" height="3"/></svg>')
                tilebook.compile_cells(doc)
