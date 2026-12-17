"""Build the A246 Windows distribution with .NET 8 and Mono.Cecil 0.11.6."""
from pathlib import Path
from hashlib import sha256
from math import ceil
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
    marks = json.loads((source/'markings.json').read_text(encoding='utf8'))
    if marks.keys() != data['plans'].keys() or colors.keys() != marks.keys():
        raise ValueError('Missing hull paint plan')
    # Stable motif slots used by the editor and saved Mark records.
    motifs = "coat bar cut slash wing two star trim bend taper split crest".split()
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
        marked = set()
        for x, y, motif, turn, tint in marks[key]:
            if (not 0 <= y < len(shape) or not 0 <= x < len(shape[y]) or shape[y][x] == '.'
                    or (x, y) in marked or turn not in range(4) or not 0 <= tint < len(palette)
                    or motif not in motifs[1:]):
                raise ValueError(f'Invalid hull marking on {key} at {x}, {y}')
            marked.add((x, y))
            paint.append(dict(x=x, y=y, layer=1, motif=motifs.index(motif), turn=turn,
                              rgb=int(palette[tint], 16)))
        fleet.append(dict(id='deck_'+key.lower(),nameKey='GRID_'+key,hull='hull_cruiser',shape=shape,parts=parts,deck=dict(paint=paint, finish=key.lower())))
    (grid/'fleet.json').write_text(json.dumps(fleet),encoding='utf8')

def fit_module(svg, part):
    """Expand the canvas around the original art, including its fittings."""
    width, height = int(svg.attrib['width']), int(svg.attrib['height'])
    cols, rows = part['width'], part['height']
    if width * rows == height * cols:
        return False
    # Even pitch keeps centered edges on whole pixels. The runtime rotates
    # this unrotated footprint once, without having to stretch the artwork.
    pitch = 2 * ceil(max(width / cols, height / rows) / 2)
    px, py = cols * pitch, rows * pitch
    box = svg.get('viewBox', f'0 0 {width} {height}')
    x, y, w, h = map(float, box.replace(',', ' ').split())
    scale = max(w / width, h / height)
    left, top = x + (w - px * scale) / 2, y + (h - py * scale) / 2
    svg.set('viewBox', f'{left:g} {top:g} {px * scale:g} {py * scale:g}')
    svg.set('width', str(px))
    svg.set('height', str(py))
    return True

def check_surfaces(source):
    table = json.loads((source/'surfaces.json').read_text(encoding='utf8'))
    plans = json.loads((source/'plans.json').read_text(encoding='utf8'))
    expected = {'deck','armor_corner','plate','truss','armor_ceramic','titan_plate','fired_plate',
                'armor_bio','armor_crystal','salvage_plate', *plans['parts'].values()}
    if not expected <= table.keys():
        raise ValueError(f'Missing surface properties: {sorted(expected-table.keys())}')
    for name, material in table.items():
        if (not isinstance(material, list) or len(material) != 3 or
                any(type(v) not in (int,float) or not 0 < v <= 1 for v in material)):
            raise ValueError(f'Invalid surface height, roughness or metal response for {name}')

