using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.World;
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
    /// <summary>Hikâye sessizliği: açıkken müzik katmanları kısılır (Main her karede ayarlar).</summary>
    public static bool Hush;
    private float _hushMix;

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
    private readonly Dictionary<int, bool> _special = new();
    private readonly List<(float Dist, float Gain, CombatEvent E)> _shots = new();
    private readonly Queue<(double T, int N)> _farShots = new();
    private int _farSum;
    private float _murmurMix, _murmurVol;
    private AudioStreamPlayer? _murmur;
    private readonly Dictionary<string, Uzay.Sim.Data.PartDef?> _weaponDefs = new();

    /// <summary>Ateş olayının silah tanımı (kimliğe göre önbellekli).</summary>
    private Uzay.Sim.Data.PartDef? WeaponDef(Simulation sim, CombatEvent e)
    {
        if (e.WeaponId.Length == 0) return null;
        if (_weaponDefs.TryGetValue(e.WeaponId, out var d)) return d;
        d = sim.FindShip(e.ShipId) is { } sh && e.PartIndex >= 0 && e.PartIndex < sh.Design.Parts.Count ? sh.Design.Parts[e.PartIndex].Def : null;
        if (d is not null && d.Id == e.WeaponId) _weaponDefs[e.WeaponId] = d;
        return d;
    }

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
        foreach (var child in GetChildren())
            if (child is AudioStreamPlayer voice) { voice.Stop(); voice.Stream = null; }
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
        if (_sounds.TryGetValue("battle_murmur", out var bm))
        {
            _murmur = new AudioStreamPlayer { Stream = Looped(bm.Stream), Bus = bm.Bus, VolumeDb = bm.Volume };
            _murmurVol = bm.Volume;
            AddChild(_murmur);
        }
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
    public void Play(string id, float gain) => Play(id, gain, 0.94f + (float)GD.RandRange(0, 0.12));

    public void Play(string id, float gain, float pitch)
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
        p.PitchScale = pitch;
        p.Play();
    }

    /// <summary>Her karede: bu güncellemenin olaylarını sese çevir, madencilik döngüsü ve müzik katmanı.</summary>
    public void Sync(Simulation sim, NVec listener, double delta)
    {
        _now += delta;
        if (_ambient is not null && !_ambient.Playing) { _ambient.Play(); _combat?.Play(0); _tension?.Play(0); }

        // yakın öncelik (karar 530): ateş sesleri uzaklığa göre sıralanır, en yakın birkaçı tek tek çalar, uzaktakiler uğultuya karışır
        _shots.Clear();
        int far = 0;
        foreach (var e in sim.Events)
        {
            float d = NVec.Distance(e.Position, listener);
            float gain = Mathf.Clamp(1f - d / _hearing, 0, 1);
            gain *= gain;
            switch (e.Kind)
            {
                case CombatEventKind.Fired:
                    if (gain <= 0.02f) { if (d < _hearing * 4) far++; break; }
                    _shots.Add((d, gain, e));
                    break;
                case CombatEventKind.Hit when e.Type == Uzay.Sim.Data.DamageType.Explosive: Play("explosion_small", gain * 0.7f); break;
                case CombatEventKind.ShieldHit: Play("hit_shield", gain); break;
                case CombatEventKind.ShieldBreak: Play("part_break", gain * 0.9f); Play("hit_shield", gain * 1.3f); break;
                case CombatEventKind.Hit: Play("hit_hull", gain); break;
                case CombatEventKind.PartDestroyed: Play("part_break", gain); break;
                case CombatEventKind.ShipDestroyed:
                    // boyuta göre patlama (karar 529): küçük / büyük / dev; yuva, amiral gemisi ve savaş ağası özel an
                    bool special = _special.TryGetValue(e.ShipId, out var sp) && sp;
                    var cue = SoundPick.Explosion(e.SizeClass, e.Radius, special);
                    Play(cue.Id, MathF.Min(1.3f, MathF.Max(gain, SoundPick.MinGain(cue.Id, special)) * cue.Gain), cue.Pitch + (float)GD.RandRange(-0.03, 0.03));
                    break;
            }
        }
        _shots.Sort((a, b) => a.Dist.CompareTo(b.Dist));
        for (int i = 0; i < _shots.Count; i++)
        {
            var (_, gain, e) = _shots[i];
            if (i >= SoundPick.NearShotsPerFrame) { far++; continue; }
            var def = WeaponDef(sim, e);
            if (def is null) { Play(e.Type == Uzay.Sim.Data.DamageType.Energy ? "shot_energy" : "shot_kinetic", gain); continue; }
            var c = SoundPick.Weapon(def);
            Play(c.Id, MathF.Min(1.2f, gain * c.Gain), c.Pitch + (float)GD.RandRange(-0.04, 0.04));
        }
        _farShots.Enqueue((_now, far));
        _farSum += far;
        while (_farShots.Count > 0 && _now - _farShots.Peek().T > 1.0) _farSum -= _farShots.Dequeue().N;
        float murmur = SoundPick.Murmur(_farSum);
        _murmurMix = Mathf.MoveToward(_murmurMix, murmur, (float)delta * 0.6f);
        if (_murmur is not null)
        {
            if (_murmurMix > 0.02f && !_murmur.Playing) _murmur.Play();
            else if (_murmurMix <= 0.02f && _murmur.Playing) _murmur.Stop();
            _murmur.VolumeDb = _murmurVol + Mathf.LinearToDb(MathF.Max(0.001f, _murmurMix));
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
        // ihanet sahnesi: savaş ve gerilim katmanları susar, yalnız kısık ortam kalır
        _hushMix = Mathf.MoveToward(_hushMix, Hush ? 1f : 0f, (float)delta * 0.5f);
        if (_hushMix > 0.01f)
        {
            if (_combat is not null) _combat.VolumeDb = Mathf.Lerp(_combat.VolumeDb, -80f, _hushMix);
            if (_tension is not null) _tension.VolumeDb = Mathf.Lerp(_tension.VolumeDb, -80f, _hushMix);
            if (_ambient is not null) _ambient.VolumeDb -= 9f * _hushMix;
        }

        // bir sonraki karede yok olanların boyunu bilmek için
        _special.Clear();
        foreach (var s in sim.Ships) _special[s.Id] = s.Ai == AiKind.Nest || s.EliteTrait == 4 || s.Id == sim.PlayerShipId || (s.Elite && s.Design.Hull.SizeClass >= 2);
    }
}
