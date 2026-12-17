"""Read the artist's square cell maps. SVG use references preserve the tile grid."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET

def read_maps(source):
    seen = set()
    for path in sorted(source.glob('*.tiles')):
        for entry in path.read_text(encoding='utf8').strip().split('\n\n'):
            head, *rows = entry.splitlines()
            name, width, height = head.split()
            if not re.fullmatch(r'[a-z0-9_]+',name) or name in seen:
                raise ValueError(f'{path}: invalid or duplicate name {name}')
            seen.add(name)
            if not rows or not rows[0] or any(len(r) != len(rows[0]) for r in rows):
                raise ValueError(f'{name}: unequal row widths {[len(r) for r in rows]}')
            if int(width)*len(rows) != int(height)*len(rows[0]):
                raise ValueError(f'{name}: non-square modules')
            yield name, int(width), int(height), rows

def assemble(source: Path, grid: Path, sprites: set):
    book = ET.parse(source / 'hardware.xml').getroot()
    parts = {group.attrib['id']: ET.tostring(group,encoding='unicode').strip() for group in book}
    if len(parts) != len(book) or any(elem.tag != 'rect' for group in book for elem in group):
        raise ValueError('Invalid cell library')
    for name, width, height, rows in read_maps(source):
        if name in sprites:
            raise ValueError(f'Duplicate asset {name}')
        keys = set(''.join(rows)) - {'.'}
        if not keys or not keys <= parts.keys():
            raise ValueError(f'{name}: unknown tile(s) {keys - parts.keys()}')
        # The SVG coordinate system is the original art viewport. Keep it stable
        # when badges and equipment layers are added by the package builder.
        scale = width / (8 * len(rows[0]))
        content = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">',
                   '<defs>', *(parts[k] for k in sorted(keys)), '</defs>', f'<g transform="scale({scale})">']
        for y, line in enumerate(rows):
            content.append(''.join(f'<use href="#{k}" x="{x*8}" y="{y*8}"/>' for x,k in enumerate(line) if k != '.'))
        content.extend(['</g>', '</svg>', ''])
        (grid / (name + '.svg')).write_text('\n'.join(content), encoding='utf8')
        sprites.add(name)

# Source maps can use a rectangular run of equal-colour cells as shorthand.
# In the package even a long seam consists of individual square tiles.
def expand_run(element):
    x, y, w, h = (float(element.get(k, "0")) for k in ("x", "y", "width", "height"))
    if min(w, h) <= 0 or any(abs(v) > 8192 or v*4 != int(v*4) for v in (x, y, w, h)):
        raise ValueError("Cell bounds must use the quarter-unit lattice")
    if w == h:
        yield element
        return
    style = {k:v for k,v in element.attrib.items() if k not in ("x","y","width","height")}
    # Keep the id, opacity and transform on the complete group, if present.
    group = ET.Element(element.tag[:-4] + "g", style)
    while w and h:
        size = min(w, h)
        ET.SubElement(group, element.tag, x=f"{x:g}", y=f"{y:g}", width=f"{size:g}", height=f"{size:g}")
        if w >= h:
            x, w = x+size, w-size
        else:
            y, h = y+size, h-size
    yield group

def check_transform(value):
    for step in value.strip().split(")")[:-1]:
        op, params = step.strip().split("(")
        args = [float(x) for x in params.replace(",", " ").split()]
        if op == 'translate' and len(args) in (1,2):
            continue
        if op == 'rotate' and len(args) in (1,3) and args[0] % 90 == 0:
            continue
        if op == 'scale' and len(args) in (1,2) and abs(args[0]) == abs(args[-1]) > 0:
            continue
        raise ValueError("Non-grid transform " + value)
    if value and not value.strip().endswith(")"):
        raise ValueError("Malformed transform " + value)

def compile_cells(path):
    allowed = {"width", "height", "viewBox", "fill", "opacity", "fill-opacity", "x", "y",
               "id", "href", "{http://www.w3.org/1999/xlink}href", "transform"}
    tree = ET.parse(path)
    root = tree.getroot()
    _, _, w, h = map(float, root.attrib['viewBox'].split())
    if w * float(root.attrib["height"]) != h * float(root.attrib["width"]):
        raise ValueError(f"Distorted viewport in {path.name}")
    ids = {node.get("id") for node in tree.iter() if node.get("id")}
    for node in list(tree.iter()):
        kind = node.tag.rsplit("}", 1)[-1]
        if kind not in {"svg", "defs", "g", "rect", "use"} or node.attrib.keys()-allowed:
            raise ValueError(f"{path.name}: forbidden element or attribute {node.tag} {node.attrib.keys()-allowed}")
        if "url(" in node.get("fill", "").lower():
            raise ValueError(f"{path.name}: unexpected paint source")
        for key, ref in node.attrib.items():
            if key.endswith("href") and (not ref.startswith("#") or ref[1:] not in ids):
                raise ValueError(f"{path.name}: unresolved or external cell {ref}")
        check_transform(node.get("transform", ""))
        if len(node):
            node[:] = [part for child in node
                       for part in (expand_run(child) if child.tag.rsplit("}",1)[-1]=="rect" else (child,))]
    rects = list(tree.iterfind(".//{*}rect"))
    if not rects or any(r.get("width") != r.get("height") for r in rects):
        raise ValueError(f"{path.name}: expected only square cells")
    tree.write(path, encoding="unicode")
    return len(rects)
