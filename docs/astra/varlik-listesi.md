# Astra varlık listesi (OTOMATİK, elle düzenleme)

Bu dosyayı `python3 tools/astra/astra.py liste` yazar; veri ya da çizim değişince yeniden çalıştır.
Boyutlar piksel (genişlik × yükseklik). "Var" sütunu: dosya bugün depoda mı. Katmanlar: `n` normal, `emit` ışık, `dmg` hasar.
Kurallar ve nasıl çizileceği: `docs/astra/gorsel-sozlesmesi.md`.

## 1. Parçalar (ana çizim + her ırk)

Yer: `game/assets/sprites_hd/parts/<çizim>@2x.png` (Kehribar = varsayılan) ve `game/assets/sprites_hd/variants/<ırk>/parts/<çizim>@2x.png`.
Boyut kuralı: (genişlik × 64 + 32) × (yükseklik × 64 + 32). Irk sütunları: o ırkın dosyası var mı (✓/-).

| Çizim kimliği | Kullanan parçalar | Boyut | Var | Katmanlar | mavi | korsan | orun | kul | orgu |
|---|---|---|---|---|---|---|---|---|---|
| `admiral_bridge` | admiral_bridge | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `analysis_lab` | analysis_lab | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `ancient_core` | ancient_core | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `archaeology_kit` | archaeology_kit | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `ark_reactor` | ark_reactor | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_bulkhead` | armor_bulkhead | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_nanite` | armor_nanite | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_plate` | armor_bio, armor_block, armor_ceramic, armor_composite, armor_crystal, armor_dense, armor_plate, door | 96×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_plate_wide` | armor_plate_wide | 160×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_reactive` | armor_reactive | 96×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_t5` | armor_t5 | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `armor_wide_t4` | armor_wide_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `beacon_core` | beacon_core | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `bridge` | bridge | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cannon` | cannon | 160×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cannon_t2` | cannon_t2 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cannon_t3` | cannon_t3 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `capacitor` | capacitor | 96×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `capacitor_bank` | capacitor_bank | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `capacitor_large` | capacitor_large | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cargo_bay` | cargo_bay | 160×160 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cargo_bay_t3` | cargo_bay_t3 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `cargo_hold_capital` | cargo_hold_capital | 288×288 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `choir_array` | choir_array | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `chrono_reactor` | chrono_reactor | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `comet_armor` | comet_armor | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `comet_drive` | comet_drive | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `corsair_engine` | corsair_engine | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `disruptor` | disruptor | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `drift_engine` | drift_engine | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `drill_heavy` | drill_heavy | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `dust_cloak` | dust_cloak | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `eater_shield` | eater_shield | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `ecm_suite` | ecm_suite | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_afterburner` | engine_afterburner | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_antimatter` | engine_antimatter | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_colossus` | engine_colossus | 352×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_fusion` | engine_fusion | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_grav` | engine_grav | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_heavy` | engine_heavy | 160×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_ion` | engine_ion | 96×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_ion_array` | engine_ion_array | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_kul` | engine_kul | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_large` | engine_large | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_mavi` | engine_mavi | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_medium` | engine_medium | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_medium_t3` | engine_medium_t3 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_nuclear` | engine_nuclear | 160×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_orgu` | engine_orgu | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_orun` | engine_orun | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_plasma` | engine_plasma | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_pulse` | engine_pulse | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_small` | engine_small | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_small_t3` | engine_small_t3 | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_titan` | engine_titan | 288×288 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_torch` | engine_torch | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `engine_vector` | engine_vector | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `fabricator` | fabricator | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `flak_cannon` | flak_cannon | 160×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `flak_t3` | flak_t3 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `frost_lance` | frost_lance | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `gatling` | gatling | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `gatling_t4` | gatling_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `graviton_cannon` | graviton_cannon | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hangar` | hangar | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hangar_capital` | hangar_capital | 288×288 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hive_hangar` | hive_hangar | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hoard_cannon` | hoard_cannon | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `ion_cannon` | ion_cannon | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `kor_cannon` | kor_cannon | 224×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `kul_dust` | kul_dust | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `laser` | laser | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `laser_t2` | laser_t2 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `laser_t3` | laser_t3 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `laser_t4` | laser_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `leviathan_maw` | leviathan_maw | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `living_hull` | living_hull | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `market_link` | market_link | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `mavi_beam` | mavi_beam | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `mining_laser` | mining_laser | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `mining_laser_t2` | mining_laser_t2 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `mining_laser_t4` | mining_laser_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `mirror_shield` | mirror_shield | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_magazine` | missile_magazine | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_rack` | missile_rack | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_silo` | missile_silo | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_t3` | missile_t3 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_t4` | missile_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `missile_t5` | missile_t5 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `nanite_beam` | nanite_beam | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `ore_hold` | ore_hold | 224×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `orgu_lance` | orgu_lance | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `orgu_pulse` | orgu_pulse | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `orun_chime` | orun_chime | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `pd_battery` | pd_battery | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `pd_heavy` | pd_heavy | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `phase_cloak` | phase_cloak | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `phoenix_plating` | phoenix_plating | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `plasma_t4` | plasma_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `plasma_thrower` | plasma_thrower | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `point_defense` | point_defense | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `probe_launcher` | probe_launcher | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `prospector` | prospector | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `pulsar_lance` | pulsar_lance | 224×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `pulse_laser` | pulse_laser | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `pulse_laser_t4` | pulse_laser_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `radiator` | radiator | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `radiator_large` | radiator_large | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reactor_capital` | reactor_capital | 288×288 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reactor_core` | reactor_core | 352×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reactor_fusion` | reactor_fusion | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reactor_large` | reactor_large | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reactor_small` | reactor_small | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `reef_turret` | reef_turret | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `refinery` | refinery | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `repair_bay` | repair_bay | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `repair_beam` | repair_beam | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `repair_beam_t4` | repair_beam_t4 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `research_lab` | research_lab | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `rocket_pod` | rocket_pod | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `rocket_salvo` | rocket_salvo | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `scanner` | scanner | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `scanner_long` | scanner_long | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `scatter_cannon` | scatter_cannon | 160×96 | ✓ | n, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `scatter_t3` | scatter_t3 | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_capital` | shield_capital | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_generator` | shield_generator | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_projector` | shield_projector | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_t2` | shield_t2 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_t3` | shield_t3 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `shield_t4` | shield_t4 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `siege_cannon` | siege_cannon | 288×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `siren_beacon` | siren_beacon | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `skip_drive` | skip_drive | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `smuggler_hold` | smuggler_hold | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `sniper_cannon` | sniper_cannon | 224×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `sniper_t4` | sniper_t4 | 224×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `solar_sail` | solar_sail | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `spinal_lance` | spinal_lance | 416×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `storm_turret` | storm_turret | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `supply_bay` | supply_bay | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `survey_scanner` | survey_scanner | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `swarm_bay` | swarm_bay | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `thermal_lance` | thermal_lance | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `thruster_capital` | thruster_capital | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `thruster_large` | thruster_large | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `tide_shield` | tide_shield | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `titan_plate` | titan_plate | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `titan_reactor` | titan_reactor | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `torpedo_launcher` | torpedo_launcher | 224×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `tractor_beam` | tractor_beam | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret` | turret | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_gatling` | turret_gatling | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_heavy` | turret_heavy | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_light` | turret_light | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_light_t3` | turret_light_t3 | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_nova` | turret_nova | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_plasma` | turret_plasma | 224×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_siege` | turret_siege | 288×288 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `turret_t4` | turret_t4 | 160×160 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `vault_plating` | vault_plating | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `void_lance` | void_lance | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `warden_lance` | warden_lance | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `warlord_cannon` | warlord_cannon | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `whisper_array` | whisper_array | 160×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `xeno_decoder` | xeno_decoder | 96×96 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |

