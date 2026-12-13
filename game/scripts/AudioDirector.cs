using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Ses yönetmeni (karar 296 stilize ses, 402 kanal mikseri, 443-445 katmanlı müzik).
/// Simülasyon olaylarını (ateş, vuruş, patlama) data/audio.json eşlemesiyle sese çevirir; uzaklığa göre kısar.
/// Müzik: ortam döngüsü + aynı tempoda savaş katmanı; yakında düşman varken savaş katmanı açılır.
/// Kanallar: Master, Music, SFX, UI (Settings'teki ses düzeyleri).
/// </summary>
public partial class AudioDirector : Node
{
    public static readonly string[] Buses = { "Music", "SFX", "UI" };
    private static AudioDirector? _instance;

    private sealed record Sound(AudioStream Stream, float Volume, string Bus, int MaxPerSecond);

    private readonly Dictionary<string, Sound> _sounds = new();
    private readonly Dictionary<string, Queue<double>> _recent = new();
    private readonly List<AudioStreamPlayer> _pool = new();
    private AudioStreamPlayer? _ambient, _combat, _mining, _tension;
    private float _ambientVol, _combatVol, _tensionVol, _tensionMix;
    private float _tensionRange = 260;
    private float _hearing = 160, _combatRange = 110;
    private float _combatMix;
    private double _now;
    private readonly Dictionary<int, bool> _big = new();

    public static void EnsureBuses()
    {
        foreach (var b in Buses)
        {
            if (AudioServer.GetBusIndex(b) >= 0) continue;
            AudioServer.AddBus();
            int i = AudioServer.BusCount - 1;
            AudioServer.SetBusName(i, b);
            AudioServer.SetBusSend(i, "Master");
        }
    }

    public static void ApplyVolumes(float master, float music, float sfx, float ui)
    {
        EnsureBuses();
        void Set(string bus, float v)
        {
            int i = AudioServer.GetBusIndex(bus);
            if (i < 0) return;
            AudioServer.SetBusVolumeDb(i, v <= 0.001f ? -80 : Mathf.LinearToDb(v));
            AudioServer.SetBusMute(i, v <= 0.001f);
        }
        Set("Master", master); Set("Music", music); Set("SFX", sfx); Set("UI", ui);
    }

    /// <summary>Arayüz sesi: her yerden çağrılabilir (Paper.Button vb.).</summary>
    public static void Ui(string id) => _instance?.Play(id, 1f);

    public override void _Ready()
    {
        _instance = this;
        EnsureBuses();
        Load();
        for (int i = 0; i < 24; i++)
        {
            var p = new AudioStreamPlayer();
            AddChild(p);
            _pool.Add(p);
        }
    }

    public override void _ExitTree()
    {
        if (_instance == this) _instance = null;
    }

    private void Load()
    {
        using var f = FileAccess.Open("res://data/audio.json", FileAccess.ModeFlags.Read);
        if (f is null) return;
        using var doc = JsonDocument.Parse(f.GetAsText());
        var root = doc.RootElement;
        if (root.TryGetProperty("hearingRange", out var hr)) _hearing = hr.GetSingle();
        if (root.TryGetProperty("combatRange", out var cr)) _combatRange = cr.GetSingle();
        foreach (var s in root.GetProperty("sounds").EnumerateObject())
        {
            var stream = GD.Load<AudioStream>("res://assets/audio/" + s.Value.GetProperty("file").GetString());
            if (stream is null) continue;
            _sounds[s.Name] = new Sound(stream, s.Value.GetProperty("volume").GetSingle(),
                s.Value.GetProperty("bus").GetString() ?? "SFX", s.Value.GetProperty("maxPerSecond").GetInt32());
        }
        var music = root.GetProperty("music");
        _ambient = MusicPlayer(music.GetProperty("ambient"), out _ambientVol);
        _combat = MusicPlayer(music.GetProperty("combat"), out _combatVol);
        if (music.TryGetProperty("tension", out var tn)) _tension = MusicPlayer(tn, out _tensionVol);
        if (_sounds.TryGetValue("mining_loop", out var ml))
        {
            _mining = new AudioStreamPlayer { Stream = Looped(ml.Stream), Bus = ml.Bus, VolumeDb = ml.Volume };
            AddChild(_mining);
        }
    }

    private AudioStreamPlayer? MusicPlayer(JsonElement e, out float vol)
    {
        vol = e.GetProperty("volume").GetSingle();
        var stream = GD.Load<AudioStream>("res://assets/audio/" + e.GetProperty("file").GetString());
        if (stream is null) return null;
        var p = new AudioStreamPlayer { Stream = Looped(stream), Bus = "Music", VolumeDb = vol };
        AddChild(p);
        return p;
    }

