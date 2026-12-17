using Uzay.Sim.Flight;
using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;
public static partial class Hooks
{
    // Catalogue identities survive capture. A stolen hull keeps its construction,
    // while the faction marker continues to come from the simulation.
    static readonly string[] RaiderPlans = {
        "pirate_raider","pirate_brute","pirate_sniper","pirate_bomber",
        "korsan_hauler","korsan_corvette","korsan_frigate","korsan_cruiser",
        "korsan_battleship","korsan_dreadnought","pirate_nest"
    };
    static bool RaiderModel(ShipDesign d) => d.Blueprint.Race=="korsan" || d.Blueprint.Id.StartsWith("korsan_",StringComparison.Ordinal) ||
        (d.Blueprint.Id.StartsWith("pirate_",StringComparison.Ordinal) && Array.IndexOf(RaiderPlans,d.Blueprint.Id)>=0);

    static bool RaiderHull(Ship ship) => RaiderModel(ship.Design) ||
        (ship.Faction==1 && ship.Ai is AiKind.Pirate or AiKind.Nest &&
         ship.Style!="orgu" && ship.Design.Blueprint.Race!="orgu");

    static string RaiderPart(PartDef p)
    {
        if(p.Shape!=null)return FleetCorner(CellShapes.Char(p.Shape,0));
        if(p.Category==PartCategory.Armor && p.Width==1 && p.Height==1)return "raider_plate";
        return p.Id switch
        {
            "engine_small" or "engine_medium" => "raider_"+p.Id,
            "cannon" or "flak_cannon" => "raider_gun",
            "laser" => "raider_laser",
            "missile_rack" or "rocket_salvo" or "torpedo_launcher" => "raider_launcher",
            _ => FleetPart(p)
        };
    }

    static string? RaiderRoof(PartDef p) => p.Category switch
    {
        PartCategory.Reactor when p.Width==p.Height => "raider_core",
        PartCategory.Bridge when p.Width==2*p.Height => "raider_bridge",
        PartCategory.Cargo when p.Width==p.Height => "raider_vent",
        _ => p.Id=="quarters" ? "raider_vent" : null
    };
}
