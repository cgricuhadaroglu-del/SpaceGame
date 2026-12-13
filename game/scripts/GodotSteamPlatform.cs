using Godot;
using Uzay.Sim.Platform;

namespace Uzay.Game;

/// <summary>
/// GodotSteam (https://godotsteam.com) eklentisi kuruluysa Engine'de "Steam" tekili olur; bu sınıf ona
/// dinamik çağrıyla bağlanır, böylece eklenti olmadan da derlenir. Steam yoksa / başlatılamazsa
/// Create() NullPlatform döndürür. Başlatma: steamInitEx(); her karede run_callbacks Main'den.
/// Not: Steam App ID gelene dek demo/tam sürümde Steam kapalıdır (--steam ya da steam_appid.txt ile denenir).
/// </summary>
public sealed class GodotSteamPlatform : IPlatform
{
    private readonly GodotObject _steam;
    private GodotSteamPlatform(GodotObject steam) => _steam = steam;

    public string Name => "steam";
    public bool Available => true;

    public static IPlatform Create()
    {
        if (!Engine.HasSingleton("Steam")) return new NullPlatform();
        var steam = Engine.GetSingleton("Steam");
        try
        {
            var res = steam.Call("steamInitEx");
            // steamInitEx sözlük döndürür: {status: 0 = tamam, verbal: "..."}
            if (res.VariantType == Variant.Type.Dictionary && res.AsGodotDictionary().TryGetValue("status", out var st) && st.AsInt32() != 0)
            {
                GD.PushWarning($"[Uzay] Steam başlatılamadı: {res}");
                return new NullPlatform();
            }
            return new GodotSteamPlatform(steam);
        }
        catch (System.Exception e)
        {
            GD.PushWarning($"[Uzay] Steam bağlanamadı: {e.Message}");
            return new NullPlatform();
        }
    }

    public void Tick() => _steam.Call("run_callbacks");
    public void UnlockAchievement(string apiName) => _steam.Call("setAchievement", apiName);
    public void SetStat(string apiName, int value) => _steam.Call("setStatInt", apiName, value);
    public void Store() => _steam.Call("storeStats");
}