    private static AudioStream Looped(AudioStream s)
    {
        if (s is AudioStreamWav w)
        {
            var c = (AudioStreamWav)w.Duplicate();
            c.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            c.LoopBegin = 0;
            c.LoopEnd = (int)(w.GetLength() * w.MixRate);
            return c;
        }
        return s;
    }

    /// <summary>Sesi çal; gain 0..1 (uzaklık). Saniyelik sınırı aşarsa atlar.</summary>
    public void Play(string id, float gain)
    {
        if (gain <= 0.02f || !_sounds.TryGetValue(id, out var s)) return;
        if (!_recent.TryGetValue(id, out var q)) _recent[id] = q = new Queue<double>();
        while (q.Count > 0 && _now - q.Peek() > 1.0) q.Dequeue();
        if (q.Count >= s.MaxPerSecond) return;
        q.Enqueue(_now);
        var p = _pool.FirstOrDefault(x => !x.Playing) ?? _pool.OrderBy(x => x.GetPlaybackPosition()).Last();
        p.Stream = s.Stream;
        p.Bus = s.Bus;
        p.VolumeDb = s.Volume + Mathf.LinearToDb(gain);
        p.PitchScale = 0.94f + (float)GD.RandRange(0, 0.12);
        p.Play();
    }

    /// <summary>Her karede: bu güncellemenin olaylarını sese çevir, madencilik döngüsü ve müzik katmanı.</summary>
    public void Sync(Simulation sim, NVec listener, double delta)
    {
        _now += delta;
        if (_ambient is not null && !_ambient.Playing) { _ambient.Play(); _combat?.Play(0); _tension?.Play(0); }

        foreach (var e in sim.Events)
        {
            float d = NVec.Distance(e.Position, listener);
            float gain = Mathf.Clamp(1f - d / _hearing, 0, 1);
            gain *= gain;
            switch (e.Kind)
            {
                case CombatEventKind.Fired:
                    Play(e.Type == Uzay.Sim.Data.DamageType.Energy ? "shot_energy" : "shot_kinetic", gain); break;
                case CombatEventKind.Hit when e.Type == Uzay.Sim.Data.DamageType.Explosive: Play("explosion_small", gain * 0.7f); break;
                case CombatEventKind.ShieldHit: Play("hit_shield", gain); break;
                case CombatEventKind.ShieldBreak: Play("part_break", gain * 0.9f); Play("hit_shield", gain * 1.3f); break;
                case CombatEventKind.Hit: Play("hit_hull", gain); break;
                case CombatEventKind.PartDestroyed: Play("part_break", gain); break;
                case CombatEventKind.ShipDestroyed:
                    // büyük patlamalar ağır (karar 296): yuva ve büyük gövdeler
                    bool big = _big.TryGetValue(e.ShipId, out var b) && b;
                    Play(big ? "explosion_big" : "explosion_small", MathF.Max(gain, big ? 0.35f : 0)); break;
            }
        }
        if (sim.Pickups.Count > 0) Play("pickup", 1f);

        // madencilik döngüsü
        bool mining = sim.PlayerShip?.MiningTargetId is not null && !sim.Clock.Paused;
        if (_mining is not null)
        {
            if (mining && !_mining.Playing) _mining.Play();
            else if (!mining && _mining.Playing) _mining.Stop();
        }

        // savaş katmanı: yakında düşman varsa yumuşakça açılır (karar 445)
        bool combat = sim.PlayerShip is { } p && CombatModel.FindNearestHostile(p, sim, _combatRange) is not null;
        _combatMix = Mathf.MoveToward(_combatMix, combat ? 1f : 0f, (float)delta * (combat ? 0.8f : 0.25f));
        if (_combat is not null) _combat.VolumeDb = _combatMix <= 0.01f ? -80 : _combatVol + Mathf.LinearToDb(_combatMix);
        // gerilim (görev 84): düşman yakında ama savaş menzilinde değil, ya da baskın / Kül / kapı tutma sürüyor
        bool tense = !combat && (sim.Raid is not null || sim.GateHold is not null
            || (sim.PlayerShip is { } tp && CombatModel.FindNearestHostile(tp, sim, _tensionRange) is not null));
        _tensionMix = Mathf.MoveToward(_tensionMix, tense || combat ? 1f : 0f, (float)delta * 0.4f);
        if (_tension is not null) _tension.VolumeDb = _tensionMix <= 0.01f ? -80 : _tensionVol + Mathf.LinearToDb(_tensionMix * (combat ? 0.5f : 1f));
        if (_ambient is not null) _ambient.VolumeDb = _ambientVol - 3 * _combatMix - 2 * _tensionMix;

        // bir sonraki karede yok olanların boyunu bilmek için
        _big.Clear();
        foreach (var s in sim.Ships) _big[s.Id] = s.Ai == AiKind.Nest || s.Design.Radius > 4.5f;
    }
}
