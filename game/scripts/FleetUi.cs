using System;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Filo satırları (karar 319 MVP: liste + basit toplu işlem). İstasyonun Tersane sekmesi ve G paneli ortak kullanır.</summary>
public static class FleetUi
{
    public static readonly string[] OrderKeys = { "FLEET_ORDER_ESCORT", "FLEET_ORDER_MINE", "FLEET_ORDER_ATTACK", "FLEET_ORDER_GUARD", "FLEET_ORDER_TRADE", "FLEET_ORDER_SCOUT", "FLEET_ORDER_MOVE", "FLEET_ORDER_GATE", "FLEET_ORDER_SALVAGE" };
    public static readonly float[] RetreatSteps = { 0f, 0.3f, 0.6f };
    public static readonly float[] SellSteps = { 1f, 0.75f, 0.5f };

    public static string Name(Ship s) => TranslationServer.Translate(s.Design.Blueprint.NameKey) + " #" + (s.FleetSlot + 1);

    /// <summary>Filo listesini kutuya doldurur. sell != null ise satış düğmesi de çıkar.</summary>
    /// <summary>Liste sıralaması (görev 203): 0 sıra no, 1 boyut, 2 gövde canı, 3 grup.</summary>
    public static int SortMode;
    public static readonly string[] SortKeys = { "FLEET_SORT_SLOT", "FLEET_SORT_SIZE", "FLEET_SORT_HULL", "FLEET_SORT_GROUP" };