def art(out):
    if __package__:
        from .tilebook import assemble, compile_cells
    else:
        from tilebook import assemble, compile_cells
    ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")
    grid = out / 'Grid'
    grid.mkdir(exist_ok=True)
    source = root / 'grid'
    plans(source, grid)
    check_surfaces(source)
    for name in ('surfaces.json','hull_light.gdshader'):
        shutil.copyfile(source/name,grid/name)
    sprites = set()
    for file in [*source.glob('*.svg'), *(source/'interior').glob('*.svg')]:
        ET.parse(file)
        if file.stem in sprites:
            raise ValueError("Duplicate sprite: " + file.stem)
        sprites.add(file.stem)
        shutil.copyfile(file, grid / file.name)
    assemble(source, grid, sprites)
    # The renderer consumes these layers directly. Fail before packaging if any
    # is absent, rather than letting a generic hull tile stand in for it.
    required = {
        "pr_alarm_fork", "pr_alarm_sill", "pr_bin_cell", "pr_bin_rocket",
        "pr_bin_shell", "pr_bin_socket", "pr_drydock_burn", "pr_drydock_head",
        "pr_drydock_keel", "pr_drydock_mule", "pr_drydock_panel", "pr_drydock_rail",
        "pr_drydock_window", "pr_ember_core", "pr_ember_scar", "pr_hand_brace",
        "pr_hand_lever", "pr_hand_press", "pr_hand_rotor", "pr_hand_yoke",
        "pr_line_berth", "pr_line_board", "pr_line_coil", "pr_line_kit",
        "pr_line_spindle", "pr_line_tools", "pr_line_tread", "pr_route_chevron",
        "pr_rupture_field", "pr_rupture_shear", "pr_strike_arc", "pr_strike_chips",
        "pr_strike_laser", "pr_strike_plasma", "pr_strike_rail", "pr_strike_wave",
        "pr_watch_relay", "pr_round_case", "pr_quiet_skin", "pr_mission_pin", "pr_watch_wing", "pr_watch_ping", "pr_watch_tug", "pr_watch_archive", "pr_watch_lifeboat", "pr_watch_recorder", "pr_salvage_claw", "pr_yard_lamp",
        "pr_forge_seam", "pr_forge_catch", "pr_forge_belt", "pr_forge_vent", "pr_forge_flange",
        "pr_lift_talon", "pr_lift_rounds", "pr_lift_battery", "pr_lift_rocket", "pr_lift_charge", "pr_lift_yoke", "pr_lift_beacon",
        "pr_deck_tread", "pr_deck_sill", "pr_deck_console", "pr_deck_conduit", "pr_deck_locker", "pr_deck_readout", "pr_deck_guides",
        "pr_nova_corona", "pr_nova_cinder", "pr_nova_vent", "pr_field_crack", "pr_field_stitch", "pr_lance_focus", "pr_jet_diamond",
        "pr_quay_roller", "pr_quay_seam", "pr_quay_lens", "pr_quay_jig", "pr_quay_anneal",
        "pr_portal_bus", "pr_portal_phase", "pr_beacon_trace", "pr_drift_shoal", "pr_clime_vortex", "pr_clime_scarp", "pr_clime_surge", "pr_crag_ledge", "pr_lode_filament", "pr_bore_rupture",
        "pr_keel_kehribar", "pr_keel_mavi", "pr_keel_korsan", "pr_keel_kul", "pr_keel_orgu", "pr_keel_orun",
        "pr_cowl_rim", "pr_cowl_service", "pr_cowl_spar", "pr_cowl_intake",
        "echo_receiver", "echo_sweep", "pr_chip_socket", "pr_chip_filament", "pr_chip_fin",
        "pr_breach_edge", "pr_breach_cavity", "pr_breach_stitch", "pr_breach_heat",
        "pr_wreck_spar", "pr_wreck_pump", "pr_wreck_afterheat", "pr_wreck_sever",
        "pr_suit_pivot", "pr_suit_forearm", "pr_suit_sole", "pr_suit_visor", "pr_suit_lamp",
        "pr_hatch_rail", "pr_hatch_panes", "pr_hatch_guides",
        "pr_ui_doors", "pr_room_offline", "pr_hatch_passage",
        "pr_feed_well", "pr_feed_leaf", "pr_feed_cell", "pr_feed_shell", "pr_feed_rocket",
        "pr_ord_lens", "pr_ord_ram", "pr_ord_hatch", "pr_ord_sled", "pr_ord_rail", "pr_ord_drum", "pr_ord_rotor",
        "pr_flash_lance", "pr_flash_crown", "pr_flash_inductor", "pr_flash_boost", "pr_flash_spall",
        "pr_casing_compact", "pr_casing_fairing", "pr_casing_rotor", "pr_casing_charge",
        "pr_relief_spine", "pr_relief_strake", "pr_relief_vent",
        "pr_relief_clamp", "pr_relief_socket", "pr_relief_tab",
        "pr_civic_kehribar", "pr_civic_kehribar_core", "pr_civic_korsan",
        "pr_civic_korsan_core", "pr_civic_kul", "pr_civic_kul_core",
        "pr_civic_mavi", "pr_civic_mavi_core", "pr_civic_orgu",
        "pr_civic_orgu_core", "pr_civic_orun", "pr_civic_orun_core",
        "pr_civic_signal", "pr_clime_cirrus", "pr_clime_giant",
        "pr_clime_moon", "pr_clime_storm", "pr_fleet_kehribar_core",
        "pr_fleet_kehribar_helm", "pr_fleet_kehribar_lamp", "pr_fleet_kehribar_plate",
        "pr_fleet_korsan_core", "pr_fleet_korsan_helm", "pr_fleet_korsan_lamp",
        "pr_fleet_korsan_plate", "pr_fleet_kul_core", "pr_fleet_kul_helm",
        "pr_fleet_kul_lamp", "pr_fleet_kul_plate", "pr_fleet_mavi_core",
        "pr_fleet_mavi_helm", "pr_fleet_mavi_lamp", "pr_fleet_mavi_plate",
        "pr_fleet_orgu_core", "pr_fleet_orgu_helm", "pr_fleet_orgu_lamp",
        "pr_fleet_orgu_plate", "pr_fleet_orun_core", "pr_fleet_orun_helm",
        "pr_fleet_orun_lamp", "pr_fleet_orun_plate", "pr_limb_disc",
        "pr_limb_halo", "pr_limb_ring_back", "pr_limb_ring_front",
        "pr_limb_shadow", "pr_terra_desert", "pr_terra_gas",
        "pr_terra_ice", "pr_terra_lava", "pr_terra_ocean",
        "pr_terra_rock",
        "pr_console_epaulet", "pr_console_socket", "pr_crest_kehribar",
        "pr_crest_korsan", "pr_crest_kul", "pr_crest_mavi",
        "pr_crest_orgu", "pr_crest_orun", "pr_insignia_kehribar",
        "pr_insignia_kehribar_lane", "pr_insignia_korsan", "pr_insignia_korsan_lane",
        "pr_insignia_kul", "pr_insignia_kul_lane", "pr_insignia_mavi",
        "pr_insignia_mavi_lane", "pr_insignia_orgu", "pr_insignia_orgu_lane",
        "pr_insignia_orun", "pr_insignia_orun_lane", "pr_radar_marks",
        "pr_radar_scope", "pr_radar_sweep", "pr_ui_back",
        "pr_ui_battery", "pr_ui_book", "pr_ui_cargo",
        "pr_ui_clock", "pr_ui_coin", "pr_ui_culture",
        "pr_ui_danger", "pr_ui_exit", "pr_ui_fire",
        "pr_ui_fleet", "pr_ui_hangar", "pr_ui_help",
        "pr_ui_hull", "pr_ui_intel", "pr_ui_map",
        "pr_ui_pause", "pr_ui_pilot", "pr_ui_play",
        "pr_ui_port", "pr_ui_power", "pr_ui_redo",
        "pr_ui_repair", "pr_ui_resume", "pr_ui_rotate",
        "pr_ui_save", "pr_ui_scan", "pr_ui_settings",
        "pr_ui_shield", "pr_ui_ship", "pr_ui_speed",
        "pr_ui_trash", "pr_ui_undo", "pr_ui_workshop",
        "pr_yard_grip", "pr_yard_mesh",
        "pr_bore_aura", "pr_bore_chip", "pr_bore_cut", "pr_bore_dust",
        "pr_bore_slag", "pr_bore_socket", "pr_bore_spark", "pr_bore_wake",
        "pr_cliff_cut", "pr_crag_a", "pr_crag_b", "pr_crag_c",
        "pr_crag_core", "pr_crag_d", "pr_crag_drop", "pr_crag_lip",
        "pr_crag_rim", "pr_crag_split", "pr_drift", "pr_lode_copper",
        "pr_lode_crystal", "pr_lode_glint", "pr_lode_ice", "pr_lode_iron",
        "pr_lode_thread", "pr_lode_void", "pr_ray_column", "pr_ray_halo",
        "pr_ray_lens", "pr_ray_packet",
        "pr_gas_dust", "pr_gas_ion", "pr_gas_motes", "pr_gas_shoal",
        "pr_gas_veil", "pr_gas_well", "pr_night", "pr_sol_corona",
        "pr_sol_flash", "pr_sol_granules", "pr_sol_loop", "pr_sol_skin",
        "pr_sol_umbra", "pr_star_far", "pr_star_mid", "pr_star_near",
        "pr_veil_bank", "pr_veil_plume", "pr_veil_rift",
        "pr_bay_casing", "pr_bay_clamp", "pr_bay_lights", "pr_bay_pit",
        "pr_bay_shutter", "pr_bot_arc", "pr_bot_body", "pr_bot_chip",
        "pr_bot_link", "pr_bot_rest", "pr_bot_torch", "pr_hoist_alloy",
        "pr_hoist_core", "pr_hoist_jaw", "pr_hoist_lamp", "pr_hoist_motor",
        "pr_hoist_ore", "pr_hoist_parcel", "pr_hoist_rail", "pr_hoist_seed",
        "pr_hoist_shoe", "pr_hoist_tanks", "pr_hoist_tray", "pr_orbit_bearing",
        "pr_orbit_carousel", "pr_orbit_crystal", "pr_orbit_cutter", "pr_orbit_glass",
        "pr_orbit_inspector", "pr_orbit_irrigator", "pr_orbit_kiln", "pr_orbit_press",
        "pr_orbit_race", "pr_orbit_scanner", "pr_orbit_slag", "pr_orbit_turbine",
        "pr_orbit_vent",
        "pr_fix_clamp", "pr_fix_lid", "pr_fix_relay", "pr_fix_socket",
        "pr_fix_swarf", "pr_fix_tray", "pr_hab_lamp", "pr_hab_scope",
        "pr_hab_signal", "pr_hab_work", "pr_hand_cuffs", "pr_hand_sling",
        "pr_hatch_bolt", "pr_hatch_sensor", "pr_hatch_sill", "pr_lane_grate",
        "pr_stow_catch", "pr_stow_cradle", "pr_stow_guide", "pr_stow_lamp",
        "pr_suit_band", "pr_suit_carrier", "pr_suit_glint", "pr_suit_harness",
        "pr_suit_sentry", "pr_suit_shell", "pr_suit_technician", "pr_watch_pad",
        "pr_watch_screen", "pr_watch_shadow",
        "pr_blast_billow", "pr_blast_cookoff", "pr_blast_embers", "pr_blast_fission",
        "pr_blast_igniter", "pr_blast_shock", "pr_blast_spall", "pr_blast_vapour",
        "pr_field_crest", "pr_field_facet", "pr_field_shard", "pr_field_touch",
        "pr_fire_flame", "pr_fire_motes", "pr_fire_nozzle", "pr_fire_plume",
        "pr_fire_short", "pr_fire_spray", "pr_fire_wisp", "pr_melt_lip",
        "pr_melt_pool", "pr_melt_sparks", "pr_round_bolt", "pr_round_exhaust",
        "pr_round_fork", "pr_round_ion", "pr_round_nova", "pr_round_plasma",
        "pr_round_rail", "pr_round_rocket", "pr_round_shell", "pr_round_slug",
        "pr_round_torpedo", "pr_shard_bus", "pr_shard_filament", "pr_shard_rib",
        "pr_shard_slag",
        "pr_bearing", "pr_contacts", "pr_crew_arc", "pr_crew_arm",
        "pr_crew_boot", "pr_crew_console", "pr_crew_driver", "pr_crew_grip",
        "pr_debris_cinder", "pr_debris_plate", "pr_debris_seam", "pr_debris_strut",
        "pr_dynamos", "pr_gun_arc", "pr_gun_blast", "pr_gun_bolt",
        "pr_gun_brass", "pr_gun_cell", "pr_gun_ring", "pr_gun_shutter",
        "pr_impeller", "pr_jet_collar", "pr_jet_ignition", "pr_jet_knot",
        "pr_jet_throat", "pr_jet_vane", "pr_jet_wave", "pr_louvres",
        "pr_socket", "pr_works_billet", "pr_works_bridge", "pr_works_die",
        "pr_works_gate", "pr_works_grip", "pr_works_heat", "pr_works_louver",
        "pr_works_roller",
        'pr_lock', 'pr_scuff', 'pr_abrade', 'pr_torn',
        'pr_scar_1', 'pr_scar_2', 'pr_scar_3', 'pr_rift_1', 'pr_rift_2', 'pr_rift_3',
        'pr_sill', 'pr_skin_b', 'pr_skin_c', 'raider_plate_b', 'raider_plate_c',
        'pr_aero', 'pr_bevel', 'pr_cabin', 'pr_coil',
        'pr_drill_light', 'pr_fabricator', 'pr_foundry', 'pr_freight',
        'pr_mill', 'pr_mining_laser', 'pr_point_defense', 'pr_refinery',
        'pr_repair_bay', 'pr_rescue', 'pr_round', 'pr_stripe',
        'pr_tri', 'pr_truss',
        'berth_chevron', 'berth_lights', 'berth_strip', 'nav_focus',
        'nav_grid', 'nav_orbit', 'nav_signal', 'nav_stars',
        'raider_bridge', 'raider_core', 'raider_engine_medium', 'raider_engine_small',
        'raider_gun', 'raider_laser', 'raider_launcher', 'raider_plate',
        'raider_rim', 'raider_vent', 'station_alien', 'station_factory',
        'station_farm', 'station_forge', 'station_mining', 'station_refinery',
        'pr_armor_plate', 'pr_band', 'pr_barrel', 'pr_bridge',
        'pr_cannon', 'pr_canopy', 'pr_cargo_bay', 'pr_carry_ammo',
        'pr_carry_cell', 'pr_chine', 'pr_core_light', 'pr_corridor',
        'pr_edge', 'pr_emitter', 'pr_engine_medium', 'pr_engine_small',
        'pr_fairing', 'pr_hatch', 'pr_heat', 'pr_jamb',
        'pr_keel', 'pr_laser', 'pr_missile_magazine', 'pr_quarters',
        'pr_radiator', 'pr_reactor_small', 'pr_scanner', 'pr_shield_generator',
        'pr_skin', 'pr_suit', 'pr_suit_trim', 'pr_wall',
        'gate', 'gate_frame', 'gate_flux', 'gate_lamps', 'gate_rotor', 'gate_seal',
        'traffic_courier', 'traffic_tug', 'traffic_freighter', 'traffic_jet',
        'station_frontier', 'station_trade', 'suit_trim', 'suit_boot', 'suit_gloves', 'carry_crate', 'carry_ammo', 'carry_missile', 'carry_cell',
        'wreck', 'wreck_drive', 'wreck_keel', 'wreck_shard', 'wreck_heat', 'crate',
        'airlock_frame', 'airlock_lamps', 'airlock_panels',
    }
    if required - sprites:
        raise ValueError(f'Missing A246 art: {sorted(required - sprites)}')
    for name, size in {'airlock_frame': (128, 24), 'airlock_lamps': (128, 24),
                       'airlock_panels': (96, 14)}.items():
        svg = ET.parse(grid / (name + '.svg')).getroot()
        if tuple(int(svg.get(k)) for k in ('width', 'height')) != size:
            raise ValueError('Door artwork has unexpected bounds: ' + name)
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
    fittings = {piece.attrib['id']: piece for piece in fittings}
    equipment = {}
    for row in (source / 'equipment.txt').read_text(encoding='utf8').splitlines():
        family, color, *ports = row.split()
        names = [k for k, parent in aliases.items() if parent == family]
        if len(ports) != len(names) or len(set(ports)) != len(ports):
            raise ValueError(f'Check equipment on {family}: {len(ports)} for {len(names)}')
        for name, port in zip(names, ports):
            equipment[name] = ('#' + color, fittings[port])
    if equipment.keys() != aliases.keys():
        raise ValueError(('fittings', equipment.keys() ^ aliases.keys()))
    for name, (color, port) in equipment.items():
        base = (grid/(aliases[name]+'.svg')).read_text(encoding='utf8')
        svg = ET.fromstring(base)
        x, y, width, height = map(float, svg.attrib['viewBox'].split())
        # A service socket stays square on long rooms and on tapered armor.
        unit = min(width, height) / 48
        px = x + (width / 2 - 6 * unit if name.startswith('armor_') else 5 * unit)
        py = y + height - 13 * unit
        layer = ET.Element('g', fill=color, transform=f'translate({px:g} {py:g}) scale({unit:g})')
        layer.append(port)
        composite = base.replace('</svg>', ET.tostring(layer, encoding='unicode')+'</svg>')
        (grid/(name+'.svg')).write_text(composite, encoding='utf8')
    parts = {json.loads(f.read_text(encoding='utf-8-sig'))['id']
             for f in (repo/'game/data/parts').glob('*.json')}
    missing = parts - sprites - aliases.keys()
    if not parts or missing:
        raise ValueError(f'Check part catalog: {missing}')
    variants = json.loads('\n'.join(line for line in (repo/'game/data/variants.json').read_text(encoding='utf-8-sig').splitlines() if not line.strip().startswith('//')))
    excluded = {'corridor','quarters','quarters_large','bunk','door','radiator'}
    badges = {p.attrib['id']:p for p in ET.parse(source/'badges.xml').getroot()}
    ET.register_namespace('', 'http://www.w3.org/2000/svg')
    for file in (repo/'game/data/parts').glob('*.json'):
        part = json.loads(file.read_text(encoding='utf-8-sig'))
        output = grid/(part['id']+'.svg')
        base = output.read_text(encoding='utf8')
        svg = ET.fromstring(base)
        # Badges use the original coordinate space, not the padded viewport.
        x0, y0, vw, vh = map(float, svg.attrib['viewBox'].split())
        w, h = vw/32, vh/32
        if fit_module(svg, part):
            base = ET.tostring(svg, encoding='unicode') + '\n'
            output.write_text(base, encoding='utf8')
        if part.get('unique') or excluded.intersection(part.get('tags',[])):
            continue
        for v in variants:
            if part['category'] not in v['categories'] or part.get('tier',1)>v.get('maxTier',4):
                continue
            side = min(w, h)
            layer = ET.Element('g', transform=f'translate({x0+(w-side)*16} {y0+(h-side)*16}) scale({side})')
            layer.append(badges[v['id']])
            textured = base.replace('</svg>',ET.tostring(layer,encoding='unicode')+'</svg>')
            (grid/(part['id']+'@'+v['id']+'.svg')).write_text(textured,encoding='utf8')
    # An overlay must have the same aspect as its socket, even after a quarter turn.
    pilot = {'pr_gun_bolt': 'cannon', 'pr_barrel': 'cannon', 'pr_emitter': 'laser', 'pr_canopy': 'bridge', 'pr_drill_light': 'mining_laser'}
    pilot.update({'raider_gun':'cannon','raider_laser':'laser','raider_bridge':'bridge',
                  'raider_launcher':'missile_rack','raider_engine_small':'engine_small',
                  'raider_engine_medium':'engine_medium'})
    # A moving component fits its own mount, independent of the module below.
    # Both CourierArt and WorksMotion use two texture pixels per authoring unit.
    sockets = {
        'pr_fleet_kehribar_helm': (128,64),
        'pr_relief_spine': (192,64), 'pr_relief_strake': (192,64),
        'pr_relief_clamp': (128,64), 'pr_relief_vent': (128,64),
        'pr_fleet_korsan_helm': (128,64),
        'pr_fleet_kul_helm': (128,64),
        'pr_fleet_mavi_helm': (128,64),
        'pr_fleet_orgu_helm': (128,64),
        'pr_fleet_orun_helm': (128,64),
        'pr_ray_column': (256,64),
        'pr_hand_sling': (12,32), 'pr_hatch_sensor': (64,32), 'pr_hatch_sill': (48,7),
        'pr_suit_carrier': (18,36), 'pr_suit_sentry': (18,36), 'pr_suit_technician': (18,36),
        'pr_crew_arm': (20,8), 'pr_crew_boot': (16,8), 'pr_crew_driver': (20,10),
        'pr_crew_console': (12,20), 'pr_works_billet': (20,26), 'pr_works_bridge': (26,116),
        'pr_works_die': (34,36), 'pr_works_gate': (46,18), 'pr_works_grip': (20,16),
        'pr_works_heat': (22,8), 'pr_works_louver': (54,9), 'pr_works_roller': (42,12),
    }
    # Fixed-size mounts can use different raster densities.
    fixed_mounts = {
        'pr_drydock_keel': (640,384), 'pr_drydock_panel': (384,128), 'pr_drydock_burn': (384,128),
        'pr_drydock_head': (112,168), 'pr_drydock_rail': (768,96), 'pr_drydock_mule': (224,168),
        'pr_drydock_window': (128,128),
        'pr_line_tread': (84,12),
        "pr_cowl_intake": (256,128), "pr_cowl_spar": (384,128),
        "pr_quay_brake": (144,84), "pr_quay_lock":(192,80), "pr_quay_gauge":(120,48), "pr_quay_scanner":(72,252),
        'pr_forge_belt': (384, 128), 'pr_forge_vent': (256, 128),
        'pr_lift_beacon': (64, 96), 'pr_lift_yoke': (64, 96), 'pr_lift_talon': (64, 32),
        'pr_bay_casing': (512, 512), 'pr_bay_clamp': (224, 112), 'pr_bay_lights': (512, 512),
        'pr_bay_pit': (512, 512), 'pr_bay_shutter': (416, 128), 'pr_bot_arc': (160, 160),
        'pr_bot_body': (144, 128), 'pr_bot_chip': (32, 16), 'pr_bot_link': (72, 32),
        'pr_bot_rest': (176, 136), 'pr_bot_torch': (72, 32), 'pr_hoist_alloy': (52, 44),
        'pr_hoist_core': (52, 44), 'pr_hoist_jaw': (52, 18), 'pr_hoist_lamp': (12, 8),
        'pr_hoist_motor': (28, 108), 'pr_hoist_ore': (52, 44), 'pr_hoist_parcel': (52, 44),
        'pr_hoist_rail': (108, 12), 'pr_hoist_seed': (52, 44), 'pr_hoist_shoe': (44, 24),
        'pr_hoist_tanks': (52, 44), 'pr_hoist_tray': (72, 60), 'pr_orbit_bearing': (256, 256),
        'pr_orbit_carousel': (256, 256), 'pr_orbit_crystal': (256, 256), 'pr_orbit_cutter': (256, 256),
        'pr_orbit_glass': (256, 256), 'pr_orbit_inspector': (256, 256), 'pr_orbit_irrigator': (256, 256),
        'pr_orbit_kiln': (256, 256), 'pr_orbit_press': (256, 256), 'pr_orbit_race': (256, 256),
        'pr_orbit_scanner': (256, 256), 'pr_orbit_slag': (256, 256), 'pr_orbit_turbine': (256, 256),
        'pr_orbit_vent': (256, 256),
    }
    for key, size in fixed_mounts.items():
        tile = ET.parse(grid / (key+'.svg')).getroot()
        if (int(tile.get('width')), int(tile.get('height'))) != size:
            raise ValueError('Incorrect mount size: '+key)
        _, _, w, h = map(float, tile.get('viewBox').split())
        if w*size[1] != h*size[0]:
            raise ValueError('Nonuniform mount scale: '+key)
    for key in sorted(n for n in sprites if n not in fixed_mounts and n.startswith(('pr_', 'raider_'))):
        room = repo/'game/data/parts'/(pilot.get(key, key[3:])+'.json')
        cols, rows = sockets.get(key, (1,1))
        if room.exists():
            definition = json.loads(room.read_text(encoding='utf-8-sig'))
            cols, rows = definition['width'], definition['height']
        tile = ET.parse(grid/(key+'.svg')).getroot()
        if key in sockets and (int(tile.get('width')), int(tile.get('height'))) != (2*cols,2*rows):
            raise ValueError('Moving component does not fit: '+key)
        if int(tile.get('width')) * rows != int(tile.get('height')) * cols:
            raise ValueError('Incorrect ship module ratio: '+key)
    geometry = [compile_cells(path) for path in sorted(grid.glob('*.svg'))]
    squares, triangles = map(sum, zip(*geometry))
    print(len(parts), 'parts,', len(sprites), 'base SVGs,', squares, 'squares,', triangles, 'half squares')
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
    # Previously linked packages already have the editor, crew and quest hook calls.
    # Only a verified unlinked template can enter the full linking path.
    digest = sha256((base/runtime/'Uzay.dll').read_bytes()).hexdigest()
    linked = digest in {
        "dc761e8b79f19953deda3e44848930c4eef08334c828201658b1a4aa38d3c4dc",
        "22a9c055a581708851f43bb043d4ae58de4103ba469798c457d3da5c7eea24f3",
        "e7488c31128d7ba3260ae42269f10aad2bf8a84c362cda62db2b610a3c3e9d16",
        "74b3c5052a8c4df9f79ed727be48d9123e70a0e13a96687cb12915e504ef46e9",
        "a5cb9aa9652344b1cf11329a3cc4372abfb0cc7a1b2baa0b9143cdc8cdb318cb",
        "bfe455365b05a444a23fcfeec576555246d251cccddcc16c8f0ed64e2033ea34",
        "a2de3f863fda7c11f5e753e5430a9d40eb4da431b0a07d8643fd92358613c65d",
        "3c1b9d9eb1ae4420802f880ab253e6e972b0496821a706eb055f6d4dd42076c4",
        'b60603f74908388e85b6880963ff3a1a20e582b4c3369e248aafd7455381b0e3',
        '631539ca1bb5dd99679a44eb49fa581bfc13151497bb7a7b879114bca572547b',
        '00b284eca9b43c0f0124730df5fadd9b74cd9a140abde14d13b1b8d169bd16b4',
        '18d7a166f0011ff02ba0e1ef6fefe1c2914376729c2b79726bbd2849f09d4b77',
        '0654b9e77cde2004bcb28e4cbd4d633461b209d5ee5f120f366a608d03c237df',
        '1e4a1a08f84c1684f6057e49b3571979620259d78ddde54b9cfb07e9e092251d',
        'aa7a6d6b0a0cdfcdf36b96749a86ef7d1abce792d820c7713770ed6000fa81a6',
        '94031c007d2623bbcd1089f4a99be4f3a4726d5d851d2a79b5770db5e1b4d68c',
        '822c848b593c61ef01c5e87bf6e1a5780a2f5c68f2a75c08642a32f160782720',
        '3ea14e06866578a5971207c34b0b2c2d2d6ab4d873ee368500fcae71b05ff6d9',
        'd9f224443962e241e09769117c87aaf5100579b02789e0e2f08a804212818e0d',
        '492579c40a9c5dbe628f183d3492ac2e6a1e7a6bcd815fedb9a3cf126f7ba2f1',
    }
    if not linked and digest != '38b7146dcc8d57465db83718e80fd5306c3349cd5eb24f16b438eea52cca5fec':
        raise ValueError('Unrecognized Windows runtime')
    if out.exists() or out.is_relative_to(base) or Path(str(out)+'.zip').exists():
        raise ValueError('Select a separate, new output directory and ZIP name')
    if __package__:
        from .release_notes import update_notes
    else:
        from release_notes import update_notes
    out.mkdir(parents=True)
    for name in ('Uzay.exe', 'Uzay.pck'):
        shutil.copyfile(base/name, out/name)
    for name in (runtime, 'Lisanslar'):
        shutil.copytree(base/name, out/name)
    update_notes(out / 'Uzay.pck', repo / 'game/data/changelog.json',
                 repo / 'game/data/ships/orgu_cekirdek.json', economy_dir=repo / 'game/data')
    for assembly in ('Uzay','GodotSharp'):
        shutil.copyfile(base/runtime/(assembly+'.dll'),ref/(assembly+'.dll'))
    shutil.copyfile(cecil,ref/'Mono.Cecil.dll')
    sim = repo/'src/Uzay.Sim'
    subprocess.run(['dotnet','build',str(sim),'-c','Release','--disable-build-servers'],check=True)
    for folder in (ref, out/runtime):
        shutil.copyfile(sim/'bin/Release/net8.0/Uzay.Sim.dll', folder/'Uzay.Sim.dll')
    subprocess.run(['dotnet','build','Hooks','-c','Release','--disable-build-servers'],cwd=src,check=True)
    subprocess.run(['dotnet','run','--project','Upgrade','--',str(out/runtime/'Uzay.dll'), *(['--linked'] if linked else [])],cwd=src,check=True)
    shutil.copyfile(src/'Hooks/bin/Release/net8.0/SpaceNext.dll',out/runtime/'SpaceNext.dll')
    art(out)
    shutil.copyfile(root / 'WinCheck.ps1', out / 'WinCheck.ps1')
    if '--jit' in sys.argv:
        subprocess.run(['dotnet','run','--project',str(root/'Tests/Jit'),'--',str(out/runtime)],check=True)
    subprocess.run([sys.executable,str(root.parent/'win64-paket.py'),str(out),str(out)+'.zip'],check=True)

if __name__=='__main__':
    build(*(Path(p).resolve() for p in sys.argv[1:] if p!='--jit'))
