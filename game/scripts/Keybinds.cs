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
    /// <summary>
    /// Tuş düzeni sürümü. 2 (v0.44, kullanıcı 13.12 18:59Z): en çok kullanılan eylemler sol elde, WASD çevresinde
    /// (Q E R T F G Z X C V B, 1-5, Tab). Eski düzenle kaydedilmiş atamalar bir kez sıfırlanır.
    /// </summary>
    public const int Layout = 2;

    public static readonly (string Action, Key Default)[] Actions =
    {
        // uçuş
        ("thrust", Key.W), ("reverse", Key.S), ("strafe_left", Key.A), ("strafe_right", Key.D),
        // sol el: savaş ve sık kullanılanlar
        ("mine", Key.F), ("pause", Key.Space), ("map", Key.Tab), ("fire_mode", Key.Q), ("power", Key.E), ("repair_kit", Key.R),
        ("subsystem", Key.T), ("fleet", Key.G), ("scan", Key.Z), ("fleet_focus", Key.X), ("capture", Key.C), ("rally", Key.V), ("workshop", Key.B),
        ("ability_barrage", Key.Key1), ("ability_shield_wall", Key.Key2), ("ability_evasive", Key.Key3), ("overdrive", Key.Key4), ("missile_type", Key.Key5),
        // sağ el: seyrek kullanılanlar ve paneller
        ("speed1", Key.Key6), ("speed2", Key.Key7), ("speed3", Key.Key8), ("speed4", Key.Key9), ("empire", Key.Key0),
        ("trade", Key.Y), ("crew", Key.U), ("captain", Key.I), ("fleet_recall", Key.O), ("ransom", Key.P),
        ("ping", Key.H), ("jump", Key.J), ("codex", Key.K), ("outpost", Key.L), ("notifications", Key.N), ("fleet_retreat", Key.M),
        ("scrap", Key.Delete), ("jettison", Key.Backspace), ("camera_reset", Key.Home),
        ("help", Key.F1), ("research", Key.F2), ("debug_lines", Key.F3), ("quests", Key.F4), ("beacon", Key.F5), ("language", Key.F6), ("call_pirate", Key.F7),
        ("cheats", Key.F8), ("sandbox", Key.F9), ("photo", Key.F10),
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

    /// <summary>Bu açılışta tuşlar yeni düzene sıfırlandı (oyuncuya bir kez söylenir).</summary>
    public static bool LayoutReset { get; set; }

    public static string Label(string action) => OS.GetKeycodeString(Get(action));

    public static void Load(ConfigFile cfg)
    {
        // eski düzenle kaydedilmiş tuşlar yeni varsayılanları ezmesin: düzen sürümü değiştiyse bir kez sıfırla
        if ((int)cfg.GetValue("keys", "_layout", 1) != Layout) { ResetDefaults(); LayoutReset = true; return; }
        foreach (var (a, _) in Actions)
        {
            var v = (int)cfg.GetValue("keys", a, (int)Get(a));
            if (v > 0 && (Key)v != Key.Escape) Map[a] = (Key)v;
        }
    }

    public static void Save(ConfigFile cfg)
    {
        cfg.SetValue("keys", "_layout", Layout);
        foreach (var (a, _) in Actions) cfg.SetValue("keys", a, (int)Get(a));
    }
}