    public static void Build(VBoxContainer box, Simulation sim, Action changed, Action<Ship>? sell = null,
        Action<Ship, Uzay.Sim.Ships.ShipDesign>? refit = null, System.Collections.Generic.List<Uzay.Sim.Ships.ShipDesign>? refitDesigns = null)
    {
        string T(string k) => TranslationServer.Translate(k);
        var members = (SortMode switch
        {
            1 => Fleet.Members(sim).OrderByDescending(s => s.Design.Hull.SizeClass).ThenBy(s => s.FleetSlot),
            2 => Fleet.Members(sim).OrderBy(s => s.HullHp / MathF.Max(1, s.HullMax)).ThenBy(s => s.FleetSlot),
            3 => Fleet.Members(sim).OrderBy(s => s.Group == 0 ? 99 : s.Group).ThenBy(s => s.FleetSlot),
            _ => Fleet.Members(sim).OrderBy(s => s.FleetSlot),
        }).ToList();
        box.AddChild(Label(string.Format(T("FLEET_HEADER"), members.Count, Fleet.Cap(sim), sim.FleetIncome, Fleet.Used(sim)), 15, 0.7f));
        TaskGroupRows(box, sim, changed);
        if (members.Count == 0) { box.AddChild(Label(T("FLEET_EMPTY"), 14, 0.8f)); return; }

        // toplu emir
        var all = new HBoxContainer();
        all.AddChild(new Label { Text = T("FLEET_ALL") });
        for (int o = 0; o < 4; o++)
        {
            var order = (FleetOrder)o;
            all.AddChild(Btn(T(OrderKeys[o]), () =>
            {
                foreach (var s in Fleet.Members(sim))
                {
                    if (order == FleetOrder.Mine && s.MiningRange <= 0) continue;
                    if ((order == FleetOrder.Attack || order == FleetOrder.Guard) && s.MaxWeaponRange <= 0) continue;
                    s.Order = order;
                    if (order == FleetOrder.Guard) s.GuardStation = sim.NearestStation(s.Position)?.Id;
                }
                changed();
            }));
        }
        all.AddChild(new VSeparator());
        all.AddChild(Btn(string.Format(T("FLEET_RETREAT_ALL"), Keybinds.Label("fleet_retreat")), () => { Fleet.RetreatAll(sim); changed(); }));
        all.AddChild(Btn(string.Format(T("FLEET_RECALL"), Keybinds.Label("fleet_recall")), () => { Fleet.Recall(sim); changed(); }));
        all.AddChild(Btn(string.Format(T("FLEET_GATE_RETREAT"), Keybinds.Label("fleet_retreat")), () => { Groups.GateRetreat(sim); changed(); }));
        box.AddChild(all);
        // 6. tur: diziliş ve odak ateşi
        var tac = new HBoxContainer();
        tac.AddChild(Tip(Btn(string.Format(T("FLEET_FORMATION"), T(Main.FormationKeys[sim.Mech.Formation])), () => { sim.Mech.Formation = (sim.Mech.Formation + 1) % 3; changed(); }), "FLEET_FORMATION_TIP"));
        tac.AddChild(Tip(Btn(string.Format(T(sim.Mech.FocusFire ? "FLEET_FOCUS_ON" : "FLEET_FOCUS_OFF"), Keybinds.Label("fleet_focus")), () => { sim.Mech.FocusFire = !sim.Mech.FocusFire; changed(); }), "FLEET_FOCUS_TIP"));
        var autoGroups = Btn(T("FLEET_AUTO_GROUPS"), () => { Groups.AutoByRole(sim); changed(); });
        autoGroups.TooltipText = T("FLEET_AUTO_GROUPS_TIP");
        tac.AddChild(autoGroups);
        tac.AddChild(Tip(Btn(string.Format(T("FLEET_SORT"), T(SortKeys[SortMode])), () => { SortMode = (SortMode + 1) % SortKeys.Length; changed(); }), "FLEET_SORT_TIP"));
        if (members.Any(s => s.Design.Parts.Any(p => p.Def.Category == Uzay.Sim.Data.PartCategory.Hangar)))
            tac.AddChild(Tip(Btn(T(sim.Mech.DronesRecalled ? "FLEET_DRONES_RECALLED" : "FLEET_DRONES_OUT"), () => { GroupTools.ToggleDrones(sim); changed(); }), "FLEET_DRONES_TIP"));
        if (sim.Mech.Scouts.Count > 0) tac.AddChild(new Label { Text = string.Format(T("HUD_SCOUTS"), sim.Mech.Scouts.Count, sim.Mech.Scouts.Min(x => x.Timer)) });
        box.AddChild(tac);

        foreach (var s in members)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            string state = s.HoldAtStation ? T("FLEET_STATE_HOLD")
                : s.FleetState == FleetState.Retreating ? T("FLEET_STATE_RETREAT")
                : s.FleetState == FleetState.ToStation ? T("FLEET_STATE_SELLING") : "";
            row.AddChild(new Label
            {
                Text = $"{Name(s)}{(s.Kills > 0 ? $" ({T(Veterans.RankKeys[Veterans.Rank(s.Kills)])}, {s.Kills})" : "")}   {T("HUD_HULL")}: {s.HullHp:0}/{s.HullMax:0}   {T("FLEET_CARGO")}: {s.CargoUsed:0}/{s.CargoCapacity:0}{(s.AmmoMax > 0 ? $"   {T("HUD_AMMO")}: {s.Ammo}/{s.AmmoMax}" : "")}  {state}",
                CustomMinimumSize = new Vector2(420, 0),
            });
            row.AddChild(Tip(Btn(s.Group == 0 ? T("FLEET_GROUP_NONE") : string.Format(T("FLEET_GROUP"), s.Group) + " " + T(Groups.NameKeys[s.Group]), () => { Groups.Cycle(s); changed(); }), "FLEET_GROUP_TIP"));
            // görev: tıkla, sıradaki uygun göreve geç (keşif ayrı düğme)
            row.AddChild(Tip(Btn(string.Format(T("FLEET_ORDER_CYCLE"), T(OrderKeys[(int)s.Order])), () => { s.Order = NextOrder(s); if (s.Order == FleetOrder.Guard) s.GuardStation = sim.NearestStation(s.Position)?.Id; s.Trade = null; changed(); }), OrderKeys[(int)s.Order] + "_TIP"));
            var scout = Btn(T("FLEET_SEND_SCOUT"), () => { Scouting.Send(sim, s); changed(); });
            scout.Disabled = s.Order == FleetOrder.Scout || !Scouting.CanScout(sim, s) || Scouting.SuggestGate(sim) is null;
            scout.TooltipText = ScoutReason(sim, s) ?? T("FLEET_SEND_SCOUT_TIP");
            row.AddChild(scout);
            var auto = Btn(T("FLEET_AUTO_SCOUT"), () => { Scouting.Send(sim, s, true); changed(); });
            auto.Disabled = scout.Disabled;
            auto.TooltipText = ScoutReason(sim, s) ?? T("FLEET_AUTO_SCOUT_TIP");
            row.AddChild(auto);
            if (sim.PlayerShip is { } pl && sim.DockedStation(pl) is not null)
                row.AddChild(Tip(Btn(T("FLEET_FLAGSHIP"), () => { Fleet.SwapFlagship(sim, s); changed(); }), "FLEET_FLAGSHIP_TIP"));
            row.AddChild(Tip(Btn(T(s.Risk == FleetRisk.Bold ? "FLEET_RISK_BOLD" : "FLEET_RISK_CAUTIOUS"),
                () => { s.Risk = s.Risk == FleetRisk.Bold ? FleetRisk.Cautious : FleetRisk.Bold; changed(); }), "FLEET_RISK_TIP"));
            int ri = Array.IndexOf(RetreatSteps, s.RetreatAt);
            row.AddChild(Tip(Btn(string.Format(T("FLEET_RETREAT"), s.RetreatAt <= 0 ? T("FLEET_RETREAT_OFF") : $"%{s.RetreatAt * 100:0}"),
                () => { s.RetreatAt = RetreatSteps[(Math.Max(ri, 0) + 1) % RetreatSteps.Length]; changed(); }), "FLEET_RETREAT_TIP"));
            if (s.MiningRange > 0)
            {
                int si = Array.IndexOf(SellSteps, s.SellAt);
                row.AddChild(Tip(Btn(string.Format(T("FLEET_SELL_AT"), s.SellAt * 100),
                    () => { s.SellAt = SellSteps[(Math.Max(si, 0) + 1) % SellSteps.Length]; changed(); }), "FLEET_SELL_AT_TIP"));
            }
            if (sell is not null)
                row.AddChild(Btn(string.Format(T("FLEET_SELL"), Fleet.SellValue(sim, s)), () => sell(s)));
            if (refit is not null && refitDesigns is { Count: > 0 })
            {
                // yeniden donatım (görev 202): listeden tasarım seç, fark ücreti ödenir
                var mb = new MenuButton { Text = T("FLEET_REFIT"), Flat = false, TooltipText = T("FLEET_REFIT_TIP") };
                var pop = mb.GetPopup();
                var opts = refitDesigns.Where(d => d.Blueprint.Id != s.Design.Blueprint.Id).ToList();
                for (int k = 0; k < opts.Count; k++)
                    pop.AddItem(string.Format(T("FLEET_REFIT_ITEM"), T(opts[k].Blueprint.NameKey is { Length: > 0 } nk ? nk : opts[k].Blueprint.Id), Refit.Cost(s, opts[k])), k);
                var ship = s;
                pop.IdPressed += id => { refit(ship, opts[(int)id]); };
                row.AddChild(mb);
            }
            box.AddChild(row);
        }
        box.AddChild(Label(T("FLEET_HELP"), 13, 0.65f));
    }

    /// <summary>Kontrol grupları ve görev grupları (görev 120-124): grubu haritadaki rota hedefine gönder, görevini değiştir, geri çağır.</summary>
    private static void TaskGroupRows(VBoxContainer box, Simulation sim, Action changed)
    {
        string T(string k) => TranslationServer.Translate(k);
        int? dest = sim.RouteTarget;
        for (int g = 1; g <= Groups.Max; g++)
        {
            int n = Groups.Count(sim, g);
            if (n == 0) continue;
            int gg = g;
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = string.Format(T("FLEET_GROUP_ROW"), g, n) });
            // duruş (görev 169): tıklayınca serbest → saldırgan → savunma → ateş kes
            var st = Btn(string.Format(T("FLEET_STANCE"), T(Stances.Keys[Stances.Of(sim, g)])), () => { Stances.Cycle(sim, gg); changed(); });
            st.TooltipText = string.Format(T("FLEET_STANCE_TIP"), g);
            row.AddChild(st);
            // grup çekilme eşiği (görev 199)
            float ra = Fleet.Members(sim).First(x => x.Group == g).RetreatAt;
            var rt = Btn(string.Format(T("FLEET_GROUP_RETREAT"), ra <= 0 ? T("FLEET_RETREAT_OFF") : $"%{ra * 100:0}"), () => { GroupTools.CycleRetreat(sim, gg); changed(); });
            rt.TooltipText = T("FLEET_RETREAT_TIP");
            row.AddChild(rt);
            foreach (var mission in TaskGroups.Missions)
            {
                var b = Btn(string.Format(T("FLEET_SEND_GROUP"), T("MISSION_" + mission.ToUpperInvariant()), dest is int d ? sim.Galaxy[d].Name : "—"),
                    () => { if (dest is int dd) TaskGroups.Send(sim, gg, dd, mission); changed(); });
                b.Disabled = dest is null || dest == sim.CurrentSystem.Id;
                row.AddChild(b);
            }
            box.AddChild(row);
        }
        if (sim.Mech.TaskGroups.Count > 0) box.AddChild(Label(T("FLEET_TASKGROUPS"), 14, 0.7f));
        foreach (var tg in sim.Mech.TaskGroups.ToList())
        {
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = string.Format(T(tg.Returning ? "HUD_TASKGROUP_BACK" : tg.Travel > 0 ? "HUD_TASKGROUP_TRAVEL" : "HUD_TASKGROUP"),
                tg.Id, sim.Galaxy[tg.System].Name, tg.Ships.Count, T("MISSION_" + tg.Mission.ToUpperInvariant()), tg.Travel), CustomMinimumSize = new Vector2(420, 0) });
            if (!tg.Returning)
            {
                int next = (Array.IndexOf(TaskGroups.Missions, tg.Mission) + 1) % TaskGroups.Missions.Length;
                row.AddChild(Btn(T("FLEET_MISSION_CYCLE"), () => { TaskGroups.SetMission(sim, tg.Id, TaskGroups.Missions[next]); changed(); }));
                row.AddChild(Btn(T("FLEET_GROUP_RECALL"), () => { TaskGroups.Recall(sim, tg.Id); changed(); }));
            }
            box.AddChild(row);
        }
        if (Enumerable.Range(1, Groups.Max).Sum(g => Groups.Count(sim, g)) > 0 || sim.Mech.TaskGroups.Count > 0)
            box.AddChild(Label(T("FLEET_GROUP_HELP"), 13, 0.65f));
    }

    /// <summary>Düğme neden kapalı (görev 163); açıksa null.</summary>
    private static string T(string k) => TranslationServer.Translate(k);

    private static string? ScoutReason(Simulation sim, Ship s) =>
        s.Order == FleetOrder.Scout ? T("FLEET_WHY_SCOUTING")
        : Scouting.SuggestGate(sim) is null ? T("FLEET_WHY_NO_GATE")
        : !Scouting.CanScout(sim, s) ? T("FLEET_WHY_CANT_SCOUT") : null;

    private static readonly FleetOrder[] Cycle = { FleetOrder.Escort, FleetOrder.Mine, FleetOrder.Attack, FleetOrder.Guard, FleetOrder.Trade, FleetOrder.Salvage };

    /// <summary>Eşlik → kaz → saldır → koru → ticaret → hurda topla → eşlik; gemiye uymayanlar atlanır.</summary>
    public static FleetOrder NextOrder(Ship s)
    {
        int o = Math.Max(0, Array.IndexOf(Cycle, s.Order));
        for (int i = 1; i <= Cycle.Length; i++)
        {
            var n = Cycle[(o + i) % Cycle.Length];
            if (n == FleetOrder.Salvage && s.CargoCapacity < 5) continue;
            if (n == FleetOrder.Mine && s.MiningRange <= 0) continue;
            if ((n == FleetOrder.Attack || n == FleetOrder.Guard) && s.MaxWeaponRange <= 0) continue;
            if (n == FleetOrder.Trade && s.CargoCapacity < 5) continue;
            return n;
        }
        return FleetOrder.Escort;
    }

    private static Label Label(string text, int size, float alpha)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, alpha) };
        l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }

    /// <summary>Düğmeye açıklama ipucu (görev 186).</summary>
    private static Button Tip(Button b, string key) { b.TooltipText = T(key); return b; }

    private static Button Btn(string text, Action press)
    {
        var b = new Button { Text = text };
        b.Pressed += press;
        return b;
    }
}

