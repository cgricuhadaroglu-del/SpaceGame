using System.Linq;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Savaş sonrası kısa özet (karar 390) ve yüklemede "kaldığın yer" özeti (karar 344): alt ortada kağıt kart, oyunu durdurmaz, 12 sn sonra kendiliğinden kapanır.
/// Sayılar Uzay.Sim.World.Battle'dan gelir.
/// </summary>
public partial class BattleCard : CanvasLayer
{
    private PanelContainer _panel = null!;
    private Label _title = null!, _text = null!;
    private TextureRect _icon = null!;
    private float _life;
    public const float Life = 12f;

    public override void _Ready()
    {
        Layer = 6;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -230, OffsetRight = 230, OffsetTop = -20, OffsetBottom = -20, GrowVertical = Control.GrowDirection.Begin,
            Visible = false,
        };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        var icon = _icon = new TextureRect { CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Texture = ShipArt.Icon("ui_danger") };
        head.AddChild(icon);
        _title = Paper.Title("", 20);
        _title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(_title);
        head.AddChild(Paper.Button("×", Hide, false));
        v.AddChild(head);
        _text = new Label { CustomMinimumSize = new Vector2(420, 0) };
        _text.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(_text);
    }

    public static string Format(BattleReport r)
    {
        string T(string k) => TranslationServer.Translate(k);
        var lines = new System.Collections.Generic.List<string>
        {
            string.Format(T("BATTLE_DURATION"), r.Duration),
            string.Format(T("BATTLE_KILLS"), r.Kills) + (r.Captured > 0 ? "  " + string.Format(T("BATTLE_CAPTURED"), r.Captured) : ""),
            string.Format(T("BATTLE_DAMAGE"), r.DamageDealt, r.DamageTaken),
        };
        if (r.AmmoUsed > 0) lines.Add(string.Format(T("BATTLE_AMMO"), r.AmmoUsed));
        if (r.CreditsGained > 0) lines.Add(string.Format(T("BATTLE_CREDITS"), r.CreditsGained));
        if (r.PartsLost > 0) lines.Add(string.Format(T("BATTLE_PARTS"), r.PartsLost));
        if (r.FleetLost > 0) lines.Add(string.Format(T("BATTLE_FLEET"), r.FleetLost));
        // silah türüne göre hasar (görev 210) ve kritik vuruşlar
        if (r.ByType is { Count: > 0 } bt)
        {
            float tot = System.Math.Max(1f, bt.Values.Sum());
            lines.Add(T("BATTLE_BY_TYPE") + " " + string.Join("  ", bt.OrderByDescending(k => k.Value).Select(k => $"{T("DMG_" + k.Key.ToUpperInvariant())} %{k.Value / tot * 100:0}")));
        }
        if (r.Crits > 0) lines.Add(string.Format(T("BATTLE_CRITS"), r.Crits));
        if (r.Elites > 0) lines.Add(string.Format(T("BATTLE_ELITES"), r.Elites) + (r.Bounties > 0 ? "  " + string.Format(T("BATTLE_BOUNTIES"), r.Bounties) : ""));
        if (r.Research >= 1) lines.Add(string.Format(T("BATTLE_RESEARCH"), r.Research));
        // gemi başına (görev 134): en iyi 4 gemi
        if (r.Ships is { Count: > 0 } ships)
        {
            lines.Add(T("BATTLE_SHIPS"));
            foreach (var s in System.Linq.Enumerable.Take(ships, 4))
                lines.Add(string.Format(T("BATTLE_SHIP_LINE"), s.Player ? T("BATTLE_YOU") : T(s.NameKey), s.Kills, s.Damage, s.Rank > 0 ? T(Veterans.RankKeys[s.Rank]) : ""));
            var best = ships[0];
            if (ships.Count > 1 && (best.Kills > 0 || best.Damage > 0)) lines.Add(string.Format(T("BATTLE_BEST"), best.Player ? T("BATTLE_YOU") : T(best.NameKey)));
        }
        return string.Join("\n", lines);
    }

    public void Show(BattleReport r) =>
        ShowText(TranslationServer.Translate(r.PlayerLost ? "BATTLE_TITLE_LOST" : r.Left ? "BATTLE_TITLE_LEFT" : "BATTLE_TITLE_WON"), Format(r), "ui_danger", Life);

    /// <summary>Genel özet kartı: savaş özeti ve "kaldığın yer" özeti aynı kartı kullanır.</summary>
    public void ShowText(string title, string text, string icon, float life)
    {
        _title.Text = title;
        _text.Text = text;
        _icon.Texture = ShipArt.Icon(icon);
        _panel.Modulate = Colors.White;
        _panel.Visible = true;
        UiFx.In(_panel);
        _life = life;
        AudioDirector.Ui("ui_confirm");
    }

    /// <summary>"Kaldığın yer" özeti (karar 344).</summary>
    public static string FormatRecap(RecapData r, System.Func<string, string> stationName)
    {
        string T(string k) => TranslationServer.Translate(k);
        var t = System.TimeSpan.FromSeconds(r.PlayTime);
        var lines = new System.Collections.Generic.List<string>
        {
            string.Format(T("RECAP_WHERE"), r.System, T(r.OwnerNameKey)) + (r.DockedStationId is { } d ? "  " + string.Format(T("RECAP_DOCKED"), stationName(d)) : ""),
            string.Format(T("RECAP_SHIP"), T(r.ShipNameKey), r.Hull, r.HullMax, r.Cargo, r.CargoCap) + (r.FleetShips > 0 ? "  " + string.Format(T("RECAP_FLEET"), r.FleetShips) : ""),
            string.Format(T("RECAP_CREDITS"), r.Credits) + (r.WagesOwed > 0 ? "  " + string.Format(T("RECAP_WAGES"), r.WagesOwed) : ""),
        };
        if (r.Contracts > 0) lines.Add(string.Format(T("RECAP_CONTRACTS"), r.Contracts));
        if (r.RouteTo is { } rt) lines.Add(string.Format(T("RECAP_ROUTE"), rt));
        if (r.Wanted > 0) lines.Add(string.Format(T("RECAP_WANTED"), r.Wanted));
        foreach (var e in r.RecentEvents) lines.Add("• " + T("EVENT_" + e.Id.ToUpperInvariant() + "_TITLE") + " (" + e.System + ")");
        lines.Add(string.Format(T("RECAP_TIME"), (int)t.TotalHours, t.Minutes));
        return string.Join("\n", lines);
    }

    public new void Hide() => _panel.Visible = false;

    public override void _Process(double delta)
    {
        if (!_panel.Visible) return;
        _life -= (float)delta;
        if (_life < 2f) _panel.Modulate = new Color(1, 1, 1, Mathf.Clamp(_life / 2f, 0, 1));
        if (_life <= 0) Hide();
    }
}
