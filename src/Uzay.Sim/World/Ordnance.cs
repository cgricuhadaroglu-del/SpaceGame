using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>A sealed case takes one cargo unit. Only a complete case fits a depleted magazine.</summary>
public static class Ordnance
{
    public const string Case = "round_case";
    public const int Rounds = Fabricator.RoundsPerAlloy;
    public const float Price = Rounds * Resupply.PricePerRound;

    public static bool Fits(Ship ship,int room=-1,bool useAlloy=false)
    {
        if (!useAlloy && ship.CargoFree < 1) return false;
        var hold = RoomCargo.For(ship);
        foreach (var slot in hold.Slots)
        {
            if (!hold.Accessible(slot,room)) continue;
            if (slot.Accepts(Case) && slot.Capacity-slot.Count >= 1) return true;
            // Consume visits alloy slots in the same order as this scan.
            if (!useAlloy || slot.Good!="alloy") continue;
            if (slot.Count<=1 && slot.Capacity>=1 && slot.Reserved==null) return true;
            useAlloy=false;
        }
        return false;
    }

    public static TradeResult Buy(Simulation sim,Station port)
    {
        if (sim.PlayerShip is not {} ship || sim.DockedStation(ship)!=port) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        if (!(sim.Credits>=Price)) return TradeResult.NotEnoughCredits;
        if (!Fits(ship)) return TradeResult.NotEnoughSpace;
        RoomCargo.For(ship).StoreOutput(Case,-1);
        sim.Credits-=Price;
        return TradeResult.Ok;
    }

    public static bool Reload(Ship ship)
    {
        if (ship.Destroyed || ship.Disabled || !ship.UsesAmmo || ship.AmmoMax-ship.Ammo<Rounds ||
            ship.CargoOf(Case)<1) return false;
        var hold=RoomCargo.For(ship);
        for (int i=0;i<ship.Design.Parts.Count;i++)
        {
            var def=ship.Design.Parts[i].Def;
            if (!def.IsGun || def.Magazine<=0 || Missiles.IsLauncher(def) || !ship.IsPartAlive(i)) continue;
            if (!hold.Slots.Any(slot=>slot.Good==Case && slot.Count>=1 && hold.Accessible(slot,i))) continue;
            hold.Consume(Case,1,i);
            ship.Ammo+=Rounds;
            return true;
        }
        return false;
    }
}
