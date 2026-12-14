using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Bulutta tayfa filmi (14.12, kullanıcı isteği): "-- --autopilot --crew-demo --clean --film=near|far".
/// near: amiral filosundaki zırhlıya yakın kamera, korsan baskını (tayfa mermi/enerji taşır, yangın söndürür), ortada 0,5× yavaş çekim.
/// far: aynı gemiden başlayıp taktik görünüme uzaklaşır (iç düzen çatı altında kapanır, filo görünür).
/// </summary>
public partial class Main
{
    private string? _film;
    private Uzay.Sim.Flight.Ship? _filmShip;
    private double _filmT;

    private void FilmSetup(Uzay.Sim.Flight.Ship ship)
    {
        var arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--film="));
        if (arg is null || Session.Data is not { } data) return;
        _film = arg["--film=".Length..];
        _filmShip = ship;
        ShipDesign? D(string id) => data.Blueprints.FirstOrDefault(b => b.Id == id) is { } bp ? ShipBuilder.Build(bp, data.Catalog, data.Build).Design : null;
        // korsan baskını: silahlar ateşlesin, tayfa taşısın, isabet yangın çıkarsın
        var ids = _film == "far" ? new[] { "pirate_raider", "pirate_raider", "pirate_brute", "pirate_raider", "pirate_brute", "pirate_raider" } : new[] { "pirate_raider", "pirate_raider", "pirate_brute" };
        for (int i = 0; i < ids.Length; i++)
            if (D(ids[i]) is { } pd)
            {
                float a = 0.9f + i * 0.35f;
                var s = _sim.Spawn(pd, ship.Position + new NVec(Mathf.Cos(a), Mathf.Sin(a)) * (95f + i * 6f), a + Mathf.Pi, 1, Uzay.Sim.AI.AiKind.Pirate);
                s.SurrenderRolled = true;
            }
        if (_film == "far") // filo görünümü için eşlik gemileri
            foreach (var id in new[] { "heavy_frigate", "heavy_frigate", "strike_destroyer", "heavy_cruiser" })
                if (D(id) is { } fd) Uzay.Sim.World.Fleet.Add(_sim, fd, ship.Position + new NVec(-20, 25), Player?.Style ?? "");
        // gemi dursun ki kamera sakin kalsın
        ship.Order = Uzay.Sim.AI.FleetOrder.Escort;
    }

    /// <summary>Film kamerası. Döner: kamerayı bu kare film yönetti mi.</summary>
    private bool FilmCamera(double delta)
    {
        if (_film is null || _filmShip is not { } s) return false;
        _filmT += delta;
        var pos = Units.ToPixels(s.Position);
        float z;
        if (_film == "near")
        {
            // 0-9 sn normal, 9-17 sn 0,5× yavaş çekim, sonra normal; kamera gemi boyunca yavaşça kayar
            _sim.Clock.Speed = _filmT >= 9 && _filmT < 17 ? 0.5 : 1.0;
            float half = s.Design.Radius * 0.55f;
            float k = Mathf.Sin((float)_filmT * 0.22f);
            pos += Units.ToPixels(Uzay.Sim.Flight.FlightModel.Rotate(new NVec(half * k, 0), s.Angle));
            z = 5.2f;
        }
        else
        {
            float u = Mathf.Clamp(((float)_filmT - 3f) / 15f, 0f, 1f);
            u = u * u * (3 - 2 * u);
            z = Mathf.Exp(Mathf.Lerp(Mathf.Log(2.6f), Mathf.Log(0.2f), u));
        }
        _camera.Set(pos, z);
        return true;
    }
}
