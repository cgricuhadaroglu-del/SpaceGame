extends SceneTree

# Exercise the same Godot SVG decoder as the running game, against the built Grid.
const LAYERS = [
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
    "pr_quay_lock", "pr_quay_roller", "pr_quay_gauge", "pr_quay_scanner", "pr_quay_brake", "pr_quay_seam", "pr_quay_lens", "pr_quay_jig", "pr_quay_anneal",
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
    "pr_lock", "pr_scuff", "pr_abrade", "pr_torn",
    "pr_scar_1", "pr_scar_2", "pr_scar_3", "pr_rift_1", "pr_rift_2", "pr_rift_3",
    "airlock_frame", "airlock_lamps", "airlock_panels", "door",
    "pr_sill", "pr_skin_b", "pr_skin_c", "raider_plate_b", "raider_plate_c",
    "pr_aero", "pr_bevel", "pr_cabin", "pr_coil",
    "pr_drill_light", "pr_fabricator", "pr_foundry", "pr_freight",
    "pr_mill", "pr_mining_laser", "pr_point_defense", "pr_refinery",
    "pr_repair_bay", "pr_rescue", "pr_round", "pr_stripe",
    "pr_tri", "pr_truss",
    "berth_chevron", "berth_lights", "berth_strip", "nav_focus",
    "nav_grid", "nav_orbit", "nav_signal", "nav_stars",
    "raider_bridge", "raider_core", "raider_engine_medium", "raider_engine_small",
    "raider_gun", "raider_laser", "raider_launcher", "raider_plate",
    "raider_rim", "raider_vent", "station_alien", "station_factory",
    "station_farm", "station_forge", "station_mining", "station_refinery",
    "pr_armor_plate", "pr_band", "pr_barrel", "pr_bridge",
    "pr_cannon", "pr_canopy", "pr_cargo_bay", "pr_carry_ammo",
    "pr_carry_cell", "pr_chine", "pr_core_light", "pr_corridor",
    "pr_edge", "pr_emitter", "pr_engine_medium", "pr_engine_small",
    "pr_fairing", "pr_hatch", "pr_heat", "pr_jamb",
    "pr_keel", "pr_laser", "pr_missile_magazine", "pr_quarters",
    "pr_radiator", "pr_reactor_small", "pr_scanner", "pr_shield_generator",
    "pr_skin", "pr_suit", "pr_suit_trim", "pr_wall",
    "gate", "gate_frame", "gate_rotor", "gate_flux", "gate_lamps", "gate_seal",
    "wreck", "wreck_drive", "wreck_keel", "wreck_heat", "wreck_shard",
    "traffic_courier", "traffic_freighter", "traffic_tug", "traffic_jet",
    "focus", "shield", "range", "suit_trim", "suit_gloves", "suit_boot", "suit", "carry_crate",
    "planet", "giant", "lava", "frozen", "star", "rock", "crystal", "ice",
    "station_frontier", "station_trade", "carry_cell", "carry_ammo", "carry_missile"
]
var failures := 0

func check(ok: bool, detail: String) -> void:
    if not ok:
        push_error(detail)
        failures += 1

