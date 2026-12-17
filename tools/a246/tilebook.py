"""Assemble hand-authored A246 cell maps and enforce square or half-square geometry."""
from pathlib import Path
from math import isfinite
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

def symbol_table(root):
    groups = {g.attrib['id']: g for g in root}
    if len(groups) != len(root) or any(g.tag != 'g' for g in root):
        raise ValueError('Expected unique named cell groups')
    return groups


def detail_layer(layer, symbols):
    """Include only the inlays actually used by this plan, in dependency order."""
    included = {}
    visiting = set()

    def include(node):
        for use in node.iter('use'):
            key = use.attrib['href'].removeprefix('#')
            if key in visiting or key not in symbols:
                raise ValueError(f'Invalid detail reference {key}')
            if key not in included:
                visiting.add(key)
                include(symbols[key])
                visiting.remove(key)
                included[key] = ET.tostring(symbols[key], encoding='unicode')

    if layer is None:
        return [], ''
    include(layer)
    layer.set("id", "detail_" + layer.attrib["id"])
    return list(included.values()), ET.tostring(layer, encoding='unicode')


def assemble(source: Path, grid: Path, sprites: set):
    book = ET.parse(source / 'hardware.xml').getroot()
    parts = {key: ET.tostring(group, encoding='unicode') for key, group in symbol_table(book).items()}
    symbols = symbol_table(ET.parse(source / 'inlays.xml').getroot())
    layers = symbol_table(ET.parse(source / 'details.xml').getroot())
    for name, width, height, rows in read_maps(source):
        if name in sprites:
            raise ValueError(f'Duplicate asset {name}')
        keys = set(''.join(rows)) - {'.'}
        if not keys or not keys <= parts.keys():
            raise ValueError(f'{name}: unknown tile(s) {keys - parts.keys()}')
        # The SVG coordinate system is the original art viewport. Keep it stable
        # when badges and equipment layers are added by the package builder.
        scale = width / (8 * len(rows[0]))
        details, overlay = detail_layer(layers.pop(name, None), symbols)
        content = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">',
                   '<defs>', *(parts[k] for k in sorted(keys)), *details, '</defs>', f'<g transform="scale({scale})">']
        for y, line in enumerate(rows):
            content.append(''.join(f'<use href="#{k}" x="{x*8}" y="{y*8}"/>' for x,k in enumerate(line) if k != '.'))
        content.extend(['</g>', overlay, '</svg>', ''])
        (grid / (name + '.svg')).write_text('\n'.join(content), encoding='utf8')
        sprites.add(name)
    if layers:
        raise ValueError(f'Unknown detailed plans {sorted(layers)}')


# Source maps can use a rectangular run of equal-colour cells as shorthand.
# In the package even a long seam consists of individual square tiles.
def expand_run(element):
    x, y, w, h = (float(element.get(k, "0")) for k in ("x", "y", "width", "height"))
    if min(w, h) <= 0 or not on_grid((x, y, w, h)):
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


def on_grid(values):
    return all(isfinite(v) and abs(v) <= 8192 and (4*v).is_integer() for v in values)


def numbers(text):
    tokens = re.split(r'\s*,\s*|\s+', text.strip())
    if any(not re.fullmatch(r'[+-]?(?:[0-9]+\.?[0-9]*|\.[0-9]+)', t) for t in tokens):
        raise ValueError(f'Invalid coordinates {text}')
    values = [float(t) for t in tokens]
    if not all(isfinite(v) for v in values):
        raise ValueError('Non-finite coordinate')
    return values


def check_triangle(points):
    # Three different corners of an axis-aligned square. This excludes tilted
    # diamonds, unequal legs, collinear points and arbitrary polygon contours.
    coords = numbers(points)
    if len(coords) != 6 or not on_grid(coords):
        raise ValueError(f'Expected three corners on the cell grid: {points}')
    x, y = coords[::2], coords[1::2]
    if (len(set(zip(x, y))) != 3 or len(set(x)) != 2 or len(set(y)) != 2
            or max(x)-min(x) != max(y)-min(y)):
        raise ValueError(f'Not a diagonal half of a square: {points}')


def check_transform(value):
    rest = value.strip()
    while rest:
        step = re.match(r'(translate|rotate|scale)\s*\(([^()]*)\)', rest)
        if not step:
            raise ValueError('Malformed transform ' + value)
        op, params = step.groups()
        rest = rest[step.end():].lstrip()
        args = numbers(params)
        if op == 'translate' and len(args) in (1, 2):
            continue
        if op == 'rotate' and len(args) in (1, 3) and args[0] % 90 == 0:
            continue
        if op == 'scale' and len(args) in (1, 2) and abs(args[0]) == abs(args[-1]) > 0:
            continue
        raise ValueError('Non-grid transform ' + value)


