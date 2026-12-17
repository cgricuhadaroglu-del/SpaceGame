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
        FlightConsole.Attach(_info, _stats, _bar, _actionBar, _speedBar, _toast, _nearbyPanel);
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

        public override void _Draw() =>
            FlightConsole.Draw(this, Main._sim, Bottom, Main._ctxPrompt);
    }
}
