using Godot;
using Uzay.Game;
using Uzay.Sim;
using System.Runtime.CompilerServices;
namespace SpaceNext;

public static partial class Hooks
{
    const string PerfFile = "user://space-performance.cfg";
    static readonly FrameBudget budget = new();
    static bool automatic = true, render, trace;
    static ulong previous;
    static string[]? arguments;
    public static string[] Args() => arguments ??= OS.GetCmdlineUserArgs();
    public static bool HasDisplay() => render;
    static int Level => budget.Level;

    public static void InitPerformance()
    {
        render = DisplayServer.GetName() != "headless";
        trace = Args().Contains("--perf-log");
        using var cfg = new ConfigFile();
        automatic = cfg.Load(PerfFile) != Error.Ok ||
                    cfg.GetValue("display", "adaptive", true).AsBool();
        previous = 0;
        budget.Reset();
    }

    public static void PerfOption(VBoxContainer container)
    {
        bool tr = TranslationServer.GetLocale().StartsWith("tr");
        var box = new CheckButton {
            Name = "AdaptiveEffects",
            Text = tr ? "Otomatik efekt ayarı (60 FPS)" : "Adaptive effects (60 FPS)",
            TooltipText = tr
                ? "FPS düştüğünde ışık, parçacık ve parlama yükünü geçici olarak azaltır.\nÇözünürlük ve simülasyon hızı korunur."
                : "Temporarily reduces lights, particles and glow when frames slow down.\nResolution and simulation speed stay unchanged.",
            ButtonPressed = automatic
        };
        container.AddChild(box);
        box.Toggled += enabled => {
            automatic = enabled;
            budget.Reset();
            previous = 0;
            using var cfg = new ConfigFile();
            cfg.SetValue("display", "adaptive", enabled);
            if (cfg.Save(PerfFile) != Error.Ok)
                GD.PushWarning("SpaceGame: performance setting could not be saved.");
        };
    }

    public static void Frame(Simulation? sim)
    {
        if (!render || !automatic || sim == null) { previous = 0; return; }
        ulong now = Time.GetTicksUsec();
        var prior = previous;
        previous = now;
        if (prior == 0) return;
        int before = Level;
        budget.Sample((now - prior) * .001);
        if (trace && before != Level)
            GD.Print($"[Adaptive] level={Level} frame={Engine.GetProcessFrames()}");
    }

    // Keep user settings intact. These bounds only affect the renderer.
    public static int EffectsQuality(int q) => Level > 0 ? Math.Min(1, q) : q;
    public static int EngineCount(int count) => Level == 0 ? count : Math.Min(count, Level == 1 ? 5 : 2);
    public static int LightCount(int count) => Level == 0 ? count : Math.Min(count, Level == 1 ? 10 : 5);
    public static int TrailCap(int count) => Level == 0 ? count : Math.Min(count, Level == 1 ? 1100 : 720);
    public static float Emission(float ratio) => Level == 0 ? ratio : Math.Min(ratio, Level == 1 ? .75f : .5f);
    public static bool Glow(bool on) => on && Level < 2;
    public static bool Warp(bool on) => on && Level < 2;
    public static bool ShowWarp(bool active) => active && Level < 2;

    // Ship IDs can be reused across saves. Check the actual object, then retain all per-frame
    // ownership, hostility and livery work even when no view is added or removed.
    public static bool ViewsCurrent(Simulation sim, Dictionary<int, ShipView> views)
    {
        var list = sim.Ships;
        if (views.Count != list.Count) return false;
        for (int i = 0; i < list.Count; ++i) {
            var ship = list[i];
            if (!views.TryGetValue(ship.Id, out var view) || !ReferenceEquals(view.Ship, ship)) return false;
        }
        return true;
    }

    sealed class HudClock
    {
        public ulong Next;
        public object? Player, System;
        public bool Detail, Photo, Visible;
        public int Density;
        public int? Target;
    }
    static readonly ConditionalWeakTable<Main,HudClock> hudClocks = new();
    public static bool StatsDue(Main main, Simulation sim, bool detail, bool photo, Label label)
    {
        var c = hudClocks.GetOrCreateValue(main);
        var player = sim.PlayerShip;
        var targetId = player?.CurrentTargetId;
        var now = Time.GetTicksUsec();
        bool visible = label.Visible;
        if (now < c.Next && c.Detail == detail && c.Density == Settings.HudDensity &&
            ReferenceEquals(c.Player, player) && ReferenceEquals(c.System, sim.CurrentSystem) &&
            c.Target == targetId && c.Photo == photo && c.Visible == visible) return false;
        c.Detail = detail;
        c.Density = Settings.HudDensity;
        c.Player = player;
        c.System = sim.CurrentSystem;
        c.Target = targetId;
        c.Photo = photo;
        c.Visible = visible;
        c.Next = now + 65000;
        return true;
    }

    // Only cache path lookups, never bypass a ShipArt.Clear (including a mod reload).
    static readonly Dictionary<(string kind, string id, string style), ShipArt.Entry?> styles = new();
    static readonly Dictionary<(string family, int frame), string> framesByFamily = new();
    public static bool FindStyle(string kind, string id, string style, out ShipArt.Entry? result)
        => styles.TryGetValue((kind, id, style), out result);
    public static ShipArt.Entry? RememberStyle(ShipArt.Entry? result, string kind, string id, string style)
        => styles[(kind, id, style)] = result;
    public static void ClearStyles() { styles.Clear(); framesByFamily.Clear(); }
    public static Texture2D? FxFrame(string family, int frame)
    {
        int i = Math.Clamp(frame, 0, 3);
        return family switch {
            "explosion" => Art("fx", i),
            "smoke" => Art("fx", 4+i),
            "shield" => Art("fx", 8+i),
            "armor_spark" => Art("fx", 12+i),
            "selection_ring" => Art("glow", 12),
            "notification_glint" => Art("glow", 13),
            "damage_vignette" => Art("glow", 14),
            _ => Art("glow", 4+i)
        };
    }
}

public static partial class Hooks
{
    // In very dense formations keep the original closed exterior on ordinary
    // NPCs instead of drawing their full room interiors below a translucent roof.
    public static float FleetRoof(float normal, ShipView v, float zoom)
    {
        if (capturing || (pilotCover && v.IsPlayer)) return 1f;
        if(v.Ship is {} craft && (HasFleetArt(craft.Design)||RaiderHull(craft)) &&
           (Godot.Input.IsKeyPressed(Key.F11) || pilotCover))return 1f;
        if (Level < 2 || !crowd || normal >= 1 || zoom >= 1.19f || ShipView.ShowDebug ||
            NeedFull(v) || v.Ship is not {} s || s.Leader || s.Elite || s.Disabled ||
            s.Destroyed || s.HullHp < .65f * s.HullMax) return normal;
        float cover = Mathf.SmoothStep(1.19f, 1.045f, zoom);
        return MathF.Max(normal, MathF.Round(cover * 12) / 12);
    }
}
