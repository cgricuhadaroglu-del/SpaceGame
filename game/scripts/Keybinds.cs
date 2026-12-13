using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Tam tuş atama (karar 383, profil yok). Eylem adı → tuş; user://settings.cfg [keys] bölümünde.
/// Esc sabittir (menü), atanamaz. Aynı tuş iki eyleme verilirse eski eylemden alınır.
/// </summary>
public static class Keybinds
{
    public static readonly (string Action, Key Default)[] Actions =
    {
        ("thrust", Key.W), ("reverse", Key.S), ("strafe_left", Key.A), ("strafe_right", Key.D),
        ("mine", Key.F), ("pause", Key.Space), ("map", Key.M), ("jump", Key.J), ("trade", Key.T),
        ("workshop", Key.B), ("codex", Key.K), ("fleet", Key.G), ("speed1", Key.Key1), ("speed2", Key.Key2),
        ("speed3", Key.Key3), ("speed4", Key.Key4), ("language", Key.L), ("call_pirate", Key.P),
        ("debug_lines", Key.F3), ("sandbox", Key.F9), ("capture", Key.C), ("scrap", Key.X), ("fleet_retreat", Key.R), ("fleet_recall", Key.V), ("scan", Key.Z), ("photo", Key.F10), ("notifications", Key.N),
        ("power", Key.E), ("ping", Key.Q), ("repair_kit", Key.H), ("fleet_focus", Key.U), ("ransom", Key.O), ("captain", Key.I), ("overdrive", Key.Y),
        ("subsystem", Key.Tab), ("outpost", Key.Key5), ("help", Key.F1), ("camera_reset", Key.Home), ("research", Key.F2),
        ("ability_barrage", Key.Key6), ("ability_shield_wall", Key.Key7), ("ability_evasive", Key.Key8), ("beacon", Key.Key9), ("empire", Key.Key0), ("quests", Key.F4), ("cheats", Key.F8),
    };

    private static readonly Dictionary<string, Key> Map = Actions.ToDictionary(a => a.Action, a => a.Default);

    public static Key Get(string action) => Map.TryGetValue(action, out var k) ? k : Key.None;

    public static bool Is(InputEventKey e, string action) => e.Keycode == Get(action) || (e.Keycode == Key.None && e.PhysicalKeycode == Get(action));

    public static bool Held(string action) => Input.IsKeyPressed(Get(action));

    /// <summary>Atama; Esc reddedilir. Çakışan eylem tuşsuz kalmasın diye eski tuşla takas edilir.</summary>
    public static bool Set(string action, Key key)
    {
        if (key == Key.Escape || !Map.ContainsKey(action)) return false;
        var old = Map[action];
        foreach (var other in Map.Where(kv => kv.Value == key && kv.Key != action).Select(kv => kv.Key).ToList())
            Map[other] = old; // takas
        Map[action] = key;
        return true;
    }

    public static void ResetDefaults()
    {
        foreach (var (a, d) in Actions) Map[a] = d;
    }

    public static string Label(string action) => OS.GetKeycodeString(Get(action));

    public static void Load(ConfigFile cfg)
    {
        foreach (var (a, _) in Actions)
        {
            var v = (int)cfg.GetValue("keys", a, (int)Get(a));
            if (v > 0 && (Key)v != Key.Escape) Map[a] = (Key)v;
        }
    }

    public static void Save(ConfigFile cfg)
    {
        foreach (var (a, _) in Actions) cfg.SetValue("keys", a, (int)Get(a));
    }
}