/// <summary>G: filo paneli; oyun duraklamaz (gerçek zamanlı emir), her saniye tazelenir.</summary>
public partial class FleetPanel : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _box = null!;
    private Simulation? _sim;
    private double _t;

    public bool IsOpen => _panel.Visible;

    public override void _Ready()
    {
        Layer = 24;
        _panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -560, OffsetRight = 560, OffsetTop = -380, OffsetBottom = -16, Visible = false };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        v.AddChild(head);
        head.AddChild(Paper.Title(Tr("FLEET_TITLE"), 22));
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        head.AddChild(Paper.Button(Tr("FLEET_CLOSE"), Close, expand: false));
        _box = new VBoxContainer();
        _box.AddThemeConstantOverride("separation", 6);
        v.AddChild(_box);
    }

    public void Toggle(Simulation sim)
    {
        if (IsOpen) { Close(); return; }
        _sim = sim;
        _panel.Visible = true;
        UiFx.In(_panel);
        Refresh();
    }

    public void Close() => _panel.Visible = false;

    private void Refresh()
    {
        if (_sim is null) return;
        foreach (var c in _box.GetChildren()) c.QueueFree();
        FleetUi.Build(_box, _sim, Refresh);
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        _t += delta;
        if (_t > 1) { _t = 0; Refresh(); }
    }
}
