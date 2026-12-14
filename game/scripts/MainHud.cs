using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Uçuş ekranı sadeleştirmesi (14.12 kullanıcı isteği: "gemi sürme ekranı olabildiğince sade; enerji, mermi, can, kalkan
/// gibi önemli bilgiler görünsün"). Gemi göstergesi alt ortada tek şerit: gövde, kalkan, enerji, mermi/füze, ısı (yalnız
/// ısınınca), tamir kiti. Kritik durumda renk + nabız. Yoğunluk Ayarlar > Genel > Uçuş ekranı (Sade varsayılan).
/// Sade modda sağ bilgi kutusu yalnız o an eylem isteyen satırları, eylem çubuğu temel + o an kullanılabilir düğmeleri gösterir.
/// </summary>
public partial class Main
{
    private HudGauge _gauge = null!;
    private Button? _actionMore;
    private bool _actionsAll;

    private static bool Sade => Settings.HudDensity == 0;

    private void SetupHud()
    {
        _gauge = new HudGauge { Main = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        GetNode("Hud").AddChild(_gauge);
    }

    private void UpdateGauge()
    {
        bool overlay = !_title.IsOpen && !_map.IsOpen && !_trade.IsOpen && !_menu.IsOpen && !_jump.Running && !_photo && !_cleanShot;
        _gauge.Visible = overlay && Player is not null;
        if (!_gauge.Visible) return;
        // eylem çubuğunun hemen üstüne otur (çubuk iki satıra sararsa da)
        float top = _actionBar.Visible && _actionBar.Size.Y > 4 ? _actionBar.GetGlobalRect().Position.Y : GetViewport().GetVisibleRect().Size.Y - 10;
        _gauge.Bottom = top - 6;
        _gauge.QueueRedraw();
    }

    // ------------------------------------------------------------------ sağ bilgi kutusu (Sade)

    /// <summary>Gösterge şeridinde zaten görünen ya da sürerken gerekmeyen satırlar (Sade modda gizli; Normal'de görünür).</summary>
    private static readonly string[] SadeQuietKeys = {
        "HUD_SHIP", "HUD_AMMO", "HUD_KITS", "HUD_KIT_ACTIVE", "HUD_HEAT", "HUD_HEAT_OVER", "HUD_POWER_SHORT", "HUD_SHIELD_BROKEN", "HUD_BROWNOUT",
        "HUD_FLEET_LINE", "HUD_IN_FORMATION", "HUD_PATROL", "HUD_NEMESIS", "HUD_RESEARCH_NEXT", "HUD_RESEARCH_POINTS", "HUD_CARTO",
        "HUD_BEACON_HERE", "HUD_TRACTOR", "HUD_MERCHANT_HERE", "HUD_SURVEY_HINT", "HUD_SURVEY_DATA", "HUD_PLANET_DATA", "HUD_OUT_OF_COMMAND",
        "HUD_PING_WAIT", "HUD_SUBSYSTEM", "HUD_BATTLE_POWER", "HUD_MEGA_BROKEN_RING", "HUD_MEGA_SUN_CAGE", "HUD_PRISONERS", "HUD_OVERDRIVE_WAIT",
        "HUD_TARGET", "HUD_SHIELD", "HUD_BATTLE_FORCES", "HUD_PARTS_LOST", "HUD_ELITES", "HUD_WARLORDS", "HUD_BASE_SERVICE", "HUD_MOMENTUM",
    };
    private string[]? _sadePrefixes;

    /// <summary>Sade: kargo listesi, gösterge tekrarları ve kalıcı durum satırları düşer; eylem isteyenler kalır.</summary>
    private string SadeStats(string text)
    {
        _sadePrefixes ??= SadeQuietKeys.Select(k => { var t = Tr(k).TrimStart(); int cut = t.IndexOfAny(new[] { '{', ':', '(' }); return (cut >= 3 ? t[..cut] : t).TrimEnd(); })
            .Where(t => t.Length >= 3).Distinct().ToArray();
        var keep = new List<string>();
        bool targetBlock = false;
        foreach (var line in text.Split('\n'))
        {
            if (line.StartsWith("  ")) continue; // ambardaki mallar (üst çubukta toplam var)
            var l = line.Trim();
            if (l.Length == 0) { targetBlock = false; continue; }
            if (l.StartsWith(Tr("HUD_TARGET"), StringComparison.Ordinal)) { targetBlock = true; continue; } // hedef üstteki hedef kartında
            if (targetBlock) continue;
            if (l.EndsWith(" m") && float.TryParse(l[..^2], out _)) continue;
            if (_sadePrefixes.Any(q => l.StartsWith(q, StringComparison.Ordinal))) continue;
            keep.Add(l);
        }
        return string.Join("\n", keep);
    }

    /// <summary>Sol üst: Sade'de yalnız sistem adı; Normal'de hız/yakınlık; Ayrıntılı'da sürüm satırı da.</summary>
    private string InfoText(string full)
    {
        // Sade: kutu metne göre daralır (sarma yok); diğerlerinde eski 400 px sütun
        bool slim = Settings.HudDensity == 0;
        _info.AutowrapMode = slim ? TextServer.AutowrapMode.Off : TextServer.AutowrapMode.WordSmart;
        _info.OffsetRight = slim ? 40 : 400;
        if (Settings.HudDensity == 2) return full;
        var lines = full.Split('\n');
        if (lines.Length < 3) return full;
        if (Settings.HudDensity == 1) return lines[1] + "\n" + lines[2];
        var sys = _sim.CurrentSystem;
        return $"{sys.Name}  ·  {Tr(_sim.Galaxy.Faction(sys.Owner).NameKey)}" + (_sim.DemoMode ? $"   [{Tr("HUD_DEMO")}]" : "") + (Session.Sandbox ? $"   [{Tr("HUD_SANDBOX")}]" : "");
    }

    // ------------------------------------------------------------------ eylem çubuğu (Sade)

    /// <summary>Sade modda her zaman görünen eylemler: gezinti, gemi yönetimi ve yardım.</summary>
    private static readonly HashSet<string> CoreActions = new() { "map", "scan", "power", "fire_mode", "repair_kit", "fleet", "help" };
    /// <summary>Sade modda yalnız o an kullanılabilirken görünenler (kenetli, kapıda, hazır, filo var...).</summary>
    private static readonly HashSet<string> ContextActions = new() { "trade", "workshop", "jump", "overdrive", "missile_type", "rally", "outpost" };

    /// <summary>Bağlam istemi (v0.49): yanaş/ticaret, atölye, kapıdan atla gibi yalnız o an yapılabilen eylem, bakılan yerde (göstergenin üstünde) tuşuyla yazar.</summary>
    private static readonly string[] PromptActions = { "jump", "trade", "workshop" };
    private (string Label, string Key)? _ctxPrompt;

    private bool ActionShown(string action, bool enabled)
    {
        if (!Sade || _actionsAll) return true;
        if (CoreActions.Contains(action)) return true;
        if (ContextActions.Contains(action)) return enabled;
        if (action.StartsWith("ability_") || action == "subsystem") return enabled && _sim.Battle is not null; // filo yetenekleri yalnız çatışmada ve hazırken
        return false;
    }

    /// <summary>Gizli düğme varsa sona "Tümü" çipi; gruplar arası boşluklar yalnız iki görünür grup arasında.</summary>
    private void TidyActionBar()
    {
        if (_actionMore is null)
        {
            _actionMore = new Button { FocusMode = Control.FocusModeEnum.None, TooltipText = Tr("TIP_ACT_MORE") };
            ButtonStyle.Ghost(_actionMore);
            _actionMore.AddThemeFontSizeOverride("font_size", 13);
            _actionMore.Pressed += () => { _actionsAll = !_actionsAll; _actionRefresh = 0; };
            _actionBar.AddChild(_actionMore);
        }
        _actionBar.MoveChild(_actionMore, _actionBar.GetChildCount() - 1);
        _actionMore.Visible = Sade;
        _actionMore.Text = Tr(_actionsAll ? "ACT_LESS" : "ACT_MORE");
        Control? pendingGap = null;
        bool any = false;
        foreach (var ch in _actionBar.GetChildren().OfType<Control>())
        {
            if (ch == _actionMore) continue;
            if (ch is not Button)
            {
                if (pendingGap is not null) pendingGap.Visible = false;
                pendingGap = ch; ch.Visible = false;
                continue;
            }
            if (!ch.Visible) continue;
            if (pendingGap is not null && any) pendingGap.Visible = true;
            pendingGap = null;
            any = true;
        }
    }

    // ------------------------------------------------------------------ gösterge şeridi

    private partial class HudGauge : Control
    {
        public Main Main = null!;
        public float Bottom;

        private readonly struct Cell
        {
            public readonly string Label, Value, State;
            public readonly float Fill, Fill2;
            public readonly Color Color;
            public readonly int Alarm; // 0 yok, 1 uyarı, 2 kritik (nabız)
            public readonly bool NoBar;
            public Cell(string label, string value, float fill, Color color, string state = "", int alarm = 0, float fill2 = -1, bool noBar = false)
            { Label = label; Value = value; Fill = fill; Color = color; State = state; Alarm = alarm; Fill2 = fill2; NoBar = noBar; }
        }

        private const float CellW = 160, SmallW = 104, Gap = 18, Pad = 16, H = 64;

        private static readonly System.Globalization.CultureInfo TrCulture = new("tr-TR");
        private static System.Globalization.CultureInfo Up => TranslationServer.GetLocale().StartsWith("tr") ? TrCulture : System.Globalization.CultureInfo.InvariantCulture;

        public override void _Draw()
        {
            if (Main.Player is not { } p) return;
            var sim = Main._sim;
            var cells = BuildCells(p, sim);
            float w = Pad * 2 + cells.Sum(c => c.NoBar ? SmallW : CellW) + Gap * (cells.Count - 1);
            var vp = GetViewportRect().Size;
            float x0 = Mathf.Round((vp.X - w) / 2f), y0 = Mathf.Round(Bottom - H);
            double t = Time.GetTicksMsec() / 1000.0;
            int alarm = cells.Max(c => c.Alarm);
            var box = UiTheme.HudBox(0);
            if (alarm == 2) box.BorderColor = UiTheme.Bad.Lerp(box.BorderColor, 0.5f + 0.5f * (float)Math.Sin(t * 6));
            DrawStyleBox(box, new Rect2(x0, y0, w, H));

            // çatışma / duraklatma şeridi (yalnız o an)
            string head = "";
            Color headCol = UiTheme.Bad;
            if (sim.Battle is { } b)
            {
                float share = BattlePower.Share(sim);
                int foes = sim.Ships.Count(x => x.Faction != 0 && !x.Destroyed && !x.Disabled && x.Ai is AiKind.Pirate); // sağ kutudaki "Savaş" satırıyla aynı sayım
                head = string.Format(Main.Tr("GAUGE_COMBAT"), foes, Main.Tr(share >= 0.6f ? "HUD_ODDS_GOOD" : share >= 0.4f ? "HUD_ODDS_EVEN" : "HUD_ODDS_BAD"));
                headCol = share >= 0.6f ? UiTheme.Good : share >= 0.4f ? UiTheme.Warn : UiTheme.Bad;
            }
            else if (sim.Clock.Paused) { head = string.Format(Main.Tr("GAUGE_PAUSED"), Keybinds.Label("pause")); headCol = UiTheme.Accent; }
            else if (Main._ctxPrompt is { } pr) { head = $"[{pr.Key}]  {pr.Label}"; headCol = UiTheme.Accent; }
            if (head.Length > 0)
            {
                var hf = UiTheme.HeadFont;
                var hs = hf.GetStringSize(head, HorizontalAlignment.Left, -1, 16);
                var hr = new Rect2(Mathf.Round(vp.X / 2f - hs.X / 2f - 14), y0 - 32, hs.X + 28, 26);
                DrawStyleBox(UiTheme.Box(new Color(UiTheme.Panel, 0.9f), 13, new Color(headCol, 0.7f), 1), hr);
                DrawString(hf, new Vector2(hr.Position.X + 14, hr.Position.Y + 19), head, HorizontalAlignment.Left, -1, 16, headCol);
            }

            float x = x0 + Pad;
            var font = UiTheme.Strong; var small = UiTheme.Body;
            foreach (var c in cells)
            {
                float cw = c.NoBar ? SmallW : CellW;
                bool pulse = c.Alarm == 2 && Math.Sin(t * 7) > 0;
                var labCol = c.Alarm > 0 ? (c.Alarm == 2 ? UiTheme.Bad : UiTheme.Warn) : UiTheme.TextDim;
                string lab = c.Label.ToUpper(Up) + (c.State.Length > 0 ? "  " + c.State : "");
                DrawString(small, new Vector2(x, y0 + 21), lab, HorizontalAlignment.Left, cw, 13, labCol);
                if (!c.NoBar)
                    DrawString(font, new Vector2(x, y0 + 21), c.Value, HorizontalAlignment.Right, cw, 16, c.Alarm == 2 ? UiTheme.Bad : UiTheme.TextStrong);
                else
                    DrawString(UiTheme.HeadFont, new Vector2(x, y0 + 50), c.Value, HorizontalAlignment.Left, cw, 22, c.Alarm > 0 ? labCol : UiTheme.TextStrong);
                if (!c.NoBar)
                {
                    var bar = new Rect2(x, y0 + 30, cw, 14);
                    DrawRect(bar, new Color(0, 0, 0, 0.45f));
                    float f = Mathf.Clamp(c.Fill, 0, 1);
                    var col = pulse ? c.Color.Lightened(0.35f) : c.Color;
                    if (f > 0) DrawRect(new Rect2(bar.Position, new Vector2(Mathf.Max(2, bar.Size.X * f), bar.Size.Y)), col);
                    // çeyrek çentikleri: değeri tek bakışta okumak için
                    for (int i = 1; i < 4; i++) DrawLine(new Vector2(bar.Position.X + bar.Size.X * i / 4f, bar.Position.Y), new Vector2(bar.Position.X + bar.Size.X * i / 4f, bar.End.Y), new Color(0, 0, 0, 0.35f), 1);
                    DrawRect(bar, new Color(1, 1, 1, 0.1f), false, 1);
                    if (c.Fill2 >= 0) // kondansatör şarjı: enerjinin altında ince çizgi
                    {
                        var b2 = new Rect2(x, y0 + 47, cw, 4);
                        DrawRect(b2, new Color(0, 0, 0, 0.45f));
                        DrawRect(new Rect2(b2.Position, new Vector2(b2.Size.X * Mathf.Clamp(c.Fill2, 0, 1), 4)), UiTheme.Info);
                    }
                }
                x += cw + Gap;
            }
        }

        private List<Cell> BuildCells(Ship p, Uzay.Sim.Simulation sim)
        {
            var list = new List<Cell>();
            string T(string k) => Main.Tr(k);
            float hullF = p.HullMax > 0 ? p.HullHp / p.HullMax : 0;
            var hullCol = hullF < 0.25f ? UiTheme.Bad : hullF < 0.5f ? UiTheme.Warn : UiTheme.Good;
            list.Add(new Cell(T("GAUGE_HULL"), $"{p.HullHp:0}/{p.HullMax:0}", hullF, hullCol,
                hullF < 0.25f ? T("GAUGE_CRITICAL") : "", hullF < 0.25f ? 2 : hullF < 0.5f ? 1 : 0));
            if (p.ShieldMax > 0)
            {
                bool down = p.Shield <= 0.5f;
                list.Add(new Cell(T("GAUGE_SHIELD"), $"{p.Shield:0}/{p.ShieldMax:0}", p.Shield / p.ShieldMax, UiTheme.Info, down ? T("GAUGE_DOWN") : "", down ? 1 : 0));
            }
            var s = p.CurrentStats;
            bool shortP = s.PowerDraw > s.PowerOutput + 0.01f && p.CapFeed <= 0;
            float use = s.PowerOutput > 0 ? s.PowerDraw / s.PowerOutput : 1;
            list.Add(new Cell(T("GAUGE_ENERGY"), $"{s.PowerDraw:0.#}/{s.PowerOutput:0.#}", Math.Min(use, 1f), shortP ? UiTheme.Bad : UiTheme.Accent,
                shortP ? T("GAUGE_SHORT") : "", shortP ? 2 : 0, p.HasCapacitor ? Capacitors.Fraction(p) : -1));
            if (p.AmmoMax > 0)
            {
                float af = (float)p.Ammo / p.AmmoMax;
                list.Add(new Cell(T("GAUGE_AMMO"), $"{p.Ammo}/{p.AmmoMax}", af, UiTheme.TextStrong.Darkened(0.1f),
                    p.Ammo == 0 ? T("GAUGE_EMPTY") : af < 0.2f ? T("GAUGE_LOW") : "", p.Ammo == 0 ? 2 : af < 0.2f ? 1 : 0));
            }
            if (p.MissileMax > 0)
            {
                float mf = (float)p.Missiles / p.MissileMax;
                list.Add(new Cell(T("GAUGE_MISSILES"), $"{p.Missiles}/{p.MissileMax}", mf, UiTheme.Warn,
                    p.Missiles == 0 ? T("GAUGE_EMPTY") : "", p.Missiles == 0 ? 1 : 0));
            }
            float cap = Heat.Cap(p.Design);
            float hf = cap > 0 ? p.Heat / cap : 0;
            if (p.Overheated || hf > 0.3f) // ısı yalnız önemliyken
                list.Add(new Cell(T("GAUGE_HEAT"), $"%{hf * 100:0}", hf, p.Overheated ? UiTheme.Bad : UiTheme.Warn.Lerp(UiTheme.Bad, Mathf.Clamp((hf - 0.5f) * 2, 0, 1)),
                    p.Overheated ? T("GAUGE_OVERHEAT") : "", p.Overheated ? 2 : hf > 0.75f ? 1 : 0));
            float kits = p.CargoOf(FieldRepair.Good);
            if (sim.Mech.RepairKitTimer > 0)
                list.Add(new Cell(T("GAUGE_KITS"), T("GAUGE_REPAIRING"), 0, UiTheme.Good, "", 0, -1, true));
            else if (kits > 0 || hullF < 0.5f)
                list.Add(new Cell(T("GAUGE_KITS") + " [" + Keybinds.Label("repair_kit") + "]", $"{kits:0}", 0, UiTheme.Good, "", kits <= 0 && hullF < 0.5f ? 1 : 0, -1, true));
            return list;
        }
    }
}