Kodla çizilen parçalar (çizim dosyası istenmez; görünümleri bugün kodda, bkz. sözleşme bölüm 4): `armor_bevel`, `armor_bevel_t4`, `armor_round`, `armor_round_t4`, `armor_tri`, `armor_tri_t4`, `armor_wedge`, `armor_wedge_t4`, `bunk`, `corridor`, `quarters`, `quarters_large`

## 2. Gövdeler (hazır gövde şablonları)

Yer: `game/assets/sprites_bl/hulls/<kimlik>@2x.png` ve `game/assets/sprites_bl/variants/<ırk>/hulls/<kimlik>@2x.png`.
Boyut kuralı: kutu (genişlik × yükseklik kare) 170 ya da azsa 64 px/kare + 32, fazlaysa 32 px/kare + 16.

| Kimlik | Kare (en×boy) | px/kare | Boyut | Var | Katmanlar | mavi | korsan | orun | kul | orgu |
|---|---|---|---|---|---|---|---|---|---|---|
| `hull_battleship` | 30×12 | 32 | 976×400 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_carrier` | 22×9 | 32 | 720×304 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_corvette` | 8×5 | 64 | 544×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_cruiser` | 20×8 | 64 | 1312×544 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_destroyer` | 12×5 | 64 | 800×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_dreadnought` | 40×14 | 32 | 1296×464 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_drone` | 4×3 | 64 | 288×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_freighter` | 11×6 | 64 | 736×416 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_frigate` | 10×6 | 64 | 672×416 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_hauler` | 9×7 | 64 | 608×480 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_interceptor` | 5×3 | 64 | 352×224 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_miner` | 9×7 | 64 | 608×480 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_nest` | 9×9 | 64 | 608×608 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_scout` | 7×5 | 64 | 480×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |
| `hull_tower` | 5×5 | 64 | 352×352 | ✓ | n, emit, dmg | ✓ | ✓ | ✓ | ✓ | ✓ |

## 3. İstasyonlar

Yer: `game/assets/sprites_bl/stations/`. `station_<tür>@2x.png` = taban; `_l1`, `_l2`, `_l3` = seviye görünümü.

| Dosya | Boyut |
|---|---|
| `station_alien@2x.png` | 272×272 |
| `station_alien_dmg@2x.png` | 272×272 |
| `station_alien_emit@2x.png` | 272×272 |
| `station_alien_l1@2x.png` | 272×272 |
| `station_alien_l1_dmg@2x.png` | 272×272 |
| `station_alien_l1_emit@2x.png` | 272×272 |
| `station_alien_l1_n@2x.png` | 272×272 |
| `station_alien_l2@2x.png` | 272×272 |
| `station_alien_l2_dmg@2x.png` | 272×272 |
| `station_alien_l2_emit@2x.png` | 272×272 |
| `station_alien_l2_n@2x.png` | 272×272 |
| `station_alien_l3@2x.png` | 272×272 |
| `station_alien_l3_dmg@2x.png` | 272×272 |
| `station_alien_l3_emit@2x.png` | 272×272 |
| `station_alien_l3_n@2x.png` | 272×272 |
| `station_alien_n@2x.png` | 272×272 |
| `station_factory@2x.png` | 272×272 |
| `station_factory_dmg@2x.png` | 272×272 |
| `station_factory_emit@2x.png` | 272×272 |
| `station_factory_l1@2x.png` | 272×272 |
| `station_factory_l1_dmg@2x.png` | 272×272 |
| `station_factory_l1_emit@2x.png` | 272×272 |
| `station_factory_l1_n@2x.png` | 272×272 |
| `station_factory_l2@2x.png` | 272×272 |
| `station_factory_l2_dmg@2x.png` | 272×272 |
| `station_factory_l2_emit@2x.png` | 272×272 |
| `station_factory_l2_n@2x.png` | 272×272 |
| `station_factory_l3@2x.png` | 272×272 |
| `station_factory_l3_dmg@2x.png` | 272×272 |
| `station_factory_l3_emit@2x.png` | 272×272 |
| `station_factory_l3_n@2x.png` | 272×272 |
| `station_factory_n@2x.png` | 272×272 |
| `station_farm@2x.png` | 272×272 |
| `station_farm_dmg@2x.png` | 272×272 |
| `station_farm_emit@2x.png` | 272×272 |
| `station_farm_l1@2x.png` | 272×272 |
| `station_farm_l1_dmg@2x.png` | 272×272 |
| `station_farm_l1_emit@2x.png` | 272×272 |
| `station_farm_l1_n@2x.png` | 272×272 |
| `station_farm_l2@2x.png` | 272×272 |
| `station_farm_l2_dmg@2x.png` | 272×272 |
| `station_farm_l2_emit@2x.png` | 272×272 |
| `station_farm_l2_n@2x.png` | 272×272 |
| `station_farm_l3@2x.png` | 272×272 |
| `station_farm_l3_dmg@2x.png` | 272×272 |
| `station_farm_l3_emit@2x.png` | 272×272 |
| `station_farm_l3_n@2x.png` | 272×272 |
| `station_farm_n@2x.png` | 272×272 |
| `station_forge@2x.png` | 272×272 |
| `station_forge_dmg@2x.png` | 272×272 |
| `station_forge_emit@2x.png` | 272×272 |
| `station_forge_l1@2x.png` | 272×272 |
| `station_forge_l1_dmg@2x.png` | 272×272 |
| `station_forge_l1_emit@2x.png` | 272×272 |
| `station_forge_l1_n@2x.png` | 272×272 |
| `station_forge_l2@2x.png` | 272×272 |
| `station_forge_l2_dmg@2x.png` | 272×272 |
| `station_forge_l2_emit@2x.png` | 272×272 |
| `station_forge_l2_n@2x.png` | 272×272 |
| `station_forge_l3@2x.png` | 272×272 |
| `station_forge_l3_dmg@2x.png` | 272×272 |
| `station_forge_l3_emit@2x.png` | 272×272 |
| `station_forge_l3_n@2x.png` | 272×272 |
| `station_forge_n@2x.png` | 272×272 |
| `station_frontier@2x.png` | 272×272 |
| `station_frontier_dmg@2x.png` | 272×272 |
| `station_frontier_emit@2x.png` | 272×272 |
| `station_frontier_l1@2x.png` | 272×272 |
| `station_frontier_l1_dmg@2x.png` | 272×272 |
| `station_frontier_l1_emit@2x.png` | 272×272 |
| `station_frontier_l1_n@2x.png` | 272×272 |
| `station_frontier_l2@2x.png` | 272×272 |
| `station_frontier_l2_dmg@2x.png` | 272×272 |
| `station_frontier_l2_emit@2x.png` | 272×272 |
| `station_frontier_l2_n@2x.png` | 272×272 |
| `station_frontier_l3@2x.png` | 272×272 |
| `station_frontier_l3_dmg@2x.png` | 272×272 |
| `station_frontier_l3_emit@2x.png` | 272×272 |
| `station_frontier_l3_n@2x.png` | 272×272 |
| `station_frontier_n@2x.png` | 272×272 |
| `station_mining@2x.png` | 272×272 |
| `station_mining_dmg@2x.png` | 272×272 |
| `station_mining_emit@2x.png` | 272×272 |
| `station_mining_l1@2x.png` | 272×272 |
| `station_mining_l1_dmg@2x.png` | 272×272 |
| `station_mining_l1_emit@2x.png` | 272×272 |
| `station_mining_l1_n@2x.png` | 272×272 |
| `station_mining_l2@2x.png` | 272×272 |
| `station_mining_l2_dmg@2x.png` | 272×272 |
| `station_mining_l2_emit@2x.png` | 272×272 |
| `station_mining_l2_n@2x.png` | 272×272 |
| `station_mining_l3@2x.png` | 272×272 |
| `station_mining_l3_dmg@2x.png` | 272×272 |
| `station_mining_l3_emit@2x.png` | 272×272 |
| `station_mining_l3_n@2x.png` | 272×272 |
| `station_mining_n@2x.png` | 272×272 |
| `station_refinery@2x.png` | 272×272 |
| `station_refinery_dmg@2x.png` | 272×272 |
| `station_refinery_emit@2x.png` | 272×272 |
| `station_refinery_l1@2x.png` | 272×272 |
| `station_refinery_l1_dmg@2x.png` | 272×272 |
| `station_refinery_l1_emit@2x.png` | 272×272 |
| `station_refinery_l1_n@2x.png` | 272×272 |
| `station_refinery_l2@2x.png` | 272×272 |
| `station_refinery_l2_dmg@2x.png` | 272×272 |
| `station_refinery_l2_emit@2x.png` | 272×272 |
| `station_refinery_l2_n@2x.png` | 272×272 |
| `station_refinery_l3@2x.png` | 272×272 |
| `station_refinery_l3_dmg@2x.png` | 272×272 |
| `station_refinery_l3_emit@2x.png` | 272×272 |
| `station_refinery_l3_n@2x.png` | 272×272 |
| `station_refinery_n@2x.png` | 272×272 |
| `station_trade@2x.png` | 272×272 |
| `station_trade_dmg@2x.png` | 272×272 |
| `station_trade_emit@2x.png` | 272×272 |
| `station_trade_l1@2x.png` | 272×272 |
| `station_trade_l1_dmg@2x.png` | 272×272 |
| `station_trade_l1_emit@2x.png` | 272×272 |
| `station_trade_l1_n@2x.png` | 272×272 |
| `station_trade_l2@2x.png` | 272×272 |
| `station_trade_l2_dmg@2x.png` | 272×272 |
| `station_trade_l2_emit@2x.png` | 272×272 |
| `station_trade_l2_n@2x.png` | 272×272 |
| `station_trade_l3@2x.png` | 272×272 |
| `station_trade_l3_dmg@2x.png` | 272×272 |
| `station_trade_l3_emit@2x.png` | 272×272 |
| `station_trade_l3_n@2x.png` | 272×272 |
| `station_trade_n@2x.png` | 272×272 |

## 4. Gezegenler

Yer: `game/assets/sprites_bl/planets/`. Eşdikdörtgen (equirect) yüzey dokusu; tür başına 3 görünüş (`_0`, `_1`, `_2`).

| Dosya | Boyut |
|---|---|
| `planet_desert_0.jpg` | 2048×1024 |
| `planet_desert_0_n.png` | 1024×512 |
| `planet_desert_1.jpg` | 2048×1024 |
| `planet_desert_1_n.png` | 1024×512 |
| `planet_desert_2.jpg` | 2048×1024 |
| `planet_desert_2_n.png` | 1024×512 |
| `planet_gas_0.jpg` | 2048×1024 |
| `planet_gas_0_n.png` | 1024×512 |
| `planet_gas_1.jpg` | 2048×1024 |
| `planet_gas_1_n.png` | 1024×512 |
| `planet_gas_2.jpg` | 2048×1024 |
| `planet_gas_2_n.png` | 1024×512 |
| `planet_ice_0.jpg` | 2048×1024 |
| `planet_ice_0_n.png` | 1024×512 |
| `planet_ice_1.jpg` | 2048×1024 |
| `planet_ice_1_n.png` | 1024×512 |
| `planet_ice_2.jpg` | 2048×1024 |
| `planet_ice_2_n.png` | 1024×512 |
| `planet_lava_0.jpg` | 2048×1024 |
| `planet_lava_0_emit.jpg` | 1024×512 |
| `planet_lava_0_n.png` | 1024×512 |
| `planet_lava_1.jpg` | 2048×1024 |
| `planet_lava_1_emit.jpg` | 1024×512 |
| `planet_lava_1_n.png` | 1024×512 |
| `planet_lava_2.jpg` | 2048×1024 |
| `planet_lava_2_emit.jpg` | 1024×512 |
| `planet_lava_2_n.png` | 1024×512 |
| `planet_ocean_0.jpg` | 2048×1024 |
| `planet_ocean_0_emit.jpg` | 1024×512 |
| `planet_ocean_0_n.png` | 1024×512 |
| `planet_ocean_1.jpg` | 2048×1024 |
| `planet_ocean_1_emit.jpg` | 1024×512 |
| `planet_ocean_1_n.png` | 1024×512 |
| `planet_ocean_2.jpg` | 2048×1024 |
| `planet_ocean_2_emit.jpg` | 1024×512 |
| `planet_ocean_2_n.png` | 1024×512 |
| `planet_rock_0.jpg` | 2048×1024 |
| `planet_rock_0_n.png` | 1024×512 |
| `planet_rock_1.jpg` | 2048×1024 |
| `planet_rock_1_n.png` | 1024×512 |
| `planet_rock_2.jpg` | 2048×1024 |
| `planet_rock_2_n.png` | 1024×512 |

## 5. Aylar

Yer: `game/assets/sprites_bl/moons/`. Tür başına 3 görünüş.

| Dosya | Boyut |
|---|---|
| `moon_crater_0.png` | 256×256 |
| `moon_crater_0_n.png` | 256×256 |
| `moon_crater_1.png` | 256×256 |
| `moon_crater_1_n.png` | 256×256 |
| `moon_crater_2.png` | 256×256 |
| `moon_crater_2_n.png` | 256×256 |
| `moon_dust_0.png` | 256×256 |
| `moon_dust_0_n.png` | 256×256 |
| `moon_dust_1.png` | 256×256 |
| `moon_dust_1_n.png` | 256×256 |
| `moon_dust_2.png` | 256×256 |
| `moon_dust_2_n.png` | 256×256 |
| `moon_ice_0.png` | 256×256 |
| `moon_ice_0_n.png` | 256×256 |
| `moon_ice_1.png` | 256×256 |
| `moon_ice_1_n.png` | 256×256 |
| `moon_ice_2.png` | 256×256 |
| `moon_ice_2_n.png` | 256×256 |
| `moon_volcanic_0.png` | 256×256 |
| `moon_volcanic_0_n.png` | 256×256 |
| `moon_volcanic_1.png` | 256×256 |
| `moon_volcanic_1_n.png` | 256×256 |
| `moon_volcanic_2.png` | 256×256 |
| `moon_volcanic_2_n.png` | 256×256 |

## 6. Asteroitler

Yer: `game/assets/sprites_bl/asteroids/`. 8 kaya biçimi; nötr gri, oyun maden rengine boyar.

| Dosya | Boyut |
|---|---|
| `asteroid_0.png` | 256×256 |
| `asteroid_0_n.png` | 256×256 |
| `asteroid_1.png` | 256×256 |
| `asteroid_1_n.png` | 256×256 |
| `asteroid_2.png` | 256×256 |
| `asteroid_2_n.png` | 256×256 |
| `asteroid_3.png` | 256×256 |
| `asteroid_3_n.png` | 256×256 |
| `asteroid_4.png` | 256×256 |
| `asteroid_4_n.png` | 256×256 |
| `asteroid_5.png` | 256×256 |
| `asteroid_5_n.png` | 256×256 |
| `asteroid_6.png` | 256×256 |
| `asteroid_6_n.png` | 256×256 |
| `asteroid_7.png` | 256×256 |
| `asteroid_7_n.png` | 256×256 |

## 7. Enkazlar

Yer: `game/assets/sprites_bl/wrecks/`. 

| Dosya | Boyut |
|---|---|
| `wreck_01@2x.png` | 112×80 |
| `wreck_01_dmg@2x.png` | 112×80 |
| `wreck_01_emit@2x.png` | 112×80 |
| `wreck_01_n@2x.png` | 112×80 |
| `wreck_02@2x.png` | 144×80 |
| `wreck_02_dmg@2x.png` | 144×80 |
| `wreck_02_emit@2x.png` | 144×80 |
| `wreck_02_n@2x.png` | 144×80 |
| `wreck_03@2x.png` | 112×112 |
| `wreck_03_dmg@2x.png` | 112×112 |
| `wreck_03_emit@2x.png` | 112×112 |
| `wreck_03_n@2x.png` | 112×112 |
| `wreck_04@2x.png` | 144×112 |
| `wreck_04_dmg@2x.png` | 144×112 |
| `wreck_04_emit@2x.png` | 144×112 |
| `wreck_04_n@2x.png` | 144×112 |
| `wreck_05@2x.png` | 144×80 |
| `wreck_05_dmg@2x.png` | 144×80 |
| `wreck_05_emit@2x.png` | 144×80 |
| `wreck_05_n@2x.png` | 144×80 |
| `wreck_06@2x.png` | 80×80 |
| `wreck_06_dmg@2x.png` | 80×80 |
| `wreck_06_emit@2x.png` | 80×80 |
| `wreck_06_n@2x.png` | 80×80 |
| `wreck_07@2x.png` | 112×80 |
| `wreck_07_dmg@2x.png` | 80×80 |
| `wreck_07_emit@2x.png` | 112×80 |
| `wreck_07_n@2x.png` | 112×80 |
| `wreck_08@2x.png` | 112×112 |
| `wreck_08_dmg@2x.png` | 80×80 |
| `wreck_08_emit@2x.png` | 112×112 |
| `wreck_08_n@2x.png` | 112×112 |
| `wreck_09@2x.png` | 80×80 |
| `wreck_09_dmg@2x.png` | 80×80 |
| `wreck_09_emit@2x.png` | 80×80 |
| `wreck_09_n@2x.png` | 80×80 |
| `wreck_10@2x.png` | 144×112 |
| `wreck_10_dmg@2x.png` | 144×112 |
| `wreck_10_emit@2x.png` | 144×112 |
| `wreck_10_n@2x.png` | 144×112 |
| `wreck_11@2x.png` | 80×80 |
| `wreck_11_dmg@2x.png` | 80×80 |
| `wreck_11_emit@2x.png` | 80×80 |
| `wreck_11_n@2x.png` | 80×80 |
| `wreck_12@2x.png` | 112×80 |
| `wreck_12_dmg@2x.png` | 112×80 |
| `wreck_12_emit@2x.png` | 112×80 |
| `wreck_12_n@2x.png` | 112×80 |

## 8. Kapı

Yer: `game/assets/sprites_bl/gates/`. 

| Dosya | Boyut |
|---|---|
| `gate_ring@2x.png` | 336×336 |
| `gate_ring_emit@2x.png` | 336×336 |
| `gate_ring_n@2x.png` | 336×336 |

## 9. Kaplama dokuları

Yer: `game/assets/sprites_bl/tiles/`. Kenarları sarar (döşenebilir).

| Dosya | Boyut |
|---|---|
| `ceramic@2x.png` | 512×512 |
| `ceramic_n@2x.png` | 512×512 |
| `deck@2x.png` | 512×512 |
| `deck_n@2x.png` | 512×512 |
| `organic@2x.png` | 512×512 |
| `organic_n@2x.png` | 512×512 |
| `plate@2x.png` | 512×512 |
| `plate_n@2x.png` | 512×512 |

## 10. İkonlar

Yer: `game/assets/sprites/icons/`. Oyun yalnız `@1x` dosyasını okur.

| Dosya | Boyut |
|---|---|
| `goods_alloy@1x.png` | 56×56 |
| `goods_alloy@2x.png` | 112×112 |
| `goods_contraband@1x.png` | 56×56 |
| `goods_contraband@2x.png` | 112×112 |
| `goods_contraband_emit@1x.png` | 56×56 |
| `goods_contraband_emit@2x.png` | 112×112 |
| `goods_copper_ore@1x.png` | 56×56 |
| `goods_copper_ore@2x.png` | 112×112 |
| `goods_crystal@1x.png` | 56×56 |
| `goods_crystal@2x.png` | 112×112 |
| `goods_crystal_emit@1x.png` | 56×56 |
| `goods_crystal_emit@2x.png` | 112×112 |
| `goods_electronics@1x.png` | 56×56 |
| `goods_electronics@2x.png` | 112×112 |
| `goods_electronics_emit@1x.png` | 56×56 |
| `goods_electronics_emit@2x.png` | 112×112 |
| `goods_food@1x.png` | 56×56 |
| `goods_food@2x.png` | 112×112 |
| `goods_fuel@1x.png` | 56×56 |
| `goods_fuel@2x.png` | 112×112 |
| `goods_fuel_emit@1x.png` | 56×56 |
| `goods_fuel_emit@2x.png` | 112×112 |
| `goods_gas@1x.png` | 56×56 |
| `goods_gas@2x.png` | 112×112 |
| `goods_gas_emit@1x.png` | 56×56 |
| `goods_gas_emit@2x.png` | 112×112 |
| `goods_ice@1x.png` | 56×56 |
| `goods_ice@2x.png` | 112×112 |
| `goods_iron_ore@1x.png` | 56×56 |
| `goods_iron_ore@2x.png` | 112×112 |
| `goods_machinery@1x.png` | 56×56 |
| `goods_machinery@2x.png` | 112×112 |
| `goods_medicine@1x.png` | 56×56 |
| `goods_medicine@2x.png` | 112×112 |
| `goods_void_shard@1x.png` | 56×56 |
| `goods_void_shard@2x.png` | 112×112 |
| `goods_void_shard_emit@1x.png` | 56×56 |
| `goods_void_shard_emit@2x.png` | 112×112 |
| `goods_water@1x.png` | 56×56 |
| `goods_water@2x.png` | 112×112 |
| `planet_desert@1x.png` | 56×56 |
| `planet_desert@2x.png` | 112×112 |
| `planet_gas@1x.png` | 56×56 |
| `planet_gas@2x.png` | 112×112 |
| `planet_ice@1x.png` | 56×56 |
| `planet_ice@2x.png` | 112×112 |
| `planet_lava@1x.png` | 56×56 |
| `planet_lava@2x.png` | 112×112 |
| `planet_ocean@1x.png` | 56×56 |
| `planet_ocean@2x.png` | 112×112 |
| `planet_rock@1x.png` | 56×56 |
| `planet_rock@2x.png` | 112×112 |
| `station_alien@1x.png` | 56×56 |
| `station_alien@2x.png` | 112×112 |
| `station_factory@1x.png` | 56×56 |
| `station_factory@2x.png` | 112×112 |
| `station_farm@1x.png` | 56×56 |
| `station_farm@2x.png` | 112×112 |
| `station_forge@1x.png` | 56×56 |
| `station_forge@2x.png` | 112×112 |
| `station_frontier@1x.png` | 56×56 |
| `station_frontier@2x.png` | 112×112 |
| `station_mining@1x.png` | 56×56 |
| `station_mining@2x.png` | 112×112 |
| `station_refinery@1x.png` | 56×56 |
| `station_refinery@2x.png` | 112×112 |
| `station_trade@1x.png` | 56×56 |
| `station_trade@2x.png` | 112×112 |
| `ui_cargo@1x.png` | 56×56 |
| `ui_cargo@2x.png` | 112×112 |
| `ui_credits@1x.png` | 56×56 |
| `ui_credits@2x.png` | 112×112 |
| `ui_danger@1x.png` | 56×56 |
| `ui_danger@2x.png` | 112×112 |
| `ui_hull@1x.png` | 56×56 |
| `ui_hull@2x.png` | 112×112 |
| `ui_jump@1x.png` | 56×56 |
| `ui_jump@2x.png` | 112×112 |
| `ui_map@1x.png` | 56×56 |
| `ui_map@2x.png` | 112×112 |
| `ui_power@1x.png` | 56×56 |
| `ui_power@2x.png` | 112×112 |
| `ui_shield@1x.png` | 56×56 |
| `ui_shield@2x.png` | 112×112 |
| `ui_trade@1x.png` | 56×56 |
| `ui_trade@2x.png` | 112×112 |
| `ui_workshop@1x.png` | 56×56 |
| `ui_workshop@2x.png` | 112×112 |

## 11. Logo ve arayüz

Yer: `game/assets/sprites/ui/`. 

| Dosya | Boyut |
|---|---|
| `logo_uzay.png` | 1216×426 |

## 12. Portreler (YENİ yol; oyun bugün kodla çiziyor)

Hikâye konuşanı × ifade, `game/data/story/main.json` ve `side.json` içindeki `who`/`expr` alanlarından. Dosya: `game/assets/sprites_bl/portraits/portrait_<who>_<expr>@2x.png`, 512×640. Yükleyici kodu henüz yok (sözleşme bölüm 4.1).

| Dosya adı | Satır sayısı | Var |
|---|---|---|
| `portrait_carrier_hood@2x.png` | 5 | YOK |
| `portrait_choir_light@2x.png` | 4 | YOK |
| `portrait_debt_many@2x.png` | 5 | YOK |
| `portrait_dort_can_bright@2x.png` | 6 | YOK |
| `portrait_dort_can_dim@2x.png` | 7 | YOK |
| `portrait_dort_can_still@2x.png` | 10 | YOK |
| `portrait_kuzgun_furious@2x.png` | 2 | YOK |
| `portrait_kuzgun_laugh@2x.png` | 3 | YOK |
| `portrait_kuzgun_smug@2x.png` | 5 | YOK |
| `portrait_lem_calm@2x.png` | 2 | YOK |
| `portrait_nehir_broken@2x.png` | 3 | YOK |
| `portrait_nehir_calm@2x.png` | 17 | YOK |
| `portrait_nehir_cold@2x.png` | 6 | YOK |
| `portrait_nehir_grief@2x.png` | 10 | YOK |
| `portrait_nehir_smile@2x.png` | 13 | YOK |
| `portrait_noor_approving@2x.png` | 6 | YOK |
| `portrait_noor_stern@2x.png` | 7 | YOK |
| `portrait_noor_tired@2x.png` | 5 | YOK |
| `portrait_one_count@2x.png` | 1 | YOK |
| `portrait_one_warm@2x.png` | 1 | YOK |
| `portrait_slow_deep@2x.png` | 4 | YOK |
| `portrait_tally_count@2x.png` | 9 | YOK |
| `portrait_usta_calm@2x.png` | 17 | YOK |
| `portrait_usta_grin@2x.png` | 6 | YOK |
| `portrait_usta_worried@2x.png` | 18 | YOK |
| `portrait_vela_alarmed@2x.png` | 2 | YOK |
| `portrait_vela_cold@2x.png` | 3 | YOK |
| `portrait_vela_polite@2x.png` | 7 | YOK |
| `portrait_whisper_hunger@2x.png` | 3 | YOK |
| `portrait_whisper_keeper@2x.png` | 8 | YOK |
| `portrait_whisper_song@2x.png` | 1 | YOK |
| `portrait_whisper_static@2x.png` | 19 | YOK |
| `portrait_whisper_warm@2x.png` | 5 | YOK |

Subay portreleri: `portrait_officer_<0-11>@2x.png` (insan) ve `portrait_officer_orun_<0-11>@2x.png` (Orun); sayı `Officer.Portrait` (`Officers.PortraitCount` = 12).