COMMON = {'id', 'transform', 'opacity', 'fill', 'fill-opacity'}
LINKS = {'href', '{http://www.w3.org/1999/xlink}href'}
ALLOWED = {
    'svg': {'width', 'height', 'viewBox'},
    'defs': {'id'},
    'g': COMMON,
    'rect': COMMON | {'width', 'height', 'x', 'y'},
    'polygon': COMMON | {'points'},
    'use': COMMON | LINKS | {'x', 'y'},
}


def validate_composition(root):
    """Check all local instances, counting only cells visible from the SVG root."""
    symbols = {node.attrib['id']: node for node in root.iter() if 'id' in node.attrib}
    active = set()
    checked = set()
    visible = False

    def positive(value):
        amount = float(value.strip().removesuffix('%'))
        if not isfinite(amount):
            raise ValueError('Non-finite opacity')
        return amount > 0

    def visit(node, shown=True, painted=True, opaque=True):
        nonlocal visible
        if node in active:
            raise ValueError('Cyclic SVG instance')
        kind = node.tag.rsplit('}', 1)[-1]
        # A group opacity cannot be overridden. Fill properties can be.
        shown = shown and kind != 'defs' and positive(node.get('opacity', '1'))
        if 'fill-opacity' in node.attrib:
            opaque = positive(node.attrib['fill-opacity'])
        if 'fill' in node.attrib:
            color = node.attrib['fill'].strip().lower()
            painted = color not in ('none', 'transparent') and not re.fullmatch(
                r'#[0-9a-f]{3}0|#[0-9a-f]{6}00', color)
        if kind in ('rect', 'polygon'):
            visible |= shown and painted and opaque
            return
        # Cache shared subtrees by inherited paint, never short-circuit after
        # finding visible art. A second branch may contain a circular reference.
        state = node, shown, painted, opaque
        if state in checked:
            return
        active.add(node)
        if kind == 'use':
            ref = next(node.attrib[k] for k in LINKS if k in node.attrib)
            visit(symbols[ref[1:]], shown, painted, opaque)
        else:
            for child in node:
                visit(child, shown, painted, opaque)
        active.remove(node)
        checked.add(state)

    visit(root)
    if not visible:
        raise ValueError('No visible square or half-square')


def compile_cells(path):
    """Validate the complete composite, including variants, then expand colour runs."""
    tree = ET.parse(path)
    root = tree.getroot()
    _, _, w, h = numbers(root.get('viewBox', ''))
    width, height = (float(root.get(k, 0)) for k in ('width', 'height'))
    if min(width, height, w, h) <= 0 or w * height != h * width:
        raise ValueError(f'Distorted viewport in {path.name}')
    ids = [node.get('id') for node in tree.iter() if node.get('id')]
    if len(ids) != len(set(ids)):
        raise ValueError(f'Duplicate cell name in {path.name}')
    ids = set(ids)
    tag = lambda n: n.tag.rsplit('}', 1)[-1]
    for node in list(tree.iter()):
        kind = tag(node)
        if ((node is root) != (kind == 'svg') or kind not in ALLOWED
                or node.attrib.keys() - ALLOWED[kind] or (len(node) and kind in ('rect','use','polygon'))):
            raise ValueError(f'{path.name}: invalid cell {kind} {node.attrib.keys()-ALLOWED.get(kind,set())}')
        if 'url(' in node.get('fill', '').lower():
            raise ValueError(f'{path.name}: unexpected paint source')
        if kind == 'use':
            refs = [node.get(k) for k in LINKS if k in node.attrib]
            if len(refs) != 1 or not refs[0].startswith('#') or refs[0][1:] not in ids:
                raise ValueError(f'{path.name}: unresolved or external cell {refs}')
        try:
            check_transform(node.get('transform', ''))
            if kind == 'polygon':
                check_triangle(node.get('points', ''))
            if len(node):
                node[:] = [part for child in node
                           for part in (expand_run(child) if tag(child) == 'rect' else (child,))]
        except ValueError as exc:
            raise ValueError(f'{path.name}: {exc}') from exc
    rects = list(tree.iterfind('.//{*}rect'))
    triangles = list(tree.iterfind('.//{*}polygon'))
    if (not rects and not triangles) or any(float(r.get('width')) != float(r.get('height')) for r in rects):
        raise ValueError(f'{path.name}: empty or invalid geometry')
    try:
        validate_composition(root)
    except ValueError as exc:
        raise ValueError(f'{path.name}: {exc}') from exc
    tree.write(path, encoding='unicode')
    return len(rects), len(triangles)