func _init() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1 or not DirAccess.dir_exists_absolute(args[0]):
        push_error("Provide the absolute path of the packaged Grid directory")
        quit(2)
        return
    var grid := args[0]
    var checked := 0
    var unique := {}
    var found := {}
    for file in DirAccess.get_files_at(grid):
        if file.get_extension() != "svg":
            continue
        var img := Image.new()
        var name := file.get_basename()
        var status := img.load_svg_from_string(FileAccess.get_file_as_string(grid.path_join(file)))
        if status != OK or img.is_empty():
            check(false, "Decode failed for " + file)
            continue
        check(img.get_used_rect().has_area(), "Empty image " + file)
        var size := img.get_size()
        var raw := img.get_data()
        for turn in range(4):
            img.rotate_90(CLOCKWISE)
            var expected := Vector2i(size.y, size.x) if turn % 2 == 0 else size
            check(img.get_size() == expected, "Rotation changed aspect " + file)
        check(raw == img.get_data(), "Rotation damaged " + file)
        checked += 1
        if name not in LAYERS:
            continue
        found[name] = true
        if name.begins_with("pr_ui_"):
            check(size == Vector2i(64,64), "Unexpected control size " + file)
            var small := img.duplicate() as Image
            small.resize(18,18,Image.INTERPOLATE_LANCZOS)
            check(small.get_used_rect().get_area() >= 100, "Missing small control " + file)
        if name.begins_with("pr_insignia_") or name.begins_with("pr_crest_"):
            check(size == Vector2i(128,128), "Invalid culture mount " + file)
            if name.begins_with("pr_insignia_"):
                check(img.get_pixel(64,64).a == 0, "Occluded equipment " + file)
        if name == "pr_radar_marks":
            var symbols := {}
            check(size == Vector2i(256,256), "Invalid radar atlas")
            for i in range(16):
                var mark := img.get_region(Rect2i(i%4*64, i/4*64, 64,64))
                mark.resize(9,9,Image.INTERPOLATE_LANCZOS)
                var signature := hash(mark.get_data())
                check(mark.get_used_rect().has_area() and not symbols.has(signature),"Radar mark missing or duplicated " + str(i))
                symbols[signature] = true
        if name.begins_with("pr_terra_") or name.begins_with("pr_clime_"):
            check(size == Vector2i(512,512), "Projection map dimensions changed " + file)
            if name.begins_with("pr_terra_") or name == "pr_clime_moon":
                for y in range(512):
                    var left := img.get_pixel(0,y)
                    var right := img.get_pixel(511,y)
                    check(left.a == 1 and right.a == 1, "Open terrain seam " + file)
                    check(absf(left.r-right.r)+absf(left.g-right.g)+absf(left.b-right.b) < .04, "Visible terrain seam " + file)
        if name == "pr_limb_disc":
            check(img.get_pixel(0,0).a==0 and img.get_pixel(size.x>>1,size.y>>1).a==1,"Invalid limb mask")
        if name.begins_with("pr_fleet_"):
            check(size.x == size.y * (2 if name.ends_with("_helm") else 1), "Distorted fleet mount " + file)
        if name.begins_with("pr_civic_"):
            check(size.x == size.y, "Distorted structural socket " + file)
        if name == "pr_drift" or name.begins_with("pr_star_") or name.begins_with("pr_veil_"):
            check(size == Vector2i(1024, 1024), "Changed sky tile pitch " + file)
            var used := img.get_used_rect()
            check(used.position.x > 0 and used.position.y > 0 and used.end.x < size.x and used.end.y < size.y, "Clipped sky edge " + file)
        if name.begins_with("pr_crag_") or name.begins_with("pr_lode_") or name.begins_with("pr_bore_"):
            check(size == Vector2i(128, 128), "Changed ore layer bounds " + file)
        if name in ["pr_crag_a", "pr_crag_b", "pr_crag_c", "pr_crag_d"]:
            for corner in [Vector2i.ZERO, Vector2i(0,127), Vector2i(127,0), Vector2i(127,127)]:
                check(img.get_pixelv(corner).a == 1, "Open stone seam " + file)
        if name.begins_with("pr_sol_") or name.begins_with("pr_gas_"):
            check(size.x == size.y, "Stretched celestial layer " + file)
            check(img.get_pixel(0, 0).a == 0, "Opaque celestial corner " + file)
        if name == "gate_frame" or name == "gate_rotor" or name == "gate":
            check(size.x == size.y, "Non-circular gate bounds " + file)
            check(img.get_pixel(size.x >> 1, size.y >> 1).a < 0.05, "Occluded gate " + file)
            check(img.get_pixel(0, 0).a == 0, "Opaque gate border " + file)
        if name in ["traffic_tug", "traffic_courier", "traffic_freighter"]:
            check(size.x * 3 == size.y * 5, "Ship artwork distorted " + file)
        if name == "airlock_frame" or name == "airlock_lamps":
            check(size == Vector2i(128, 24), "Door profile changed " + file)
        if name == "airlock_panels":
            check(size == Vector2i(96, 14), "Door opening changed " + file)
        img.resize(32, 32, Image.INTERPOLATE_LANCZOS)
        check(img.get_used_rect().has_area(), "Blank at 32 px " + file)
        var key := hash(img.get_data())
        check(not unique.has(key), "Matching thumbnail for " + file + " and " + unique.get(key, ""))
        unique[key] = file
    for name in LAYERS:
        check(found.has(name), "Missing " + name)
    print("SVGs ", checked, " | rotations ", checked * 4, " | distinct layers ", unique.size(), " | errors ", failures)
    quit(0 if failures == 0 else 1)
