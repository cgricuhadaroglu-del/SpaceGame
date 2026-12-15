using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// İstasyon paneli (dilim adım 6): mal al/sat, parça al/sat, atölyeye geçiş.
/// Kurallar Uzay.Sim.World.Economy içinde; burası yalnız düğmeler ve tablo.
/// Varsayım: panel açıkken oyun duraklar (dilimde istasyon içi güvenli kabul edildi).
/// </summary>
public partial class TradePanel : CanvasLayer
{
    private Simulation _sim = null!;
    private GameCatalog _catalog = null!;
    private Station? _station;

    private PanelContainer _panel = null!;
    private Label _title = null!;
    private Label _summary = null!;
    private GridContainer _goods = null!, _prices = null!;
    private GridContainer _parts = null!;
    private VBoxContainer _contracts = null!;
    private VBoxContainer _services = null!;
    private HFlowContainer _supply = null!;
    private VBoxContainer _yard = null!;
    private TabContainer _tabs = null!;

    public void ShowTab(int i) => _tabs.CurrentTab = i;
    private Label _status = null!;

    public event Action? WorkshopRequested;
    public event Action? Closed;

    public bool IsOpen => _panel.Visible;
    public Station? Station => _station;

    public override void _Ready()
    {
        Layer = 20;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 0.5f, AnchorBottom = 0.5f,
            OffsetLeft = -500, OffsetRight = 500, OffsetTop = -270, OffsetBottom = 270,
            Visible = false,
        };
        Paper.Apply(_panel);
        Paper.Modal(_panel, 1260, 820, dim: true); // 14.12: ekrana sığar, ortada, arkası kararır
        AddChild(_panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(box);
        // 14.12: başlık satırı = istasyon adı + atölye kısayolu + kapat; özet soluk alt satır
        var head = Paper.Header("", Close, Keybinds.Label("trade"), out _title, out var tools);
        var ws = Paper.Button(Tr("TRADE_WORKSHOP"), () => WorkshopRequested?.Invoke(), false);
        tools.AddChild(ws);
        box.AddChild(head);
        _summary = new Label();
        _summary.AddThemeColorOverride("font_color", UiTheme.TextDim);
        box.AddChild(_summary);

        // 15.12 hızlı ikmal şeridi: mermi, füze, yakıt ve onarım her sekmede görünür (kullanıcı ikmali bulamadı)
        _supply = new HFlowContainer();
        _supply.AddThemeConstantOverride("h_separation", 10);
        _supply.AddThemeConstantOverride("v_separation", 6);
        box.AddChild(_supply);
        var tabs = _tabs = new TabContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        box.AddChild(tabs);
        _goods = new GridContainer { Columns = 10, Name = Tr("TRADE_TAB_GOODS") };
        _goods.AddThemeConstantOverride("h_separation", 14);
        tabs.AddChild(Scroll(_goods, Tr("TRADE_TAB_GOODS")));
        _parts = new GridContainer { Columns = 6 };
        _parts.AddThemeConstantOverride("h_separation", 14);
        tabs.AddChild(Scroll(_parts, Tr("TRADE_TAB_PARTS")));
        _contracts = new VBoxContainer();
        _contracts.AddThemeConstantOverride("separation", 6);
        tabs.AddChild(Scroll(_contracts, Tr("TRADE_TAB_CONTRACTS")));
        _services = new VBoxContainer();
        _services.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(Scroll(_services, Tr("TRADE_TAB_SERVICES")));
        _yard = new VBoxContainer();
        _yard.AddThemeConstantOverride("separation", 6);
        tabs.AddChild(Scroll(_yard, Tr("TRADE_TAB_SHIPYARD")));
        _prices = new GridContainer { Columns = 5 };
        _prices.AddThemeConstantOverride("h_separation", 18);
        tabs.AddChild(Scroll(_prices, Tr("TRADE_TAB_PRICES")));

        _status = new Label(); _status.AddThemeColorOverride("font_color", UiTheme.Bad);
        box.AddChild(_status);

    }

    private static ScrollContainer Scroll(Control content, string name)
    {
        var s = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        content.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(content);
        return s;
    }

    public void Open(Simulation sim, GameCatalog catalog, Station st)
    {
        _sim = sim;
        _catalog = catalog;
        _station = st;
        _status.Text = "";
        _panel.Visible = true;
        UiFx.In(_panel);
        Refresh();
    }

    public void Close()
    {
        if (!_panel.Visible) return;
        _panel.Visible = false;
        _station = null;
        Closed?.Invoke();
    }

    private Ship? Player => _sim.PlayerShip;

    /// <summary>Hızlı ikmal şeridi: durum + tek tık düğmeler. Enerji satın alınmaz; bunu da burada söyler.</summary>
    private void RefreshSupply(Ship ship)
    {
        foreach (var c in _supply.GetChildren()) c.QueueFree();
        var title = new Label { Text = Tr("SUPPLY_TITLE") };
        title.AddThemeColorOverride("font_color", UiTheme.Accent);
        _supply.AddChild(title);
        float ammo = Resupply.Cost(ship), mis = Resupply.MissileCost(_sim);
        int misMax = Missiles.Max(_sim, ship);
        string state = ship.AmmoMax > 0 ? string.Format(Tr("SUPPLY_AMMO"), ship.Ammo, ship.AmmoMax) : Tr("SUPPLY_AMMO_NONE");
        if (misMax > 0) state += "   " + string.Format(Tr("SUPPLY_MISSILE"), ship.Missiles, misMax);
        state += "   " + string.Format(Tr("SUPPLY_FUEL"), ship.CargoOf(Fuel.Good));
        _supply.AddChild(new Label { Text = state });
        var arm = Small(ammo + mis > 0 ? string.Format(Tr("SUPPLY_ARM_DO"), ammo + mis) : Tr("SUPPLY_ARM_FULL"), () => Do((s, st) => Resupply.Arm(_sim, s, st)), ammo + mis > 0);
        if (ammo + mis > 0) ButtonStyle.Primary(arm);
        if (ship.AmmoMax > 0 || misMax > 0) _supply.AddChild(arm); else arm.QueueFree();
        _supply.AddChild(Small(string.Format(Tr("SUPPLY_FUEL_DO"), Resupply.FuelPrice(_sim, _station!)), () => Do((s, st) => Resupply.BuyFuel(_sim, s, st)), ship.CargoFree >= 1));
        float rep = Repair.Cost(_sim, ship);
        _supply.AddChild(Small(rep > 0 ? string.Format(Tr("SUPPLY_REPAIR_DO"), rep) : Tr("SUPPLY_REPAIR_FULL"), () => Do((s, st) => Repair.Apply(_sim, s, st)), rep > 0));
        var note = new Label { Text = Tr("SUPPLY_ENERGY_NOTE") };
        note.AddThemeColorOverride("font_color", UiTheme.TextDim);
        _supply.AddChild(note);
    }

