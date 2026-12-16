"""Build A201 from an extracted A196 Windows release and Mono.Cecil 0.11.6."""
from pathlib import Path
from hashlib import sha256
import json
import xml.etree.ElementTree as ET
import shutil
import subprocess
import sys

root = Path(__file__).resolve().parent
src = root / 'Source'
repo = root.parents[1]
runtime = 'data_Uzay_windows_x86_64'

def plans(source, grid):
    data = json.loads((source/'plans.json').read_text(encoding='utf8'))
    # Plate orientation matches CellShapes. Upper P is a module.
    corners = dict(zip('wxyz!fghijklmnop','abcdefghijklmnop'))
    colors = json.loads((source/'livery.json').read_text(encoding='utf8'))
    fleet = []
    for key, rows in data['plans'].items():
        parts, occupied = [], set()
        for y, row in enumerate(rows):
            for x, c in enumerate(row):
                if c in '.*#':
                    continue
                if c in corners:
                    index = ord(corners[c])-ord('a')
                    base = ('wedge','tri','bevel','round')[index//4]
                    parts.append(dict(part='armor_'+base,x=x+.5,y=y+.5,rot=(index%4)*90))
                    occupied.add((x,y))
                    continue
                name = data['parts'][c]
                part = json.loads((repo/'game/data/parts'/(name+'.json')).read_text(encoding='utf-8-sig'))
                w, h = part['width'], part['height']
                for j in range(y, y+h):
                    for i in range(x, x+w):
                        if rows[j][i] != (c if (i,j)==(x,y) else '*') or (i,j) in occupied:
                            raise ValueError((key, name, i, j))
                        occupied.add((i,j))
                parts.append(dict(part=name,x=x+w/2,y=y+h/2))
        if len(occupied) != sum(c not in '.#' for row in rows for c in row):
            raise ValueError(key)
        shape = [''.join('.' if c=='.' else corners.get(c,'#') for c in row) for row in rows]
        palette, *pattern = colors[key]
        paint = []
        for y, line in enumerate(pattern):
            for x, c in enumerate(line):
                if c=='.' or y>=len(shape) or x>=len(shape[y]) or shape[y][x]=='.':
                    continue
                tint = palette[int(c,16)]
                paint.append(dict(x=x,y=y,layer=0,rgb=int(tint,16)))
        fleet.append(dict(id='deck_'+key.lower(),nameKey='GRID_'+key,hull='hull_cruiser',shape=shape,parts=parts,deck=dict(paint=paint)))
    (grid/'fleet.json').write_text(json.dumps(fleet),encoding='utf8')

def art(out):
    grid = out / 'Grid'
    grid.mkdir(exist_ok=True)
    source = root / 'grid'
    plans(source, grid)
    sprites = set()
    for file in [*source.glob('*.svg'), *(source/'interior').glob('*.svg')]:
        ET.parse(file)
        sprites.add(file.stem)
        shutil.copyfile(file, grid / file.name)
    aliases = {}
    for line in (source/'modules.txt').read_text(encoding='utf8').splitlines():
        if not line or line.startswith('#'):
            continue
        target, *ids = line.split()
        if target not in sprites:
            raise ValueError(target)
        for part in ids:
            if part in aliases:
                raise ValueError(part)
            aliases[part] = target
    if aliases.keys() & sprites:
        raise ValueError(f'Alias masks a sprite: {aliases.keys() & sprites}')
    # Composite the two authored layers in the distribution. Keep the family for fallback.
    fittings = ET.parse(source/'fittings.xml').getroot()
    ids = [path.attrib['id'] for group in fittings for path in group]
    if len(set(ids)) != len(ids) or set(ids) != aliases.keys():
        raise ValueError(('fittings', set(ids) ^ aliases.keys()))
    for group in fittings:
        for path in group:
            name = path.attrib['id']
            base = (grid/(aliases[name]+'.svg')).read_text(encoding='utf8')
            svg = ET.fromstring(base)
            w, h = (int(svg.attrib[key])/32 for key in ('width','height'))
            layer = ET.Element('g',group.attrib,transform=f'scale({w} {h}) translate(3 16) scale(.43)' if not name.startswith('armor_') else f'scale({w} {h}) translate(6 11) scale(.49)')
            layer.append(path)
            composite = base.replace('</svg>',ET.tostring(layer, encoding='unicode')+'</svg>')
            (grid/(name+'.svg')).write_text(composite,encoding='utf8')
    parts = {json.loads(f.read_text(encoding='utf-8-sig'))['id']
             for f in (repo/'game/data/parts').glob('*.json')}
    missing = parts - sprites - aliases.keys()
    if not parts or missing:
        raise ValueError(f'Check part catalog: {missing}')
    variants = json.loads('\n'.join(line for line in (repo/'game/data/variants.json').read_text(encoding='utf-8-sig').splitlines() if not line.strip().startswith('//')))
    excluded = {'corridor','quarters','quarters_large','bunk','door','radiator'}
    badges = {p.attrib['id']:p for p in ET.parse(source/'badges.xml').getroot()}
    for file in (repo/'game/data/parts').glob('*.json'):
        part = json.loads(file.read_text(encoding='utf-8-sig'))
        if part.get('unique') or excluded.intersection(part.get('tags',[])):
            continue
        base = (grid/(part['id']+'.svg')).read_text(encoding='utf8')
        svg = ET.fromstring(base)
        w, h = (int(svg.attrib[key])/32 for key in ('width','height'))
        for v in variants:
            if part['category'] not in v['categories'] or part.get('tier',1)>v.get('maxTier',4):
                continue
            layer = ET.Element('g',transform=f'scale({w} {h})')
            layer.append(badges[v['id']])
            textured = base.replace('</svg>',ET.tostring(layer,encoding='unicode')+'</svg>')
            (grid/(part['id']+'@'+v['id']+'.svg')).write_text(textured,encoding='utf8')
    print(len(parts), 'parts,', len(sprites), 'SVGs')
    shutil.copyfile(source/'modules.txt', grid/'modules.txt')
    strings = (repo/'game/locale/strings.csv').read_text(encoding='utf8')
    labels = [line for line in strings.splitlines() if line.startswith('GRID_')]
    if len({line.split(',')[0] for line in labels}) != len(labels):
        raise ValueError('Duplicate GRID label')
    if not labels or any(len(line.split(',')) != 3 for line in labels):
        raise ValueError('Check GRID strings')
    (grid/'labels.csv').write_text('\n'.join(labels)+'\n',encoding='utf8')
    shutil.copyfile(root / 'GRID.txt', out / 'BASLAT.txt')

def build(base, cecil, out):
    ref = src / 'ref'
    ref.mkdir(exist_ok=True)
    if sha256((base/runtime/'Uzay.dll').read_bytes()).hexdigest() != '38b7146dcc8d57465db83718e80fd5306c3349cd5eb24f16b438eea52cca5fec':
        raise ValueError('Expected original RC7 Uzay.dll')
    if out.is_relative_to(base):
        raise ValueError('Select a separate, new output directory')
    shutil.copytree(base,out)
    for assembly in ('Uzay','GodotSharp'):
        shutil.copyfile(base/runtime/(assembly+'.dll'),ref/(assembly+'.dll'))
    shutil.copyfile(cecil,ref/'Mono.Cecil.dll')
    sim = repo/'src/Uzay.Sim'
    subprocess.run(['dotnet','build',str(sim),'-c','Release','--disable-build-servers'],check=True)
    for folder in (ref, out/runtime):
        shutil.copyfile(sim/'bin/Release/net8.0/Uzay.Sim.dll', folder/'Uzay.Sim.dll')
    subprocess.run(['dotnet','build','Hooks','-c','Release','--disable-build-servers'],cwd=src,check=True)
    subprocess.run(['dotnet','run','--project','Upgrade','--',str(out/runtime/'Uzay.dll')],cwd=src,check=True)
    shutil.copyfile(src/'Hooks/bin/Release/net8.0/SpaceNext.dll',out/runtime/'SpaceNext.dll')
    art(out)
    if '--jit' in sys.argv:
        subprocess.run(['dotnet','run','--project',str(root/'Tests/Jit'),'--',str(out/runtime)],check=True)
    subprocess.run([sys.executable,str(root.parent/'win64-paket.py'),str(out),str(out)+'.zip'],check=True)

if __name__=='__main__':
    build(*(Path(p).resolve() for p in sys.argv[1:] if p!='--jit'))
