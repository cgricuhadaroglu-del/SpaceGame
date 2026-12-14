using System.Collections.Generic;
using System;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// 0: imparatorluk paneli (25-26. tur, karar 469-471, 513-539). Üs ağı, koloniler, kendi cumhuriyetin ve diplomasi
/// tek panelde; her düğmenin ipucu ve devre dışıysa nedeni var. Oyun duraklamaz; saniyede bir tazelenir.
/// </summary>
public partial class EmpirePanel : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _box = null!;
    private Label _status = null!;
    private Simulation? _sim;
    private double _t;
    private string _tab = "bases";
    private readonly System.Collections.Generic.List<Button> _tabButtons = new();
    private string _name = "";
    private string _policy = "trade";

    public bool IsOpen => _panel.Visible;
    /// <summary>İsim kutusuna yazılırken uçuş tuşları çalışmasın.</summary>
    public bool Typing => IsOpen && GetViewport().GuiGetFocusOwner() is LineEdit;

    public override void _Ready()
    {
        Layer = 24;
        _panel = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -540, OffsetRight = 540, OffsetTop = -340, OffsetBottom = 340, Visible = false };
        Paper.Apply(_panel);
        Paper.Modal(_panel, 1140, 780, dim: true); // 14.12: ekrana sığar, ortada, arkası kararır
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        v.AddChild(head);
        head.AddChild(Paper.Title(Tr("EMPIRE_TITLE"), 22));
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        foreach (var t in new[] { "bases", "colonies", "republic", "diplomacy", "orders" })
        {
            var b = new Button { Text = Tr("EMPIRE_TAB_" + t.ToUpperInvariant()), ToggleMode = false };
            b.Pressed += () => { _tab = t; _status.Text = ""; Refresh(); };
            b.SetMeta("tab", t);
            _tabButtons.Add(b);
            head.AddChild(b);
        }
        head.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
        head.AddChild(Paper.CloseButton(Close, Keybinds.Label("empire")));
        _status = new Label(); _status.AddThemeColorOverride("font_color", UiTheme.Bad);
        v.AddChild(_status);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        v.AddChild(scroll);
        _box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _box.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_box);
    }

    public void Toggle(Simulation sim, string? tab = null)
    {
        if (IsOpen && tab is null) { Close(); return; }
        _sim = sim;
        if (tab is not null) _tab = tab;
        _status.Text = "";
        _panel.Visible = true;
        UiFx.In(_panel);
        Refresh();
    }

    public void Close() => _panel.Visible = false;

    private void Do(Func<TradeResult> act, string sound = "ui_confirm")
    {
        var r = act();
        _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
        AudioDirector.Ui(r == TradeResult.Ok ? sound : "ui_error");
        Refresh();
    }

    private void Refresh()
    {
        foreach (var tb in _tabButtons) ButtonStyle.Selected(tb, (string)tb.GetMeta("tab") == _tab);
        if (_sim is not { } sim) return;
        foreach (var c in _box.GetChildren()) c.QueueFree();
        // ortak üst satır: ağın günlük getirisi, saldırı uyarısı, bekleyen karar
        _box.AddChild(Text(string.Format(Tr("EMPIRE_SUMMARY"), sim.Mech.Bases.Count, sim.Mech.Colonies.Count, sim.Mech.LastNetwork,
            sim.Mech.OwnRepublic ?? Tr("EMPIRE_NO_REPUBLIC"))));
        if (sim.Mech.SiteAlert is { } a)
        {
            _box.AddChild(Warn(string.Format(Tr("EMPIRE_ALERT"), sim.Galaxy[a.System].Name, a.Strength, a.Timer)));
            if (a.System != sim.CurrentSystem.Id)
                _box.AddChild(Btn(sim.RouteTarget == a.System ? Tr("EMPIRE_ROUTE_SET") : Tr("EMPIRE_ROUTE_TO_ALERT"),
                    () => Do(() => Round27.RouteToAlert(sim) ? TradeResult.Ok : TradeResult.Busy), true));
        }
        if (sim.Mech.Choice is { } ch) ChoiceRows(sim, ch);
        switch (_tab)
        {
            case "colonies": Colonies(sim); break;
            case "republic": Republic(sim); break;
            case "diplomacy": Diplomacy(sim); break;
            case "orders": Orders(sim); break;
            default: Bases(sim); break;
        }
    }

    private void ChoiceRows(Simulation sim, PendingChoice ch)
    {
        string k = "CHOICE_" + ch.Kind.ToUpperInvariant();
        _box.AddChild(Head(Tr(k + "_TITLE")));
        _box.AddChild(Text(Tr(k + "_TEXT")));
        var row = new HBoxContainer();
        row.AddChild(Btn(Tr(k + "_A"), () => Do(() => Round25.Choose(sim, 0)), true));
        row.AddChild(Btn(Tr(k + "_B"), () => Do(() => Round25.Choose(sim, 1)), true));
        _box.AddChild(row);
    }

    private void Bases(Simulation sim)
    {
        var p = sim.PlayerShip;
        _box.AddChild(Head(Tr("BASES_BUILD_HEAD")));
        var why = p is null ? TradeResult.NoMarket : Round25.CanBuildBase(sim, p);
        _box.AddChild(Text(string.Format(Tr("BASES_BUILD_INFO"), Round25.BaseCost, Round25.BaseAlloy, Round25.BaseMachinery, Round25.BuildDays, Round25.SlotsPerSystem)));
        var row = new HBoxContainer();
        foreach (var role in Round25.Roles)
        {
            var b = Btn(Tr("BASE_ROLE_" + role.ToUpperInvariant()), () => Do(() => Round25.BuildBase(sim, p!, role)), why == TradeResult.Ok);
            b.TooltipText = Tr("BASE_ROLE_" + role.ToUpperInvariant() + "_TIP");
            row.AddChild(b);
        }
        _box.AddChild(row);
        if (why != TradeResult.Ok) _box.AddChild(Warn(Tr("BASES_WHY_" + why.ToString().ToUpperInvariant())));

        _box.AddChild(Head(string.Format(Tr("BASES_LIST_HEAD"), sim.Mech.Bases.Count)));
        if (sim.Mech.Bases.Count == 0) _box.AddChild(Text(Tr("BASES_NONE")));
        foreach (var b in sim.Mech.Bases)
        {
            var d = Round25.Daily(sim, b);
            string state = !Round25.Ready(sim, b) ? string.Format(Tr("BASE_BUILDING"), b.ReadyDay - sim.Day)
                : b.DamagedUntil >= sim.Day ? string.Format(Tr("BASE_DAMAGED"), b.DamagedUntil - sim.Day + 1) : Tr("BASE_OK");
            // üs kartı (sanat turu v0.44): başlık + rol, durum, gelir, savunma rozetleri + modül çipleri
            float net = d.Gross - d.Upkeep - d.Tax;
            var roleCol = b.Role switch { "trade" => Paper.Warn, "military" => Paper.Bad, "research" => Paper.Info, _ => new Color(0.5f, 0.4f, 0.65f) };
            var card = Paper.Card(_box, roleCol);
            var top = new HFlowContainer();
            top.AddThemeConstantOverride("h_separation", 8);
            var nameL = new Label { Text = $"#{b.Id}  {sim.Galaxy[b.System].Name}" };
            nameL.AddThemeFontSizeOverride("font_size", 17);
            top.AddChild(nameL);
            top.AddChild(Paper.Badge(Tr("BASE_ROLE_" + b.Role.ToUpperInvariant()), roleCol));
            top.AddChild(Paper.Badge(state, !Round25.Ready(sim, b) ? Paper.Dim : b.DamagedUntil >= sim.Day ? Paper.Bad : Paper.Good));
            top.AddChild(Paper.Badge(string.Format(Tr("BASE_BADGE_NET"), net), net >= 0 ? Paper.Good : Paper.Bad));
            top.AddChild(Paper.Badge(string.Format(Tr("BASE_BADGE_DEF"), Round25.Defense(sim, b)), Paper.Dim));
            top.AddChild(Paper.Badge(string.Format(Tr("BASE_BADGE_LINK"), (Round25.LinkFactor(sim, b) - 1) * 100), Paper.Info));
            if (b.Governor) top.AddChild(Paper.Badge(Tr("BASE_BADGE_GOV"), new Color(0.55f, 0.45f, 0.8f)));
            card.AddChild(top);
            var chips = new HFlowContainer();
            chips.AddThemeConstantOverride("h_separation", 6);
            chips.AddChild(new Label { Text = Tr("BASE_MODULES_LABEL"), Modulate = new Color(1, 1, 1, 0.65f) });
            if (b.Modules.Count == 0) chips.AddChild(new Label { Text = "-", Modulate = new Color(1, 1, 1, 0.5f) });
            foreach (var mid in b.Modules) chips.AddChild(Paper.Badge(Tr("MODULE_" + mid.ToUpperInvariant()), new Color(0.42f, 0.36f, 0.3f)));
            card.AddChild(chips);
            var mrow = new HBoxContainer();
            var add = new MenuButton { Text = string.Format(Tr("BASE_ADD_MODULE"), b.Modules.Count, Round25.MaxModules), Disabled = b.Modules.Count >= Round25.MaxModules, Flat = false };
            var pop = add.GetPopup();
            for (int i = 0; i < Round25.Modules.Length; i++)
            {
                var m = Round25.Modules[i];
                pop.AddItem(string.Format(Tr("MODULE_ITEM"), Tr("MODULE_" + m.Id.ToUpperInvariant()), Round25.ModuleCost(b, m)), i);
                pop.SetItemTooltip(i, Tr("MODULE_" + m.Id.ToUpperInvariant() + "_TIP"));
            }
            int id = b.Id;
            pop.IdPressed += i => Do(() => Round25.AddModule(sim, id, Round25.Modules[(int)i].Id));
            mrow.AddChild(add);
            var gov = Btn(b.Governor ? Tr("BASE_GOVERNOR_HIRED") : string.Format(Tr("BASE_GOVERNOR"), Round25.GovernorCost), () => Do(() => Round25.HireGovernor(sim, id)), !b.Governor);
            gov.TooltipText = Tr("BASE_GOVERNOR_TIP");
            mrow.AddChild(gov);
            card.AddChild(mrow);
        }
    }

    private void Colonies(Simulation sim)
    {
        var p = sim.PlayerShip;
        _box.AddChild(Head(Tr("COLONY_HEAD")));
        _box.AddChild(Text(string.Format(Tr("COLONY_INFO"), Round25.ColonyCost, Round25.ColonyFood, Round25.ColonyWater)));
        var why = p is null ? TradeResult.NoMarket : Round25.CanColonize(sim, p);
        var b = Btn(Tr("COLONY_FOUND"), () => Do(() => Round25.Colonize(sim, p!)), why == TradeResult.Ok);
        b.TooltipText = Tr("COLONY_FOUND_TIP");
        _box.AddChild(b);
        if (why != TradeResult.Ok) _box.AddChild(Warn(Tr("COLONY_WHY_" + why.ToString().ToUpperInvariant())));
        _box.AddChild(Head(string.Format(Tr("COLONY_LIST_HEAD"), sim.Mech.Colonies.Count)));
        if (sim.Mech.Colonies.Count == 0) _box.AddChild(Text(Tr("COLONY_NONE")));
        for (int i = 0; i < sim.Mech.Colonies.Count; i++)
        {
            var c = sim.Mech.Colonies[i];
            var d = Round25.ColonyDaily(sim, c);
            _box.AddChild(Bar(c.Pop / Round25.PopCap.GetValueOrDefault(c.Type, 3), string.Format(Tr("COLONY_LINE"), sim.Galaxy[c.System].Name, c.Planet + 1,
                Tr("CODEX_PLANET_" + c.Type.ToUpperInvariant()), c.Pop, Round25.PopCap.GetValueOrDefault(c.Type, 3), d.Credits, d.Research)));
            if (c.Problem != "")
            {
                int idx = i;
                var row = new HBoxContainer();
                row.AddChild(Warn(Tr("COLONY_PROBLEM_" + c.Problem.ToUpperInvariant())));
                if (Round25.FixCost(c) > 0) row.AddChild(Btn(string.Format(Tr("COLONY_FIX"), Round25.FixCost(c)), () => Do(() => Round25.FixProblem(sim, idx)), true));
                _box.AddChild(row);
            }
        }
    }

    private void Republic(Simulation sim)
    {
        if (sim.Mech.OwnRepublic is { } name)
        {
            _box.AddChild(Head(string.Format(Tr("REPUBLIC_OWN"), name)));
            _box.AddChild(Text(string.Format(Tr("REPUBLIC_POLICY"), Tr("POLICY_" + sim.Mech.Policy.ToUpperInvariant()))));
            var row = new HBoxContainer();
            foreach (var pol in Round25.Policies)
            {
                var b = Btn(Tr("POLICY_" + pol.ToUpperInvariant()), () => Do(() => Round25.SetPolicy(sim, pol)), pol != sim.Mech.Policy);
                b.TooltipText = string.Format(Tr("POLICY_" + pol.ToUpperInvariant() + "_TIP")) + "\n" + string.Format(Tr("POLICY_CHANGE_TIP"), Round25.PolicyChangeCost, Round25.PolicyDays);
                row.AddChild(b);
            }
            _box.AddChild(row);
            bool ready = sim.Mech.SupportReadyDay <= sim.Day;
            var sup = Btn(ready ? Tr("REPUBLIC_SUPPORT") : string.Format(Tr("REPUBLIC_SUPPORT_WAIT"), sim.Mech.SupportReadyDay - sim.Day), () => Do(() => Round25.CallSupport(sim)), ready);
            sup.TooltipText = string.Format(Tr("REPUBLIC_SUPPORT_TIP"), Round25.SupportShips, Round25.SupportCooldown(sim));
            _box.AddChild(sup);
            return;
        }
        _box.AddChild(Head(Tr("REPUBLIC_FOUND_HEAD")));
        _box.AddChild(Text(Tr("REPUBLIC_FOUND_INFO")));
        var n = Round25.FoundNeeds(sim);
        _box.AddChild(Need(n.Bases, string.Format(Tr("REPUBLIC_NEED_BASES"), sim.Mech.Bases.Count(b => Round25.Ready(sim, b)), Round25.FoundBases)));
        _box.AddChild(Need(n.Colonies, string.Format(Tr("REPUBLIC_NEED_COLONIES"), sim.Mech.Colonies.Count, Round25.FoundColonies)));
        _box.AddChild(Need(n.Credits, string.Format(Tr("REPUBLIC_NEED_CREDITS"), sim.Credits, Round25.FoundCredits)));
        float best = Round25.RepublicIds(sim).Select(r => Reputation.Get(sim, r)).DefaultIfEmpty(0).Max();
        _box.AddChild(Need(n.Rep, string.Format(Tr("REPUBLIC_NEED_REP"), best, Round25.FoundRep)));
        var row2 = new HBoxContainer();
        var edit = new LineEdit { Text = _name, PlaceholderText = Tr("REPUBLIC_NAME_HINT"), CustomMinimumSize = new Vector2(260, 0), MaxLength = 32 };
        edit.TextChanged += t => _name = t;
        row2.AddChild(edit);
        var opt = new OptionButton();
        for (int i = 0; i < Round25.Policies.Length; i++) opt.AddItem(Tr("POLICY_" + Round25.Policies[i].ToUpperInvariant()), i);
        opt.Selected = Math.Max(0, Array.IndexOf(Round25.Policies, _policy));
        opt.ItemSelected += i => _policy = Round25.Policies[(int)i];
        row2.AddChild(opt);
        var found = Btn(string.Format(Tr("REPUBLIC_FOUND"), Round25.FoundCost), () => Do(() => Round25.Found(sim, _name, _policy), "ui_confirm"), Round25.CanFound(sim));
        found.TooltipText = Tr("REPUBLIC_FOUND_TIP");
        row2.AddChild(found);
        _box.AddChild(row2);
    }

    private void Diplomacy(Simulation sim)
    {
        _box.AddChild(Text(string.Format(Tr("DIPLO_INFO"), Round25.AllyRep, Round25.BreakRep, Round25.AllyCost)));
        foreach (var f in sim.Galaxy.Def.Factions.Where(f => f.Kind == Uzay.Sim.Data.FactionKind.Republic))
        {
            float rep = Reputation.Get(sim, f.Id);
            bool ally = sim.Mech.Allies.Contains(f.Id);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            var portrait = new PortraitView { CustomMinimumSize = new Vector2(84, 96),
                Officer = new Officer(Tr("FACTION_" + f.Id.ToUpperInvariant()), OfficerRole.Commander, ally ? 3 : 1, Math.Abs(f.Id.GetHashCode() % 97), f.ArtStyle == "orun" ? "orun" : "human") };
            row.AddChild(portrait);
            var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            var title = Head(Tr("FACTION_" + f.Id.ToUpperInvariant()) + (ally ? "  ◈ " + Tr("DIPLO_ALLY") : ""));
            title.Modulate = new Color(f.Color);
            col.AddChild(title);
            col.AddChild(Text(string.Format(Tr("DIPLO_REP"), rep, Tr("DIPLO_STANCE_" + Stance(rep, ally)))));
            col.AddChild(new Label { Text = "“" + Tr("DIPLO_LINE_" + Stance(rep, ally)) + "”", AutowrapMode = TextServer.AutowrapMode.WordSmart });
            var act = new HBoxContainer();
            if (!ally)
            {
                var b = Btn(string.Format(Tr("DIPLO_PROPOSE"), Round25.AllyCost), () => Do(() => Round25.Ally(sim, f.Id)), rep >= Round25.AllyRep);
                b.TooltipText = Tr("DIPLO_PROPOSE_TIP");
                act.AddChild(b);
            }
            else act.AddChild(Btn(Tr("DIPLO_BREAK"), () => { Round25.BreakAlliance(sim, f.Id); Refresh(); }, true));
            col.AddChild(act);
            row.AddChild(col);
            _box.AddChild(row);
        }
    }

    /// <summary>Tasarım siparişleri ve lisanslar (Cosmoteer C6).</summary>
    private void Orders(Simulation sim)
    {
        _box.AddChild(Text(string.Format(Tr("ORDERS_INFO"), DesignOrders.MinEra, DesignOrders.PerLicenseCap, DesignOrders.DailyCap, DesignOrders.MaxLicenses, DesignOrders.LicenseDays)));
        var o = DesignOrders.Offer(sim);
        bool docked = sim.PlayerShip is { } pp && sim.DockedStation(pp) is not null;
        if (o is null)
            _box.AddChild(Warn(Tr(Research.Era(sim) < DesignOrders.MinEra ? "ORDERS_LOCKED" : "ORDERS_NONE")));
        else
        {
            _box.AddChild(Head(string.Format(Tr("ORDER_HEAD"), Tr("FACTION_" + o.Faction.ToUpperInvariant()), Tr("AUTO_ROLE_" + (o.Role == "interceptor" ? "GUNSHIP" : o.Role.ToUpperInvariant())), o.Reward)));
            _box.AddChild(Text(string.Format(Tr("ORDER_SPEC"), o.MinDps, o.MinAccel, o.MinHp, o.MaxPrice)));
            if (!docked) _box.AddChild(Warn(Tr("ORDERS_DOCK")));
            foreach (var d in Candidates(sim))
            {
                var miss = DesignOrders.Misses(o, d);
                var row = new HBoxContainer();
                var name = d.Blueprint.NameKey.Length > 0 ? Tr(d.Blueprint.NameKey) : d.Blueprint.Id;
                row.AddChild(new Label { Text = string.Format(Tr("ORDER_CANDIDATE"), name, d.Stats.Dps, DesignOrders.Accel(d), d.Stats.Hp, Fleet.Price(d)), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
                var b = Btn(miss.Count == 0 ? string.Format(Tr("ORDER_DELIVER"), DesignOrders.Royalty(d)) : string.Join(", ", miss.Select(k => Tr(k))), () => Do(() => DesignOrders.Deliver(sim, d)), miss.Count == 0 && docked);
                row.AddChild(b);
                _box.AddChild(row);
            }
        }
        _box.AddChild(Head(string.Format(Tr("LICENSES_HEAD"), DesignOrders.DailyRoyalty(sim))));
        if (sim.Mech.Licenses.Count == 0) _box.AddChild(Text(Tr("LICENSES_NONE")));
        foreach (var l in sim.Mech.Licenses)
            _box.AddChild(Text(string.Format(Tr("LICENSE_LINE"), l.Design, Tr("FACTION_" + l.Faction.ToUpperInvariant()), MathF.Min(DesignOrders.PerLicenseCap, l.PerDay), Math.Max(0, l.UntilDay - sim.Day))));
    }

    /// <summary>Teslim edilebilecek tasarımlar: oyuncunun kayıtlı şablonları + uçtuğu gemi.</summary>
    private static List<Uzay.Sim.Ships.ShipDesign> Candidates(Simulation sim)
    {
        var list = new List<Uzay.Sim.Ships.ShipDesign>();
        if (sim.PlayerShip is { } p) list.Add(p.Design);
        var data = Session.Data;
        if (data is null || !DirAccess.DirExistsAbsolute(GameData.UserBlueprintDir)) return list;
        foreach (var f in DirAccess.GetFilesAt(GameData.UserBlueprintDir).Where(f => f.EndsWith(".json")))
        {
            try
            {
                using var fa = FileAccess.Open($"{GameData.UserBlueprintDir}/{f}", FileAccess.ModeFlags.Read);
                var bp = Uzay.Sim.Data.GameCatalog.Parse<Uzay.Sim.Data.Blueprint>(fa.GetAsText(), f);
                if (list.Any(x => x.Blueprint.Id == bp.Id)) continue;
                var r = Uzay.Sim.Ships.ShipBuilder.Build(bp, data.Catalog, data.Build);
                if (r.Design is not null && r.IsValid) list.Add(r.Design);
            }
            catch (Exception) { }
        }
        return list.Take(12).ToList();
    }

    public static string Stance(float rep, bool ally) => ally ? "ALLY" : rep < 0 ? "HOSTILE" : rep < 30 ? "NEUTRAL" : rep < Round25.AllyRep ? "FRIENDLY" : "TRUSTED";

    private static Control Head(string t) => Paper.Head(t);

    private static Label Text(string t) => new() { Text = t, AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) };
    private static Label Warn(string t) { var l = new Label { Text = t, AutowrapMode = TextServer.AutowrapMode.WordSmart }; l.AddThemeColorOverride("font_color", UiTheme.Warn); return l; }
    private static Label Need(bool ok, string t) => new() { Text = (ok ? "◈ " : "◇ ") + t, Modulate = ok ? new Color(0.55f, 0.9f, 0.55f) : new Color(1, 1, 1, 0.7f) };

    private static Control Bar(float frac, string label)
    {
        var bar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = Mathf.Clamp(frac, 0, 1), ShowPercentage = false, CustomMinimumSize = new Vector2(0, 22) };
        bar.AddChild(new Label { Text = label, AnchorRight = 1, AnchorBottom = 1, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        return bar;
    }

    private static Button Btn(string text, Action press, bool enabled)
    {
        var b = new Button { Text = text, Disabled = !enabled };
        b.Pressed += press;
        return b;
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        // isim yazarken tazeleme odağı bozmasın
        if (_tab == "republic" && GetViewport().GuiGetFocusOwner() is LineEdit) return;
        _t += delta;
        if (_t > 1) { _t = 0; Refresh(); }
    }
}
