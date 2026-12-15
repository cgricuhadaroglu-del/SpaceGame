using Uzay.Sim.Data;

namespace Uzay.ShipGen;

/// <summary>Irk donanım tabloları (elle yerleşimli küçük gemilerde donanım <see cref="Silhouette.Layouts"/> açıklamasından gelir). Dizin: 0 yük gemisi, 1 korvet, 2 firkateyn, 3 kruvazör, 4 savaş gemisi, 5 dretnot.</summary>
public static class Kits
{
    public static readonly string[] Races = { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" };
    public static readonly string[] RoleSlug = { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" };

    public sealed record Kit(
        (string Id, int N)[] Engines,
        (string Id, int N)[] Guns,     // sabit, burna bakan
        (string Id, int N)[] Turrets,  // kenarlara
        (string Id, int N)[] Shields,
        string Reactor,
        (string Id, int N)[] Extras,   // ambar, hangar, sığa, tarayıcı...
        string Armor, double ArmorCover, string Bridge = "bridge");

    static (string, int)[] L(params (string, int)[] x) => x;

    public static StanceDef? Stance(string race) => race switch
    {
        "mavi" => new StanceDef(2, 0, false),
        "kul" => new StanceDef(0, 0, true),
        "orun" => new StanceDef(1, 1, true),
        "korsan" => new StanceDef(0, 0, false),
        _ => null,
    };

    public static Kit Of(string race, int k) => race switch
    {
        // Kehribar: kinetik top, füze, ağır zırh
        "kehribar" => k switch
        {
            0 => new(L(("engine_medium", 2)), L(), L(("turret_light", 2)), L(("shield_generator", 1)), "reactor_small", L(("cargo_bay", 4)), "armor_plate", 1.0),
            1 => new(L(("engine_pulse", 2)), L(("cannon", 2)), L(("turret_light", 2)), L(("shield_generator", 1)), "reactor_small", L(), "armor_plate", 1.0),
            2 => new(L(("engine_heavy", 2), ("engine_small", 2)), L(("gatling", 2), ("rocket_salvo", 2)), L(("turret_light_t3", 4)), L(("shield_t2", 1)), "reactor_small", L(("missile_magazine", 1)), "armor_reactive", 1.0),
            3 => new(L(("engine_nuclear", 2), ("engine_medium", 2)), L(("cannon_t3", 2), ("sniper_cannon", 2)), L(("turret_heavy", 2), ("turret_gatling", 2)), L(("shield_t3", 2)), "reactor_large", L(("missile_magazine", 1), ("cargo_bay", 1)), "armor_dense", 1.0),
            4 => new(L(("engine_titan", 1), ("engine_medium", 2)), L(("siege_cannon", 2), ("gatling_t4", 2)), L(("turret_siege", 2), ("turret_heavy", 2), ("pd_heavy", 4)), L(("shield_t4", 2)), "reactor_capital", L(("capacitor_large", 1), ("cargo_bay_t3", 1)), "armor_t5", 0.7, "admiral_bridge"),
            _ => new(L(("engine_titan", 1), ("engine_nuclear", 2)), L(("siege_cannon", 2), ("sniper_t4", 2), ("gatling_t4", 2)), L(("turret_siege", 2), ("turret_heavy", 4), ("pd_battery", 4)), L(("shield_capital", 2)), "reactor_core", L(("missile_silo", 2), ("capacitor_bank", 2), ("cargo_hold_capital", 1)), "armor_t5", 0.7, "admiral_bridge"),
        },
        // Mavi: ışın, çok taret, kalkan; zırh ince
        "mavi" => k switch
        {
            0 => new(L(("engine_mavi", 2)), L(), L(("point_defense", 2)), L(("shield_t2", 2)), "reactor_small", L(("cargo_bay", 3)), "armor_ceramic", 0.5),
            1 => new(L(("engine_mavi", 1), ("engine_ion", 2)), L(("mavi_beam", 2)), L(), L(("shield_generator", 1)), "reactor_small", L(), "armor_ceramic", 0.5),
            2 => new(L(("engine_mavi", 2), ("engine_ion", 2)), L(("mavi_beam", 2), ("pulse_laser", 2)), L(("point_defense", 2), ("turret_light_t3", 2), ("turret_t4", 1)), L(("shield_t3", 1)), "reactor_small", L(("capacitor", 2)), "armor_ceramic", 0.55),
            3 => new(L(("engine_mavi", 3), ("engine_ion_array", 2)), L(("laser_t3", 2), ("disruptor", 2)), L(("turret_t4", 4), ("pd_heavy", 2)), L(("shield_t3", 2)), "reactor_large", L(("capacitor_large", 1), ("scanner_long", 1)), "armor_nanite", 0.6),
            4 => new(L(("engine_fusion", 2), ("engine_mavi", 2)), L(("laser_t4", 2), ("pulse_laser_t4", 2)), L(("turret_nova", 2), ("turret_t4", 4), ("pd_battery", 2)), L(("shield_capital", 1), ("shield_t4", 1)), "reactor_capital", L(("capacitor_bank", 1), ("scanner_long", 1), ("thruster_large", 2)), "armor_nanite", 0.65, "admiral_bridge"),
            _ => new(L(("engine_fusion", 2), ("engine_mavi", 4)), L(("spinal_lance", 2), ("laser_t4", 2), ("pulse_laser_t4", 2)), L(("turret_nova", 4), ("turret_t4", 4), ("pd_battery", 4)), L(("shield_capital", 4)), "reactor_core", L(("capacitor_bank", 2), ("hangar_capital", 1)), "armor_nanite", 0.7, "admiral_bridge"),
        },
        // Korsan: roket, füze, torpido, art yakıcı; yamalı zırh
        "korsan" => k switch
        {
            0 => new(L(("engine_medium", 1), ("engine_small", 2)), L(("rocket_pod", 2)), L(("turret_light", 2)), L(), "reactor_small", L(("smuggler_hold", 2), ("cargo_bay", 2)), "armor_plate", 0.5),
            1 => new(L(("engine_afterburner", 1), ("engine_small", 2)), L(("rocket_pod", 4), ("cannon", 1)), L(("turret_light", 2)), L(), "reactor_small", L(), "armor_plate", 0.55),
            2 => new(L(("engine_afterburner", 2), ("engine_small", 2)), L(("rocket_salvo", 2), ("gatling", 2), ("scatter_cannon", 2)), L(("turret_light", 4)), L(("shield_generator", 1)), "reactor_small", L(), "armor_composite", 0.85),
            3 => new(L(("engine_afterburner", 2), ("engine_nuclear", 2)), L(("torpedo_launcher", 2), ("missile_t3", 2), ("scatter_t3", 2), ("gatling", 2)), L(("turret_heavy", 2), ("turret", 3)), L(("shield_t2", 2)), "reactor_large", L(("missile_magazine", 1)), "armor_reactive", 0.85),
            4 => new(L(("engine_large", 2), ("engine_afterburner", 4)), L(("torpedo_launcher", 2), ("missile_t4", 2), ("gatling_t4", 2), ("gatling", 2), ("plasma_thrower", 2)), L(("turret_heavy", 4), ("turret", 6)), L(("shield_t3", 3)), "reactor_large", L(("missile_silo", 1), ("hangar", 1), ("missile_magazine", 1)), "armor_reactive", 0.85),
            _ => new(L(("engine_titan", 1), ("engine_nuclear", 2), ("engine_afterburner", 2)), L(("torpedo_launcher", 2), ("missile_t4", 2), ("gatling_t4", 4), ("plasma_thrower", 2), ("rocket_salvo", 2)), L(("turret_heavy", 10), ("turret", 4)), L(("shield_t4", 4)), "reactor_capital", L(("missile_silo", 1), ("hangar", 2), ("missile_magazine", 1)), "armor_reactive", 0.85),
        },
        // Orun: çan mızrağı, boşluk mızrağı, rezonans motoru, kendini onaran kabuk
        "orun" => k switch
        {
            0 => new(L(("engine_orun", 2)), L(("orun_chime", 1)), L(), L(("shield_t3", 1)), "reactor_small", L(("cargo_bay_t3", 3)), "armor_nanite", 0.5),
            1 => new(L(("engine_orun", 2)), L(("orun_chime", 2)), L(("point_defense", 2)), L(("shield_t3", 1)), "reactor_small", L(), "armor_nanite", 0.6),
            2 => new(L(("engine_orun", 3)), L(("orun_chime", 4)), L(), L(("shield_t3", 2)), "reactor_small", L(), "armor_crystal", 0.7),
            3 => new(L(("engine_orun", 4)), L(("orun_chime", 4), ("thermal_lance", 2)), L(("turret_t4", 4)), L(("shield_t4", 2)), "reactor_large", L(("repair_beam_t4", 2)), "armor_bio", 0.75),
            4 => new(L(("engine_orun", 6)), L(("void_lance", 4), ("orun_chime", 4)), L(("turret_plasma", 2), ("turret_t4", 4)), L(("shield_t4", 4)), "reactor_large", L(("repair_beam_t4", 2), ("capacitor_large", 2)), "armor_bio", 0.8),
            _ => new(L(("engine_fusion", 2), ("engine_orun", 4)), L(("void_lance", 6), ("orun_chime", 4), ("thermal_lance", 2)), L(("turret_plasma", 6), ("turret_t4", 6)), L(("shield_capital", 4)), "reactor_capital", L(("repair_beam_t4", 4), ("capacitor_bank", 2)), "armor_bio", 0.8),
        },
        // Kül: toz saçan, faz motoru; hızlı, ince zırh, az kalkan
        "kul" => k switch
        {
            0 => new(L(("engine_kul", 2)), L(("kul_dust", 1)), L(), L(), "reactor_small", L(("cargo_bay_t3", 2)), "armor_nanite", 0.3),
            1 => new(L(("engine_kul", 2)), L(("kul_dust", 3)), L(), L(), "reactor_small", L(), "armor_nanite", 0.35),
            2 => new(L(("engine_kul", 3)), L(("kul_dust", 2), ("plasma_thrower", 2)), L(("turret_t4", 2)), L(("shield_t2", 1)), "reactor_small", L(), "armor_nanite", 0.4),
            3 => new(L(("engine_kul", 5)), L(("kul_dust", 4), ("plasma_thrower", 2), ("plasma_t4", 2)), L(("turret_t4", 4)), L(("shield_t3", 1)), "reactor_large", L(("capacitor_large", 1)), "armor_nanite", 0.45),
            4 => new(L(("engine_kul", 7)), L(("kul_dust", 8), ("disruptor", 2), ("plasma_t4", 4)), L(("turret_plasma", 4), ("turret_t4", 4)), L(("shield_t4", 4)), "reactor_large", L(("capacitor_large", 2)), "armor_nanite", 0.8),
            _ => new(L(("engine_fusion", 2), ("engine_kul", 6)), L(("kul_dust", 8), ("disruptor", 2), ("pulse_laser_t4", 2), ("plasma_t4", 4)), L(("turret_plasma", 5), ("turret_t4", 6)), L(("shield_capital", 2), ("shield_t4", 2)), "reactor_capital", L(("capacitor_bank", 2)), "armor_nanite", 0.65),
        },
        // Sayıcılar: ray darbesi, sessiz motor; tayfasız
        _ => k switch
        {
            0 => new(L(("engine_orgu", 4)), L(("orgu_pulse", 2)), L(), L(("shield_t3", 1)), "reactor_small", L(("cargo_bay_t3", 3)), "armor_nanite", 0.6),
            1 => new(L(("engine_orgu", 4)), L(("orgu_pulse", 4)), L(("orgu_lance", 1)), L(("shield_t3", 1)), "reactor_small", L(), "armor_nanite", 0.7),
            2 => new(L(("engine_orgu", 8)), L(("orgu_pulse", 6), ("sniper_cannon", 2)), L(("orgu_lance", 2)), L(("shield_t3", 2)), "reactor_small", L(), "armor_nanite", 0.8),
            3 => new(L(("engine_orgu", 10)), L(("orgu_pulse", 8), ("sniper_t4", 2)), L(("orgu_lance", 4)), L(("shield_t3", 3)), "reactor_large", L(("capacitor_large", 1)), "armor_nanite", 0.8),
            4 => new(L(("engine_fusion", 2), ("engine_orgu", 10)), L(("orgu_pulse", 10), ("sniper_t4", 2), ("gatling_t4", 2)), L(("orgu_lance", 8), ("turret_plasma", 2)), L(("shield_t4", 4)), "reactor_large", L(("capacitor_large", 2)), "armor_t5", 0.85),
            _ => new(L(("engine_fusion", 2), ("engine_orgu", 16)), L(("orgu_pulse", 14), ("sniper_t4", 4), ("gatling_t4", 2)), L(("orgu_lance", 12), ("turret_plasma", 8)), L(("shield_capital", 3)), "reactor_capital", L(("capacitor_bank", 2)), "armor_t5", 0.85),
        },
    };
}