    private void Do(Func<Ship, Station, TradeResult> action)
    {
        if (Player is not { } ship || _station is null) return;
        var r = action(ship, _station);
        _status.Text = r == TradeResult.Ok ? "" : Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant());
        Refresh();
    }

    /// <summary>Hepsini sat: kazılan maden ondalıklı gelir; tam birimler satılır, küsurat ambarda kalır.</summary>
    public void SellAll()
    {
        if (Player is not { } ship || _station is null) return;
        foreach (var (good, amount) in ship.Cargo.ToList())
            if ((int)MathF.Floor(amount + 0.001f) is int n && n > 0 && _station.Entry(good) is not null)
                Economy.Sell(_sim, ship, _station, good, n);
        Refresh();
    }

    public void Refresh()
    {
        if (_station is null || Player is not { } ship) return;
        // 14.12: başlıkta yalnız istasyon adı; seviye bilgisi soluk alt satırda kredi ve kargoyla
        _title.Text = WorldDecor.StationName(_station);
        string level = StationGrowth.ToNext(_sim, _station) > 0
            ? string.Format(Tr("STATION_LEVEL_NEXT"), _station.Level, StationGrowth.MaxLevel, StationGrowth.ToNext(_sim, _station))
            : string.Format(Tr("STATION_LEVEL_MAX"), _station.Level, StationGrowth.MaxLevel);
        _summary.Text =
            $"{Tr("HUD_CREDITS")}: {_sim.Credits:0} ¢     {Tr("STAT_CARGO")}: {ship.CargoUsed:0.#} / {ship.CargoCapacity:0}     {level.TrimStart(' ', '·')}";

        RefreshSupply(ship);
        foreach (var c in _goods.GetChildren()) c.QueueFree();
        foreach (var h in new[] { "TRADE_GOOD", "TRADE_IN_HOLD", "TRADE_STOCK", "TRADE_BUY_PRICE", "TRADE_SELL_PRICE", "TRADE_BEST_KNOWN", "", "", "", "" })
            _goods.AddChild(Header(h == "" ? "" : Tr(h)));

        var goods = _station.Market.Select(m => m.Good)
            .Concat(ship.Cargo.Where(kv => kv.Value > 0.001f).Select(kv => kv.Key))
            .Distinct();
        foreach (var g in goods)
        {
            var m = _station.Entry(g);
            string good = g;
            var row = new HBoxContainer();
            if (ShipArt.Icon("goods_" + g) is { } icon)
                row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(28, 28), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            var name = new Label { Text = Tr("GOOD_" + g.ToUpperInvariant()) };
            var gc = Color.FromString(_sim.Good(g).Color, Paper.Ink);
            name.AddThemeColorOverride("font_color", UiTheme.PaperLook ? gc.Darkened(0.5f) : gc.Lightened(0.35f));
            row.AddChild(name);
            _goods.AddChild(row);
            _goods.AddChild(new Label { Text = $"{ship.CargoOf(g):0.#}" });
            _goods.AddChild(new Label { Text = m is null ? "—" : $"{m.Stock:0}" });
            _goods.AddChild(new Label { Text = m is null ? "—" : $"{Economy.BuyPrice(_sim, _station, g):0.0}" });
            // satış fiyatı + son günlerin eğilim grafiği (Q276-277, 14.12)
            var sellCell = new HBoxContainer();
            sellCell.AddChild(new Label { Text = m is null ? Tr("TRADE_NOT_WANTED") : $"{Economy.SellPrice(_sim, _station, g):0.0}" });
            var trend = PriceTrend.Of(_sim, _station.Id, g);
            if (m is not null && trend.Count >= 2)
            {
                float ch = PriceTrend.Change(trend);
                sellCell.AddChild(new Sparkline
                {
                    Values = trend.ToArray(), CustomMinimumSize = new Vector2(46, 20), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                    LineColor = ch > 0.05f ? UiTheme.Good : ch < -0.05f ? UiTheme.Bad : Paper.Ink,
                    TooltipText = string.Format(Tr(ch > 0.05f ? "TRADE_TREND_UP" : ch < -0.05f ? "TRADE_TREND_DOWN" : "TRADE_TREND_FLAT"), trend.Count, trend.Min(), trend.Max(), ch * 100),
                    MouseFilter = Control.MouseFilterEnum.Stop,
                });
            }
            _goods.AddChild(sellCell);
            // bilinen en iyi satış yeri (görev 52): buradan iyiyse yeşil
            var best = PriceBook.BestSell(_sim, g, _station.Id);
            float here = m is null ? 0 : Economy.SellPrice(_sim, _station, g);
            var bl = new Label { Text = best is null ? "—" : $"{best.Sell:0} @ {_sim.Galaxy[best.System].Name}", TooltipText = best is null ? "" : string.Format(Tr("PRICES_AGE"), PriceBook.AgeMinutes(_sim, best)) };
            if (best is not null && best.Sell > here * 1.1f) bl.AddThemeColorOverride("font_color", UiTheme.Good);
            _goods.AddChild(bl);
            _goods.AddChild(Small("+1", () => Do((s, st) => Economy.Buy(_sim, s, st, good, 1)), m is not null));
            _goods.AddChild(Small("+10", () => Do((s, st) => Economy.Buy(_sim, s, st, good, 10)), m is not null));
            _goods.AddChild(Small("−1", () => Do((s, st) => Economy.Sell(_sim, s, st, good, 1)), m is not null));
            _goods.AddChild(Small(Tr("TRADE_SELL_ALL"), () => Do((s, st) =>
                Economy.Sell(_sim, s, st, good, (int)MathF.Floor(s.CargoOf(good) + 0.001f))), m is not null));
        }

        BuildPrices();

        foreach (var c in _parts.GetChildren()) c.QueueFree();
        foreach (var h in new[] { "TRADE_PART", "TRADE_OWNED", "TRADE_BUY_PRICE", "TRADE_SELL_PRICE", "", "" })
            _parts.AddChild(Header(h == "" ? "" : Tr(h)));
        var partIds = _station.Def.SellsParts
            .Concat(_sim.Inventory.Where(kv => kv.Value > 0).Select(kv => kv.Key))
            .Distinct()
            .Where(_catalog.Parts.ContainsKey);
        foreach (var id in partIds)
        {
            var def = _catalog.Parts[id];
            bool sold = _station.Def.SellsParts.Contains(id);
            // kademe rozeti + kilit (kullanıcı 13.12: her şey teknolojiyle açılır)
            bool locked = Research.PartLocked(_sim, id) && !(def.Tags.Contains("orun") && Reputation.Get(_sim, "orun") >= Reputation.OrunPartTrust);
            var nameLbl = new Label { Text = $"{ResearchPanel.TierBadge(def.Tier)}  {PartNames.Name(id)}" + (locked ? "  " + Tr("TIER_LOCKED_MARK") : ""), MouseFilter = Control.MouseFilterEnum.Pass,
                TooltipText = Tr("PART_DESC_" + id.ToUpperInvariant()) + Compare(def, ship) + (locked && Research.UnlockerOf(id) is { } ut ? "\n" + string.Format(Tr("TIER_NEEDS_TECH"), Tr("TECH_" + ut.Id.ToUpperInvariant()), ut.Era) : "") };
            nameLbl.AddThemeColorOverride("font_color", locked ? UiTheme.TextFaint : ResearchPanel.TierText(def.Tier));
            _parts.AddChild(nameLbl);
            _parts.AddChild(new Label { Text = $"{_sim.Inventory.GetValueOrDefault(id)}" });
            _parts.AddChild(new Label { Text = sold ? $"{def.Price:0}" : "—" });
            _parts.AddChild(new Label { Text = $"{def.Price * _sim.Economy.PartResale:0}" });
            _parts.AddChild(Small(Tr("TRADE_BUY"), () => Do((s, st) => Economy.BuyPart(_sim, s, st, def)), sold));
            _parts.AddChild(Small(Tr("TRADE_SELL"), () => Do((s, st) => Economy.SellPart(_sim, s, st, def)),
                _sim.Inventory.GetValueOrDefault(id) > 0));
        }
        RefitRows();
        RefreshContracts(ship);
        RefreshServices(ship);
        RefreshYard(ship);
    }

    /// <summary>Parça dönüşümü (C7): ambardaki parçayı varyanta çevir; kilitliler gerekçesiyle soluk.</summary>
    private void RefitRows()
    {
        if (_station is null || !PartRefit.Service(_station)) return;
        var opts = PartRefit.Options(_sim, _catalog).OrderBy(o => o.Locked).ThenBy(o => o.Cost).Take(12).ToList();
        if (opts.Count == 0) return;
        _parts.AddChild(Header(Tr("REFIT_TITLE")));
        for (int k = 0; k < 5; k++) _parts.AddChild(Header(""));
        foreach (var o in opts)
        {
            string vr = Variants.VariantOf(o.Variant.Id)!;
            var lbl = new Label { Text = "  " + PartNames.Name(o.Variant.Id), MouseFilter = Control.MouseFilterEnum.Pass,
                TooltipText = Tr("VARIANT_DESC_" + vr.ToUpperInvariant()) + (o.Locked && Variants.Defs[vr].Tech is { } vt
                    ? "\n" + string.Format(Tr("TIER_NEEDS_TECH"), Tr("TECH_" + vt.ToUpperInvariant()), Research.Techs.First(t => t.Id == vt).Era) : "") };
            if (o.Locked) lbl.AddThemeColorOverride("font_color", UiTheme.TextFaint);
            _parts.AddChild(lbl);
            _parts.AddChild(new Label { Text = $"{_sim.Inventory.GetValueOrDefault(o.Variant.Id)}" });
            _parts.AddChild(new Label { Text = $"{o.Cost:0}" });
            _parts.AddChild(new Label { Text = "" });
            var b = o.Base; string vid = vr;
            _parts.AddChild(Small(Tr("REFIT_DO"), () => Do((s, st) => PartRefit.Convert(_sim, s, st, _catalog, b.Id, vid)), !o.Locked));
            _parts.AddChild(new Label { Text = o.Locked ? Tr("TIER_LOCKED_MARK") : "" });
        }
    }

    private void DoContract(Func<ContractResult> action)
    {
        var r = action();
        _status.Text = r == ContractResult.Ok ? "" : Tr("CONTRACT_ERR_" + r.ToString().ToUpperInvariant());
        Refresh();
    }

    private string StationLabel(int system, string stationId)
    {
        var sys = _sim.Galaxy[system];
        var st = sys.Stations.FirstOrDefault(x => x.Id == stationId);
        return $"{(st is null ? stationId : WorldDecor.StationName(st))} ({sys.Name})";
    }

    /// <summary>Sözleşme simgesi: türe göre (14.12 yeni türler dahil).</summary>
    private static string ContractIcon(Contract c) => c.Kind switch
    {
        Contracts.Survey or Contracts.Chart => "ui_map",
        Contracts.Bounty or Contracts.Escort or Contracts.Raid => "ui_danger",
        Contracts.SignalJob => "ui_scan",
        Contracts.Salvage => "ui_cargo",
        _ => "goods_" + c.Good,
    };

    private string ContractLine(Contract c) => c.IsField
        ? string.Format(Tr("CONTRACT_" + c.Kind.ToUpperInvariant() + "_LINE"), c.Kills, _sim.Galaxy[c.ToSystem].Name, c.Jumps, c.Reward, c.Progress)
          + (Contracts.GroupOf(c.Kind) == SystemTraits.Group(SystemTraits.Of(_sim.Galaxy, _sim.Galaxy[c.ToSystem]).Id)
              ? "  " + string.Format(Tr("CONTRACT_LOCAL"), Tr("SYSTRAIT_" + SystemTraits.Of(_sim.Galaxy, _sim.Galaxy[c.ToSystem]).Id.ToUpperInvariant())) : "")
        : c.IsSupply
        ? string.Format(Tr("CONTRACT_SUPPLY_LINE"), c.Amount, Tr("GOOD_" + c.Good.ToUpperInvariant()), c.Reward, (int)MathF.Min(c.Amount, _sim.PlayerShip?.CargoOf(c.Good) ?? 0))
        : c.IsEscort
        ? string.Format(Tr("CONTRACT_ESCORT_LINE"), _sim.FindStation(c.ToStation) is { } ets ? WorldDecor.StationName(ets) : "?", c.Kills, c.Reward)
        : c.IsSurvey
        ? string.Format(Tr("CONTRACT_SURVEY_LINE"), c.Kills, _sim.Galaxy[c.ToSystem].Name, c.Jumps, c.Reward, c.Progress)
        : c.IsBounty
        ? string.Format(Tr("CONTRACT_BOUNTY_LINE"), c.Kills, _sim.Galaxy[c.ToSystem].Name, c.Jumps, c.Reward, c.Progress)
        : string.Format(Tr("CONTRACT_LINE"),
        c.Amount, Tr("GOOD_" + c.Good.ToUpperInvariant()), StationLabel(c.ToSystem, c.ToStation), c.Jumps, c.Deposit, c.Reward)
        + (c.BonusDay < 0 ? "  " + string.Format(Tr("CONTRACT_RUSH_OFFER"), Calendar.RushDays(c), Calendar.RushShare * 100)
           : Calendar.InRush(_sim, c) ? "  " + string.Format(Tr("CONTRACT_RUSH_ACTIVE"), Calendar.DayOfYear(c.BonusDay), Calendar.RushBonus(_sim, c))
           : "  " + Tr("CONTRACT_RUSH_LATE"));

    private void RefreshContracts(Ship ship)
    {
        foreach (var c in _contracts.GetChildren()) c.QueueFree();
        _contracts.AddChild(Header(Tr("CONTRACT_OFFERS")));
        var offers = Contracts.Offers(_sim, _station!);
        if (offers.Count == 0) _contracts.AddChild(new Label { Text = "—" });
        foreach (var c in offers.ToList())
        {
            var row = new HBoxContainer();
            if ((ShipArt.Icon(ContractIcon(c)) ?? ShipArt.Icon("ui_map")) is { } icon)
                row.AddChild(new TextureRect { Texture = icon, CustomMinimumSize = new Vector2(28, 28), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            row.AddChild(new Label { Text = ContractLine(c), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            var cc = c;
            row.AddChild(Small(Tr("CONTRACT_ACCEPT"), () => DoContract(() => Contracts.Accept(_sim, ship, _station!, cc)), true));
            _contracts.AddChild(row);
        }
        _contracts.AddChild(new HSeparator());
        _contracts.AddChild(Header(string.Format(Tr("CONTRACT_ACTIVE"), _sim.Contracts.Count, Contracts.ActiveLimit(_sim))));
        if (_sim.Contracts.Count == 0) _contracts.AddChild(new Label { Text = "—" });
        foreach (var c in _sim.Contracts.ToList())
        {
            var row = new HBoxContainer();
            if ((ShipArt.Icon(ContractIcon(c)) ?? ShipArt.Icon("ui_map")) is { } aicon)
                row.AddChild(new TextureRect { Texture = aicon, CustomMinimumSize = new Vector2(28, 28), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            row.AddChild(new Label { Text = ContractLine(c), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            var cc = c;
            row.AddChild(Small(Tr(c.IsTask ? "CONTRACT_CLAIM" : "CONTRACT_DELIVER"), () => DoContract(() => Contracts.Deliver(_sim, ship, cc)), Contracts.CanDeliver(_sim, ship, c)));
            row.AddChild(Small(Tr("CONTRACT_ABANDON"), () => { Contracts.Abandon(_sim, cc); Refresh(); }, true));
            _contracts.AddChild(row);
        }
        _contracts.AddChild(new Label { Text = Tr("CONTRACT_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
    }

    private void RefreshServices(Ship ship)
    {
        foreach (var c in _services.GetChildren()) c.QueueFree();
        // aranma önce: istasyon iş yapmıyorsa neden ve çözüm en üstte görünsün
        if (_sim.Wanted.Count > 0)
        {
            _services.AddChild(Header(Tr("SERVICE_LAW")));
            foreach (var f in Reputation.Republics(_sim))
            {
                float w = Law.WantedOf(_sim, f);
                if (w <= 0) continue;
                var wrow = new HBoxContainer();
                var wl = new Label
                {
                    Text = string.Format(Tr(w >= Law.RefuseAt ? "SERVICE_WANTED_HIGH" : "SERVICE_WANTED"), Tr(_sim.Galaxy.Faction(f).NameKey), w, Law.Fine(_sim, f)),
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                };
                wl.AddThemeColorOverride("font_color", UiTheme.Bad);
                wrow.AddChild(wl);
                var ff = f;
                wrow.AddChild(Small(Tr("SERVICE_PAY_FINE"), () => Do((s, st) => Law.PayFine(_sim, s, ff)), Reputation.RepublicOf(_sim, _sim.CurrentSystem) == f));
                _services.AddChild(wrow);
            }
            _services.AddChild(new HSeparator());
        }
        // tarama verisi (karar 364)
        if (_sim.SurveyData > 0)
        {
            _services.AddChild(Header(Tr("SERVICE_SURVEY")));
            var srow = new HBoxContainer();
            srow.AddChild(new Label { Text = string.Format(Tr("SERVICE_SURVEY_STATE"), _sim.SurveyData, _sim.SurveyData * Scanning.DataPrice), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            srow.AddChild(Small(Tr("SERVICE_SURVEY_SELL"), () => Do((s, st) => Scanning.SellData(_sim, s)), true));
            _services.AddChild(srow);
            _services.AddChild(new HSeparator());
        }
        // gezegen verisi (görev 128)
        if (_sim.Mech.PlanetData.Count > 0)
        {
            _services.AddChild(Header(Tr("SERVICE_PLANET_DATA")));
            var prow = new HBoxContainer();
            prow.AddChild(new Label { Text = string.Format(Tr("SERVICE_PLANET_DATA_STATE"), _sim.Mech.PlanetData.Count, Surveys.Value(_sim, _station!),
                Tr(_sim.Galaxy.Faction(_sim.CurrentSystem.Owner).Kind == Uzay.Sim.Data.FactionKind.Republic ? "SERVICE_PLANET_DATA_FULL" : "SERVICE_PLANET_DATA_LOW")), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart });
            prow.AddChild(Small(Tr("SERVICE_SURVEY_SELL"), () => Do((s, st) => Surveys.Sell(_sim, s)), true));
            _services.AddChild(prow);
            _services.AddChild(new HSeparator());
        }
        // onarım
        _services.AddChild(Header(Tr("SERVICE_REPAIR")));
        float cost = Repair.Cost(_sim, ship);
        int lost = ship.PartHp.Count(h => h <= 0);
        _services.AddChild(new Label
        {
            Text = cost <= 0 ? Tr("SERVICE_REPAIR_NONE")
                : string.Format(Tr("SERVICE_REPAIR_STATE"), ship.HullHp, ship.HullMax, lost, cost),
        });
        _services.AddChild(Small(Tr("SERVICE_REPAIR_DO"), () => Do((s, st) => Repair.Apply(_sim, s, st)), cost > 0));
        _services.AddChild(new HSeparator());
        // ikmal (GDD MVP lojistik)
        _services.AddChild(Header(Tr("SERVICE_AMMO")));
        float ammoCost = Resupply.Cost(ship);
        _services.AddChild(new Label
        {
            Text = ship.AmmoMax <= 0 ? Tr("SERVICE_AMMO_NONE")
                : string.Format(Tr("SERVICE_AMMO_STATE"), ship.Ammo, ship.AmmoMax, ammoCost),
        });
        _services.AddChild(Small(Tr("SERVICE_AMMO_DO"), () => Do((s, st) => Resupply.Apply(_sim, s, st)), ammoCost > 0));
        _services.AddChild(new HSeparator());
        // sonda (görev 241)
        _services.AddChild(Header(Tr("SERVICE_PROBE")));
        var probeRow = new HBoxContainer();
        probeRow.AddChild(new Label { Text = string.Format(Tr("SERVICE_PROBE_STATE"), _sim.Mech.Probes, MathF.Round(Probes.Price * Reputation.BuyFactor(_sim))), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        probeRow.AddChild(Small(Tr("SERVICE_PROBE_BUY"), () => Do((s, st) => Probes.Buy(_sim, s)), true));
        _services.AddChild(probeRow);
        _services.AddChild(new HSeparator());
        // mürettebat (GDD MVP: istasyon havuzu, maaş, moral)
        _services.AddChild(Header(Tr("SERVICE_CREW")));
        int need = Crew.Needed(ship) + Fleet.Members(_sim).Sum(m => Crew.Needed(m));
        _services.AddChild(new Label
        {
            Text = string.Format(Tr("SERVICE_CREW_STATE"), _sim.CrewTotal, need, _sim.Morale, _sim.CrewTotal * Crew.Wage, Crew.Pool(_sim, _station!), Crew.HireCost)
                + (_sim.WagesOwed > 0 ? "\n" + string.Format(Tr("SERVICE_CREW_OWED"), _sim.WagesOwed) : ""),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        var crow = new HBoxContainer();
        crow.AddChild(Small(Tr("SERVICE_CREW_HIRE"), () => Do((s, st) => Crew.Hire(_sim, s, st)), Crew.Pool(_sim, _station!) > 0));
        crow.AddChild(Small(Tr("SERVICE_CREW_DISMISS"), () => Do((s, st) => Crew.Dismiss(_sim, s)), _sim.CrewTotal > 0));
        crow.AddChild(Small(Tr("SERVICE_CREW_PAY"), () => Do((s, st) => Crew.PayWages(_sim)), _sim.WagesOwed > 0));
        _services.AddChild(crow);
        _services.AddChild(new Label { Text = Tr("SERVICE_CREW_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        _services.AddChild(new HSeparator());
        AddOfficerSection();
        _services.AddChild(new HSeparator());
        AddDefenseSection();
        AddSpySection();
        // itibar
        _services.AddChild(Header(Tr("SERVICE_REPUTATION")));
        foreach (var f in Reputation.Republics(_sim))
        {
            float rep = Reputation.Get(_sim, f);
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = $"{Tr(_sim.Galaxy.Faction(f).NameKey)}: {rep:0}  ({Tr(Reputation.TierKey(rep))})", CustomMinimumSize = new Vector2(380, 0) });
            var bar = new ProgressBar { MinValue = -100, MaxValue = 100, Value = rep, ShowPercentage = false, CustomMinimumSize = new Vector2(240, 18) };
            bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Color.FromString(_sim.Galaxy.Faction(f).Color, Colors.Gray) });
            row.AddChild(bar);
            _services.AddChild(row);
        }
        // diplomasi ve aranma (karar 410)
        var reps = Reputation.Republics(_sim).ToList();
        for (int i = 0; i < reps.Count; i++)
            for (int j = i + 1; j < reps.Count; j++)
                _services.AddChild(new Label { Text = string.Format(Tr("SERVICE_RELATION"), Tr(_sim.Galaxy.Faction(reps[i]).NameKey), Tr(_sim.Galaxy.Faction(reps[j]).NameKey), Law.Relation(_sim, reps[i], reps[j])) });
        float bf = Reputation.BuyFactor(_sim), sf = Reputation.SellFactor(_sim);
        _services.AddChild(new Label
        {
            Text = Reputation.RepublicOf(_sim, _sim.CurrentSystem) is null ? Tr("SERVICE_REP_NO_EFFECT")
                : string.Format(Tr("SERVICE_REP_EFFECT"), (1 - bf) * 100, (sf - 1) * 100),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        _services.AddChild(new Label { Text = Tr("SERVICE_REP_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        if (_sim.CurrentSystem.RareZone) // Orun güveni (görev 83)
            _services.AddChild(new Label { Text = string.Format(Tr("SERVICE_ORUN_TRUST"), Reputation.Get(_sim, "orun"), Reputation.OrunPartTrust), AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _services.AddChild(new HSeparator());
        AddLiverySection();
    }

    /// <summary>Gemi adı, boya ve amblem (karar 370). Ücretsiz, anında uygulanır.</summary>
    /// <summary>Bulutta görsel kontrol: Hizmetler sekmesini en alta kaydır.</summary>
    public void ScrollServicesBy(int px) => GetTree().CreateTimer(0.3).Timeout += () =>
    {
        if (_services.GetParent() is ScrollContainer sc) sc.ScrollVertical = px;
    };

    public void ScrollServicesToEnd() => GetTree().CreateTimer(0.3).Timeout += () =>
    {
        if (_services.GetParent() is ScrollContainer sc) sc.ScrollVertical = (int)sc.GetVScrollBar().MaxValue;
    };

    /// <summary>Fiyat defteri sekmesi (görev 52): her mal için bilinen en ucuz alış ve en iyi satış yeri, ne kadar eski olduğu.</summary>
    private void BuildPrices()
    {
        foreach (var c in _prices.GetChildren()) c.QueueFree();
        foreach (var h in new[] { "TRADE_GOOD", "PRICES_CHEAPEST", "PRICES_BEST_SELL", "PRICES_MARGIN", "PRICES_SEEN" })
            _prices.AddChild(Header(Tr(h)));
        string Where(PriceQuote q)
        {
            var st = _sim.Galaxy[q.System].Stations.FirstOrDefault(x => x.Id == q.StationId);
            return $"{(st is null ? q.StationId : WorldDecor.StationName(st))} ({_sim.Galaxy[q.System].Name})";
        }
        var goods = PriceBook.Goods(_sim).OrderBy(g => g).ToList();
        if (goods.Count == 0) { _prices.AddChild(new Label { Text = Tr("PRICES_EMPTY") }); return; }
        foreach (var g in goods)
        {
            var lo = PriceBook.BestBuy(_sim, g); var hi = PriceBook.BestSell(_sim, g);
            _prices.AddChild(new Label { Text = Tr("GOOD_" + g.ToUpperInvariant()) });
            _prices.AddChild(new Label { Text = lo is null ? "—" : $"{lo.Buy:0} ¢  {Where(lo)}" });
            _prices.AddChild(new Label { Text = hi is null ? "—" : $"{hi.Sell:0} ¢  {Where(hi)}" });
            float margin = lo is null || hi is null ? 0 : hi.Sell - lo.Buy;
            var ml = new Label { Text = lo is null || hi is null || lo.StationId == hi.StationId ? "—" : $"{margin:+0;-0} ¢" };
            if (margin > 0 && lo!.StationId != hi!.StationId) ml.AddThemeColorOverride("font_color", UiTheme.Good);
            _prices.AddChild(ml);
            float age = MathF.Max(lo is null ? 0 : PriceBook.AgeMinutes(_sim, lo), hi is null ? 0 : PriceBook.AgeMinutes(_sim, hi));
            _prices.AddChild(new Label { Text = string.Format(Tr("PRICES_AGE"), age), Modulate = new Color(1, 1, 1, age > 30 ? 0.5f : 0.85f) });
        }
    }

    /// <summary>Subaylar (görev 37): görevdekiler + bu istasyonun adayları.</summary>
    /// <summary>Savunma kuleleri (görev 63, karar 369): istasyon başına en çok 3; baskında savunma şansını artırır.</summary>
    private void AddDefenseSection()
    {
        if (_station is null || !Defense.CanHost(_sim, _sim.CurrentSystem)) return;
        _services.AddChild(Header(Tr("SERVICE_DEFENSE")));
        int n = Defense.Towers(_sim, _station.Id);
        var row = new HBoxContainer();
        row.AddChild(new Label
        {
            Text = string.Format(Tr("SERVICE_DEFENSE_STATUS"), n, Defense.MaxTowers, Defense.DefendChance(_sim, _station) * 100),
            CustomMinimumSize = new Vector2(440, 0), VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        if (n < Defense.MaxTowers)
            row.AddChild(Small(string.Format(Tr("SERVICE_DEFENSE_BUILD"), Defense.TowerCost(_sim, _station.Id)),
                () => Do((s, st) => Defense.BuildTower(_sim, s, st)), _sim.Credits >= Defense.TowerCost(_sim, _station.Id)));
        _services.AddChild(row);
        _services.AddChild(new Label { Text = Tr("SERVICE_DEFENSE_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        _services.AddChild(new HSeparator());
    }

    /// <summary>Casusluk (görev 64, karar 358/359): başka bir güce bilgi ya da sabotaj görevi.</summary>
    private void AddSpySection()
    {
        var targets = Espionage.Targets(_sim).ToList();
        if (_station is null || targets.Count == 0) return;
        _services.AddChild(Header(Tr("SERVICE_SPY")));
        foreach (var m in _sim.Spies)
            _services.AddChild(new Label { Text = string.Format(Tr("SPY_ACTIVE"), Tr(_sim.Galaxy.Faction(m.Target).NameKey), Tr("SPY_KIND_" + m.Kind.ToString().ToUpperInvariant()), m.Remaining / 60f) });
        bool room = _sim.Spies.Count < Espionage.MaxActive;
        foreach (var f in targets)
        {
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = Tr(_sim.Galaxy.Faction(f).NameKey), CustomMinimumSize = new Vector2(300, 0), VerticalAlignment = VerticalAlignment.Center });
            foreach (var k in new[] { SpyKind.Info, SpyKind.Sabotage, SpyKind.Tech })
            {
                var kind = k; var target = f;
                row.AddChild(Small(string.Format(Tr("SPY_SEND_" + k.ToString().ToUpperInvariant()), Espionage.Cost(k), Espionage.CatchChance(k) * 100),
                    () => Do((s, st) => Espionage.Send(_sim, s, st, target, kind)), room && _sim.Credits >= Espionage.Cost(k)));
            }
            _services.AddChild(row);
        }
        _services.AddChild(new Label { Text = Tr("SPY_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        _services.AddChild(new Label { Text = Tr("SPY_TECH_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        _services.AddChild(new HSeparator());
    }

    /// <summary>Subay eğitimi düğmesi (Training.cs): günde bir kez, ücretli; ipucunda deneyim ilerlemesi.</summary>
    private void AddTrainButton(HBoxContainer row, Officer o)
    {
        string name = o.Name;
        var t = Small(string.Format(Tr("OFFICER_TRAIN"), Training.Cost(o)), () => Do((s, st) => Training.Train(_sim, s, name)),
            Training.CanTrain(_sim, o) && _sim.Credits >= Training.Cost(o));
        t.TooltipText = string.Format(Tr("OFFICER_TRAIN_TIP"), Training.Xp, OfficerXp.Progress(_sim, o) * 100);
        t.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(t);
    }

    private void AddOfficerSection()
    {
        _services.AddChild(Header(Tr("SERVICE_OFFICERS")));
        foreach (OfficerRole role in Enum.GetValues<OfficerRole>())
        {
            var o = Officers.Get(_sim, role);
            var row = new HBoxContainer();
            row.AddChild(new PortraitView { Officer = o, CustomMinimumSize = new Vector2(64, 64) });
            row.AddChild(new Label
            {
                Text = o is null ? $"{Tr(Officers.RoleKey(role))}: {Tr("OFFICER_EMPTY")}"
                    : $"{Tr(Officers.RoleKey(role))}: {o.Name}  ({string.Format(Tr("OFFICER_LEVEL"), o.Level)}, +{Officers.Bonus(o) * 100:0}%)",
                CustomMinimumSize = new Vector2(440, 0), VerticalAlignment = VerticalAlignment.Center,
            });
            if (o is not null) { var b = Small(Tr("OFFICER_DISMISS"), () => Do((s, st) => Officers.Dismiss(_sim, s, role)), true); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; row.AddChild(b); }
            if (o is not null && o.Level < 3) AddTrainButton(row, o);
            _services.AddChild(row);
        }
        // komuta zinciri (14.12): grup komutanları
        for (int i = 0; i < _sim.Mech.Deputies.Count; i++)
        {
            var d = _sim.Mech.Deputies[i]; int di = i;
            var row = new HBoxContainer();
            row.AddChild(new PortraitView { Officer = d, CustomMinimumSize = new Vector2(48, 48) });
            row.AddChild(new Label
            {
                Text = string.Format(Tr("OFFICER_DEPUTY"), i + 1, d.Name, d.Level, Command.DeputyPoints(d.Level), Officers.Bonus(d) * Command.DeputyShare * 100),
                CustomMinimumSize = new Vector2(440, 0), VerticalAlignment = VerticalAlignment.Center,
            });
            var b = Small(Tr("OFFICER_DISMISS"), () => Do((s, st) => Command.Dismiss(_sim, s, di)), true); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; row.AddChild(b);
            if (d.Level < 3) AddTrainButton(row, d);
            _services.AddChild(row);
        }
        _services.AddChild(new Label { Text = string.Format(Tr("OFFICER_CHAIN_HELP"), Command.MaxDeputies), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
        _services.AddChild(new Label { Text = Tr("OFFICER_CANDIDATES"), Modulate = new Color(1, 1, 1, 0.8f) });
        var cands = Officers.Candidates(_sim, _station!);
        if (cands.Count == 0) _services.AddChild(new Label { Text = Tr("OFFICER_NONE"), Modulate = new Color(1, 1, 1, 0.65f) });
        foreach (var c in cands)
        {
            var row = new HBoxContainer();
            row.AddChild(new PortraitView { Officer = c, CustomMinimumSize = new Vector2(64, 64) });
            row.AddChild(new Label
            {
                Text = $"{c.Name}, {Tr(Officers.RoleKey(c.Role))} ({string.Format(Tr("OFFICER_LEVEL"), c.Level)})\n{Tr(Officers.RoleKey(c.Role) + "_EFFECT")} +{Officers.Bonus(c) * 100:0}%  |  {Officers.HireCost(c):0} ¢, {Officers.WagePerLevel * c.Level:0} ¢/{Tr("OFFICER_DAY")}",
                CustomMinimumSize = new Vector2(440, 0), VerticalAlignment = VerticalAlignment.Center,
            });
            var cc = c;
            var hb = Small(Tr("OFFICER_HIRE"), () => Do((s, st) => Officers.Hire(_sim, s, st, cc)), _sim.Credits >= Officers.HireCost(c));
            hb.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(hb);
            _services.AddChild(row);
        }
        _services.AddChild(new Label { Text = Tr("OFFICER_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
    }

    private void AddLiverySection()
    {
        var lv = _sim.Livery;
        _services.AddChild(Header(Tr("SERVICE_LIVERY")));
        var nameRow = new HBoxContainer();
        nameRow.AddChild(new Label { Text = Tr("LIVERY_NAME") });
        var nameEdit = new LineEdit { Text = lv.Name, MaxLength = Livery.MaxName, PlaceholderText = Tr("LIVERY_NAME_HINT"), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        void ApplyName() { if (nameEdit.Text != _sim.Livery.Name) Do((s, st) => Livery.Set(_sim, s, nameEdit.Text, _sim.Livery.Paint, _sim.Livery.Emblem)); }
        nameEdit.TextSubmitted += _ => ApplyName();
        nameEdit.FocusExited += ApplyName;
        nameRow.AddChild(nameEdit);
        _services.AddChild(nameRow);

        var paintRow = new HBoxContainer();
        paintRow.AddChild(new Label { Text = Tr("LIVERY_PAINT"), CustomMinimumSize = new Vector2(90, 0) });
        for (int i = -1; i < Livery.Palette.Length; i++)
        {
            int idx = i;
            var sw = new Swatch { Fill = i < 0 ? null : new Color(Livery.Palette[i]), Selected = lv.Paint == i, CustomMinimumSize = new Vector2(30, 30), TooltipText = i < 0 ? Tr("LIVERY_NONE") : "" };
            sw.Pressed += () => Do((s, st) => Livery.Set(_sim, s, _sim.Livery.Name, idx, _sim.Livery.Emblem));
            paintRow.AddChild(sw);
        }
        _services.AddChild(paintRow);

        var emblemRow = new HBoxContainer();
        emblemRow.AddChild(new Label { Text = Tr("LIVERY_EMBLEM"), CustomMinimumSize = new Vector2(90, 0) });
        var ec = Livery.PaintHex(_sim) is { } ph ? new Color(ph) : new Color(0.95f, 0.9f, 0.8f);
        for (int i = -1; i < Livery.EmblemCount; i++)
        {
            int idx = i;
            var sw = new Swatch { Emblem = i, EmblemColor = ec, Selected = lv.Emblem == i, CustomMinimumSize = new Vector2(30, 30), TooltipText = i < 0 ? Tr("LIVERY_NONE") : "" };
            sw.Pressed += () => Do((s, st) => Livery.Set(_sim, s, _sim.Livery.Name, _sim.Livery.Paint, idx));
            emblemRow.AddChild(sw);
        }
        _services.AddChild(emblemRow);
        _services.AddChild(new Label { Text = Tr("LIVERY_HELP"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.65f) });
    }

    /// <summary>Boya/amblem seçme kutusu: renk karesi ya da amblem çizimi; seçiliyse kalın çerçeve.</summary>
    private partial class Swatch : Button
    {
        public Color? Fill;
        public int Emblem = -2;
        public Color EmblemColor = Colors.White;
        public bool Selected;

        public override void _Draw()
        {
            var r = new Rect2(Vector2.One * 3, Size - Vector2.One * 6);
            var dark = new Color(0.12f, 0.1f, 0.09f);
            if (Emblem >= 0) { DrawRect(r, new Color(0.18f, 0.19f, 0.22f)); ShipView.DrawEmblem(this, Size / 2, Size.X * 0.32f, Emblem, EmblemColor); }
            else if (Emblem == -1 || Fill is null)
            {
                DrawRect(r, new Color(0.85f, 0.8f, 0.7f));
                DrawLine(r.Position, r.End, new Color(0.7f, 0.2f, 0.15f), 2f, true); // yok
            }
            else DrawRect(r, Fill.Value);
            DrawRect(r, dark, false, Selected ? 3f : 1f);
        }
    }

    /// <summary>Oyuncunun kaydettiği geçerli şablonlar (user://blueprints), hazır tersane tasarımlarıyla aynı kimlik hariç.</summary>
    private List<Uzay.Sim.Ships.ShipDesign> OwnDesigns()
    {
        var data = Session.Data;
        var list = new List<Uzay.Sim.Ships.ShipDesign>();
        if (data is null || !DirAccess.DirExistsAbsolute(GameData.UserBlueprintDir)) return list;
        foreach (var f in DirAccess.GetFilesAt(GameData.UserBlueprintDir))
        {
            if (!f.EndsWith(".json")) continue;
            try
            {
                using var fa = FileAccess.Open($"{GameData.UserBlueprintDir}/{f}", FileAccess.ModeFlags.Read);
                var bp = Uzay.Sim.Data.GameCatalog.Parse<Uzay.Sim.Data.Blueprint>(fa.GetAsText(), f);
                if (_sim.ShipyardDesigns.Any(x => x.Blueprint.Id == bp.Id)) continue;
                var r = Uzay.Sim.Ships.ShipBuilder.Build(bp, data.Catalog, data.Build);
                if (r.Design is not null && r.IsValid) list.Add(r.Design);
            }
            catch (Exception) { }
        }
        return list;
    }

    /// <summary>Tersane (GDD MVP filo): hazır tasarımlar + sahip olunan filo, emirler, satış.</summary>
    private void RefreshYard(Ship ship)
    {
        foreach (var c in _yard.GetChildren()) c.QueueFree();
        _yard.AddChild(Header(Tr("YARD_FOR_SALE")));
        foreach (var d in _sim.ShipyardDesigns.Concat(RaceKit.Yard(_sim)).OrderBy(DesignTier).ThenBy(x => Fleet.Price(x))) // kademeye göre sıralı (görev 351)
        {
            var row = new HBoxContainer();
            if (ShipArt.Hull(d.Hull.Id, ship.Style) is { } art)
                row.AddChild(new TextureRect { Texture = art.Lit.DiffuseTexture, CustomMinimumSize = new Vector2(64, 40), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
            int guns = d.Parts.Count(p => p.Def.IsGun), lasers = d.Parts.Count(p => p.Def.Category == Uzay.Sim.Data.PartCategory.MiningLaser);
            row.AddChild(new Label
            {
                Text = string.Format(Tr("YARD_LINE"), Tr(d.Blueprint.NameKey), d.Hull.Hp, guns, lasers, d.Stats.Cargo, Fleet.Price(d))
                    + "  ·  " + Tr(ShipScale.ClassKeys[d.Hull.SizeClass]) + "  ·  " + string.Format(Tr("YARD_POINTS"), Fleet.Points(d)) + (d.Hull.SizeClass > Shipyard.MaxClass(_station!) ? "  " + Tr("YARD_TOO_BIG") : "")
                    + "  ·  " + ResearchPanel.TierBadge(DesignTier(d)) + (Research.DesignLocked(_sim, d) ? "  " + string.Format(Tr("YARD_LOCKED"), LockReason(d)) : "")
                    + (Elders.YardLocked(_sim, d) ? "  " + string.Format(Tr("YARD_TALLY_LOCKED"), Elders.TallyShipRep, Reputation.Get(_sim, _sim.CurrentSystem.Owner)) : ""),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            var dd = d;
            // XL/XXL: sipariş, inşa süresi var (görev 200)
            float bt = YardOrders.BuildTime(d);
            var buy = Small(bt > 0 ? string.Format(Tr("YARD_ORDER"), bt) : Tr("YARD_BUY"), () => Do((s, st) => YardOrders.Order(_sim, s, st, dd)), Fleet.HasRoom(_sim, d) && !Elders.YardLocked(_sim, d) && Fleet.Price(d) <= _sim.Credits && d.Hull.SizeClass <= Shipyard.MaxClass(_station!) && !Research.DesignLocked(_sim, d));
            if (bt > 0) buy.TooltipText = Tr("YARD_ORDER_TIP");
            row.AddChild(buy);
            _yard.AddChild(row);
        }
        foreach (var o in _sim.Mech.YardOrders)
            _yard.AddChild(new Label { Text = string.Format(Tr(o.Left > 0 ? "YARD_ORDER_LINE" : "YARD_ORDER_READY"), Tr(Fleet.FindDesign(_sim, o.Design)?.Blueprint.NameKey ?? o.Design), o.Left, _sim.Galaxy[o.System].Name) });
        // kendi tasarımların (görev 201): atölyede kaydedilen şablonlar filo gemisi olarak yaptırılabilir
        var own = OwnDesigns();
        if (own.Count > 0)
        {
            _yard.AddChild(Header(Tr("YARD_OWN_DESIGNS")));
            foreach (var d in own)
            {
                var row = new HBoxContainer();
                int guns = d.Parts.Count(p => p.Def.IsGun);
                row.AddChild(new Label
                {
                    Text = string.Format(Tr("YARD_OWN_LINE"), Tr(d.Blueprint.NameKey is { Length: > 0 } nk ? nk : d.Blueprint.Id), Tr(ShipScale.ClassKeys[d.Hull.SizeClass]), d.Hull.Hp, guns, Fleet.Price(d), Fleet.Points(d)),
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                });
                var dd = d;
                row.AddChild(Small(Tr("YARD_BUY"), () => Do((s, st) => Fleet.Buy(_sim, s, st, dd)), Fleet.HasRoom(_sim, d) && Fleet.Price(d) <= _sim.Credits && d.Hull.SizeClass <= Shipyard.MaxClass(_station!)));
                _yard.AddChild(row);
            }
        }
        // filo bakımı (görev 135)
        float mcost = Maintenance.Cost(_sim, _station!);
        if (Maintenance.Ships(_sim, _station!).Count > 0)
        {
            var mrow = new HBoxContainer();
            mrow.AddChild(new Label { Text = string.Format(Tr("YARD_MAINTENANCE"), Maintenance.Ships(_sim, _station!).Count, mcost), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            mrow.AddChild(Small(Tr("YARD_MAINTENANCE_DO"), () => Do((s, st) => Maintenance.Apply(_sim, s, st)), mcost > 0 && mcost <= _sim.Credits));
            _yard.AddChild(mrow);
        }
        _yard.AddChild(new Label { Text = string.Format(Tr("YARD_UPKEEP"), Upkeep.Daily(_sim)), Modulate = new Color(1, 1, 1, 0.65f) });
        UpgradeRows();
        _yard.AddChild(new HSeparator());
        FleetUi.Build(_yard, _sim, Refresh, m => Do((s, _) => Fleet.Sell(_sim, s, m)),
            (m, to) => Do((s, _) => Refit.Apply(_sim, m, to)), _sim.ShipyardDesigns.Where(d => d.Hull.SizeClass <= Shipyard.MaxClass(_station!)).Concat(OwnDesigns().Where(d => d.Hull.SizeClass <= Shipyard.MaxClass(_station!))).ToList());
    }

    /// <summary>Parça yükseltme (görev 283-284, 313): aynı yere bir üst kademe, fiyat farkı + %15 işçilik.</summary>
    private void UpgradeRows()
    {
        var ships = Fleet.Members(_sim).Select(s => (Ship: s, Plan: Upgrades.For(_sim, _catalog, s.Design))).Where(x => x.Plan is not null).ToList();
        if (ships.Count == 0)
        {
            _yard.AddChild(new Label { Text = Tr("YARD_UPGRADE_NONE"), Modulate = new Color(1, 1, 1, 0.6f), TooltipText = Tr("YARD_UPGRADE_TIP"), MouseFilter = Control.MouseFilterEnum.Pass });
            return;
        }
        float total = ships.Sum(x => x.Plan!.Cost);
        var head = new HBoxContainer();
        head.AddChild(new Label { Text = string.Format(Tr("YARD_UPGRADE_HEAD"), ships.Count, ships.Sum(x => x.Plan!.Swaps), total), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = Tr("YARD_UPGRADE_TIP"), MouseFilter = Control.MouseFilterEnum.Pass });
        head.AddChild(Small(Tr("YARD_UPGRADE_ALL"), () =>
        {
            int n = Upgrades.ApplyAll(_sim, _catalog);
            _status.Text = n > 0 ? string.Format(Tr("YARD_UPGRADE_DONE"), n) : Tr("TRADE_ERR_NOTENOUGHCREDITS");
            AudioDirector.Ui(n > 0 ? "ui_confirm" : "ui_error");
            Refresh();
        }, _sim.Credits >= ships.Min(x => x.Plan!.Cost)));
        _yard.AddChild(head);
        foreach (var (ship, plan) in ships.Take(8))
        {
            var row = new HBoxContainer();
            var swaps = ship.Design.Blueprint.Parts.Zip(plan!.Blueprint.Parts).Where(z => z.First.Part != z.Second.Part)
                .GroupBy(z => (z.First.Part, z.Second.Part)).Select(g => $"{g.Count()}× {PartNames.Name(g.Key.Item1)} → {PartNames.Name(g.Key.Item2)}");
            string power = string.Format(Tr("YARD_UPGRADE_POWER"), plan.PowerBefore, plan.PowerAfter) + (plan.Skipped > 0 ? "  " + string.Format(Tr("YARD_UPGRADE_SKIPPED"), plan.Skipped) : "");
            var lbl = new Label { Text = "  " + FleetUi.Name(ship) + ": " + string.Join(", ", swaps) + "\n    " + power, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            if (plan.Skipped > 0 || plan.PowerAfter < 0) lbl.AddThemeColorOverride("font_color", UiTheme.Warn);
            lbl.TooltipText = Tr("YARD_UPGRADE_POWER_TIP");
            lbl.MouseFilter = Control.MouseFilterEnum.Pass;
            row.AddChild(lbl);
            var sh = ship;
            row.AddChild(Small(string.Format(Tr("YARD_UPGRADE_ONE"), plan.Cost), () => Do((_, _) => Upgrades.Apply(_sim, _catalog, sh)), _sim.Credits >= plan.Cost));
            _yard.AddChild(row);
        }
    }

    /// <summary>Dükkân kıyası (görev 314): parçanın ana değeri, gemindeki aynı türün en iyisine göre.</summary>
    public static float KeyValue(PartDef d) => d.Category switch
    {
        PartCategory.Weapon or PartCategory.Turret => d.Damage * d.SustainedRate * System.Math.Max(1, d.Pellets),
        PartCategory.Shield => d.ShieldCapacity,
        PartCategory.Armor => d.Hp,
        PartCategory.Reactor => d.PowerOutput,
        PartCategory.Engine => d.Thrust,
        _ => 0,
    };

    private string Compare(PartDef def, Ship ship)
    {
        float v = KeyValue(def);
        if (v <= 0) return "";
        string unit = Tr("CMP_UNIT_" + def.Category.ToString().ToUpperInvariant());
        var mine = ship.Design.Parts.Select(x => x.Def).Where(x => x.Category == def.Category).ToList();
        if (mine.Count == 0) return "\n" + string.Format(Tr("CMP_NONE"), v, unit);
        float best = mine.Max(KeyValue);
        float pct = best > 0 ? (v / best - 1f) * 100f : 0;
        return "\n" + string.Format(Tr("CMP_LINE"), v, unit, best, pct >= 0 ? "+" + pct.ToString("0") : pct.ToString("0"))
            + (def.PowerDraw > 0 ? "\n" + string.Format(Tr("CMP_POWER"), def.PowerDraw) : "");
    }

    private static Label Header(string text)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", 15);
        l.Modulate = new Color(1, 1, 1, 0.65f);
        return l;
    }

    /// <summary>Tasarımın kademesi: gövde ve parçaların en yükseği.</summary>
    public static int DesignTier(Uzay.Sim.Ships.ShipDesign d) => Math.Max(d.Hull.Tier, d.Parts.Count == 0 ? 1 : d.Parts.Max(p => p.Def.Tier));

    /// <summary>Kilitli tasarım için gereken teknolojiler (adlarıyla).</summary>
    private string LockReason(Uzay.Sim.Ships.ShipDesign d)
    {
        var ids = new[] { d.Hull.Id }.Concat(d.Parts.Select(p => p.Def.Id)).Distinct()
            .Where(id => id == d.Hull.Id ? Research.HullLocked(_sim, id) : Research.PartLocked(_sim, id))
            .Select(Research.UnlockerOf).Where(t => t is not null).Select(t => t!).Distinct().OrderBy(t => t.Era);
        return string.Join(", ", ids.Select(t => $"{Tr("TECH_" + t.Id.ToUpperInvariant())} (T{t.Era})"));
    }

    private static Button Small(string text, Action onPress, bool enabled)
    {
        var b = new Button { Text = text, Disabled = !enabled, CustomMinimumSize = new Vector2(56, 0) };
        b.Pressed += onPress;
        return b;
    }
}
