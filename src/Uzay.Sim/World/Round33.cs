using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Tayfa rolü: taşıyıcı mermi/enerji getirir, tamirci yangın söndürür ve onarır, topçu silahın başında durur.</summary>
public enum CrewRole { Hauler, Engineer, Gunner }

/// <summary>Amiral gemisinin adlı tayfası (kayıtta kalır): isim, rol, deneyim ve yaptığı iş sayaçları.</summary>
public sealed class CrewMember
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public CrewRole Role { get; set; }
    // Null keeps older saves and automatic roles on the default schedule.
    public CrewOrders? Orders { get; set; }
    public SkillTree Skills { get; set; } = new();
    public float Xp { get; set; }
    public int Hauls { get; set; }
    public int Repairs { get; set; }
    public int Fires { get; set; }
    public int Shots { get; set; }
    public int JoinDay { get; set; }
    [JsonIgnore] public int Level => Roster.LevelOf(Xp);
}

/// <summary>Gemide fiziksel dolaşan tayfa (kayıtsız): hücre konumu, görev, taşıdığı yük.</summary>
public sealed class CrewAgent
{
    public Vector2 Pos, Dest;
    /// <summary>0 boşta, 1 ikmal, 2 teslimat, 3 onarım, 4 görev yeri, 5 ambar yolunda, 6 üretime taşıyor.</summary>
    public int Task;
    internal Manufacturing.Shipment? Freight;
    public int Part = -1, Source = -1;
    /// <summary>0 yok, 1 mermi, 2 enerji, 3 füze, 4 üretim malzemesi.</summary>
    public int Carry;
    public float Wait;
    public CrewRole Role;
    /// <summary>Roster'daki kimlik (yalnız amiral gemisi), yoksa -1.</summary>
    public int Member = -1;
    /// <summary>Kalan yol noktaları (koridorları yeğleyen yol); yüz yönü çizim için.</summary>
    public List<Vector2>? Path;
    public int PathAt;
    public Vector2 Facing = new(1, 0);
    public float Walk;
}

/// <summary>
/// Tek tek mürettebat (tur 33, kullanıcı 18:59Z ve 19:01Z: "tayfa tek tek gemi elemanı olsun, gemide görünsün").
/// Amiral gemisinin tayfası adlıdır (Mech.Roster), seviye atlar; yakın gemilerde adsız fiziksel tayfa dolaşır.
/// Fiziksel tayfa taşımayı gerçekten yapar: kaynaktan (reaktör/ambar/mühimmat) silaha yürür, her teslimat tamponu doldurur.
/// Uzak ve kalabalık gemiler eski soyut havuzu kullanır (C11). Tavan: gemi başına MaxPerShip, toplam MaxTotal.
/// </summary>
public static class Roster
{
    public const int MaxNamed = 16, MaxPerShip = 8, MaxTotal = 72, MaxLevel = 5;
    public const float XpHaul = 1f, XpRepair = 3f, XpFire = 4f, XpShot = 0.15f;
    public const float GunnerBonus = 0.04f, HaulBonus = 0.1f, EngineerBonus = 0.12f, LossChance = 0.25f;
    public const float WorkTime = 1.6f;

    public static readonly string[] First = { "Aras", "Belen", "Cemre", "Deniz", "Ekin", "Feza", "Göktuğ", "Hazal", "Ilgaz", "Jale", "Kaan", "Lale", "Mete", "Nehir", "Orhun", "Pelin", "Rüzgar", "Selin", "Tuna", "Umay", "Volkan", "Yağız", "Zerrin", "Asya", "Bora", "Çınar", "Doruk", "Elif", "Fırat", "Güneş" };
    public static readonly string[] Last = { "Akın", "Balkan", "Candan", "Demir", "Erdem", "Fidan", "Güven", "Hancı", "Işık", "Kaya", "Lodos", "Meriç", "Nazlı", "Oral", "Poyraz", "Sancak", "Tekin", "Uçar", "Vural", "Yıldız", "Zorlu", "Aydın", "Bulut", "Çelik", "Doğan" };
    public static readonly string[] RoleKeys = { "CREW_ROLE_HAULER", "CREW_ROLE_ENGINEER", "CREW_ROLE_GUNNER" };

    public static int LevelOf(float xp) => Math.Min(MaxLevel, 1 + (int)MathF.Sqrt(MathF.Max(0, xp) / 20f));
    public static float XpFor(int level) => 20f * (level - 1) * (level - 1);

    public static string NameOf(int seed, int n)
    {
        uint h = unchecked((uint)(seed * 7919 + n * 104729));
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return First[h % (uint)First.Length] + " " + Last[(h / 31) % (uint)Last.Length];
    }

    /// <summary>Geminin fiziksel tayfa sayısı: koşucu sayısından, tavanlı.</summary>
    public static int CountFor(ShipDesign d, bool flagship) =>
        Math.Clamp((int)MathF.Round(Logistics.For(d).Runners), 2, flagship ? MaxNamed : MaxPerShip);

    private static CrewRole DefaultRole(int i) => (i % 4) switch { 1 => CrewRole.Engineer, 3 => CrewRole.Gunner, _ => CrewRole.Hauler };

    /// <summary>Amiral gemisinin adlı kadrosunu gemiye göre tamamlar (eksikse yeni tayfa katılır).</summary>
    public static void Sync(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return;
        var m = sim.Mech;
        int want = CountFor(p.Design, true);
        // yoldaş Nehir Dal (hikâye bayrağı "nehir_aboard"): kadro dışı adlı seyir subayı; bayrak kalkınca gemiden ayrılır
        bool nehir = NehirAboard(sim);
        if (nehir && m.Roster.All(c => c.Id != NehirId)) m.Roster.Add(new CrewMember { Id = NehirId, Name = "Nehir Dal", Role = CrewRole.Engineer, JoinDay = sim.Day });
        if (!nehir) m.Roster.RemoveAll(c => c.Id == NehirId);
        while (m.Roster.Count(c => c.Id != NehirId) < want)
        {
            int id = ++m.RosterSerial;
            m.Roster.Add(new CrewMember { Id = id, Name = NameOf(sim.Galaxy.Seed, id), Role = DefaultRole(m.Roster.Count), JoinDay = sim.Day });
        }
    }

    public const int NehirId = 900001;
    /// <summary>Nehir gemideyken atlama ve tarama süresi çarpanı (seyir subayı).</summary>
    public const float NehirFactor = 0.9f;
    public static bool NehirAboard(Simulation sim) => MainStory.HasFlag(sim, "nehir_aboard");
    public static float NavFactor(Simulation sim) => NehirAboard(sim) ? NehirFactor : 1f;

    public static CrewMember? Member(Simulation sim, int id)
    {
        if(id>=0)foreach(var c in sim.Mech.Roster)if(c.Id==id)return c;
        return null;
    }

    public static void SetRole(Simulation sim, int id, CrewRole role)
    {
        if (Member(sim, id) is not { } c) return;
        c.Role = role;
        SetOrders(sim, id, null);
    }

    public static void SetOrders(Simulation sim, int id, CrewOrders? orders)
    {
        if (Member(sim, id) is not { } c) return;
        c.Orders = orders;
        if (sim.PlayerShip?.Agents is { } list)
            foreach (var a in list) if (a.Member == id)
            {
                if (sim.PlayerShip.CrewLog is { } log) Drop(log, a);
                a.Role = c.Role;
                a.Task = 0; a.Part = a.Source = -1; a.Carry = 0;
                a.Wait = 0; a.Path = null; a.Dest = a.Pos;
            }
    }

    public static CrewRole CycleRole(Simulation sim, int id)
    {
        if (Member(sim, id) is not { } c) return CrewRole.Hauler;
        SetRole(sim, id, (CrewRole)(((int)c.Role + 1) % 3));
        return c.Role;
    }

    private static void Credit(Simulation sim, CrewAgent a, float xp, int kind)
    {
        if (Member(sim, a.Member) is not { } c) return;
        int before = c.Level;
        c.Xp += xp*(1+.06f*sim.Mech.CommandSkills[10]+.08f*c.Skills[10]+(kind==3?.35f*c.Skills[14]:0));
        if (kind == 0) c.Hauls++; else if (kind == 1) c.Repairs++; else if (kind == 2) c.Fires++; else c.Shots++;
        if (c.Level > before) sim.Mech.LastCrewLevel = $"{c.Name}|{c.Level}";
    }

    // ------------------------------------------------------------ fiziksel tayfa

    /// <summary>Bu gemide fiziksel tayfa var mı (yoksa soyut havuz). Yakın ve tavan içindeyse kurulur.</summary>
    public static bool Active(Simulation sim, Ship s)
    {
        if (s.Agents is not null) return true;
        if (s.Ai == AiKind.Drone || s.Design.Parts.Count == 0) return false;
        bool flag = s.Id == sim.PlayerShipId;
        if (!flag)
        {
            if (sim.PlayerShip is not { } p || Vector2.DistanceSquared(p.Position, s.Position) > 160f * 160f) return false;
            if (sim.Mech.AgentCount + MaxPerShip > MaxTotal) return false;
        }
        Create(sim, s, flag);
        return true;
    }

    private static void Create(Simulation sim, Ship s, bool flag)
    {
        if (flag) Sync(sim);
        int n = CountFor(s.Design, flag);
        var list = new List<CrewAgent>(n);
        if (s.CrewLog?.Incoming is { } pending) Array.Clear(pending);
        s.Agents = list; // HomeOf sayıyı buradan değil parametreden alır; liste aşağıda dolar
        for (int i = 0; i < n; i++)
        {
            var a = new CrewAgent { Pos = HomeOf(s, i, n), Role = DefaultRole(i) };
            if (flag && i < sim.Mech.Roster.Count) { a.Member = sim.Mech.Roster[i].Id; a.Role = sim.Mech.Roster[i].Role; }
            a.Dest = a.Pos;
            list.Add(a);
        }
        s.Agents = list;
        sim.Mech.AgentCount += n;
    }

    // Part order breaks ties. Only index the immutable build, never HP, stock,
    // reservations, door reachability or the player's current assignments.
    private sealed class Workplaces
    {
        public readonly int[] Bunks, Consumers, Guns;
        public Workplaces(ShipDesign design)
        {
            List<int> bunks = [], consumers = [], guns = [];
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var d = design.Parts[i].Def;
                if (Logistics.IsQuarters(d) || d.Category == PartCategory.Bridge) bunks.Add(i);
                if (CrewDispatch.Consumer(d)) consumers.Add(i);
                if (d.IsGun && d.FireRate > 0) guns.Add(i);
            }
            Bunks = bunks.ToArray();
            Consumers = consumers.ToArray();
            Guns = guns.ToArray();
        }
    }

    private static readonly ConditionalWeakTable<ShipDesign, Workplaces> Places = new();
    private static Workplaces For(ShipDesign design) => Places.GetValue(design, static d => new(d));

    /// <summary>
    /// Tayfanın yatağı (v0.48): tayfa yaşam odalarına KAPASİTEYE göre dağılır (2×2 oda 6, 3×3 oda 13 kişi; köprü 2 kişi),
    /// oda içinde de ayrı noktalara yerleşir. Oda yoksa köprü, o da yoksa gövde ortası. Yıkılan oda sayılmaz.
    /// Önceden herkes ilk yaşam odasına yığılıyordu.
    /// </summary>
    public static Vector2 HomeOf(Ship s, int index, int count)
    {
        var parts = s.Design.Parts;
        float total = 0;
        var bunks = For(s.Design).Bunks;
        foreach (int i in bunks) total += Berths(s, i);
        if (total <= 0 || count <= 0)
        {
            var c = new Vector2(s.Design.Hull.Width / 2f, s.Design.Hull.Height / 2f);
            return c + new Vector2((index % 3 - 1) * 0.3f, (index / 3 % 3 - 1) * 0.3f);
        }
        // kapasite payı: i. tayfa, toplam yatak şeridinde (i + 0,5) / sayı noktasındaki odaya düşer
        float t = (index + 0.5f) / count * total, acc = 0;
        foreach (int i in bunks)
        {
            float cap = Berths(s, i);
            if (cap <= 0) continue;
            if (t < acc + cap || acc + cap >= total - 0.001f)
            {
                // odadaki sırası ve odaya düşen kişi sayısı
                int first = (int)MathF.Ceiling(acc / total * count - 0.5f), last = (int)MathF.Ceiling((acc + cap) / total * count - 0.5f);
                int m = Math.Max(1, last - first), k = Math.Clamp(index - first, 0, m - 1);
                var pp = parts[i];
                int cols = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(m * pp.W / MathF.Max(0.5f, pp.H))));
                int rows = (m + cols - 1) / cols;
                float sx = MathF.Max(0, pp.W - 0.7f), sy = MathF.Max(0, pp.H - 0.7f);
                float fx = cols == 1 ? 0.5f : (k % cols) / (float)(cols - 1), fy = rows == 1 ? 0.5f : (k / cols) / (float)(rows - 1);
                return pp.CellCenter + new Vector2((fx - 0.5f) * sx, (fy - 0.5f) * sy);
            }
            acc += cap;
        }
        return new Vector2(s.Design.Hull.Width / 2f, s.Design.Hull.Height / 2f);
    }

    /// <summary>Parçanın yatak sayısı: yaşam odası alanına göre, köprü 2; yıkıksa 0.</summary>
    public static float Berths(Ship s, int part)
    {
        if (!s.IsPartAlive(part)) return 0;
        var d = s.Design.Parts[part].Def;
        return Logistics.IsQuarters(d) ? Logistics.QuartersCrewOf(d) : d.Category == PartCategory.Bridge ? Logistics.BridgeCrew : 0;
    }

    /// <summary>Uzaklaşan gemilerin tayfasını bırakır (tavan başkalarına açılır). Saniyede bir.</summary>
    public static void Cull(Simulation sim)
    {
        int count = 0;
        var p = sim.PlayerShip;
        foreach (var s in sim.Ships)
        {
            if (s.Agents is null) continue;
            if (s.Id != sim.PlayerShipId && (p is null || Vector2.DistanceSquared(p.Position, s.Position) > 220f * 220f)) { s.Agents = null; continue; }
            count += s.Agents.Count;
        }
        sim.Mech.AgentCount = count;
    }

    private static float Manhattan(Vector2 a, Vector2 b) => MathF.Abs(a.X - b.X) + MathF.Abs(a.Y - b.Y);

    /// <summary>Fiziksel taşıma ve müdahale adımı (Logistics.Supply yerine). Tampon yalnız teslimatla dolar.</summary>
    public static void Step(Simulation sim, Ship s, CrewState c, float dt)
    {
        var agents = s.Agents!;
        if (dt>0) Ordnance.Reload(s);
        RoomStores.Tick(s,dt);
        var parts = s.Design.Parts;
        if (c.Incoming is null || c.Incoming.Length != parts.Count) c.Incoming = new float[parts.Count];
        var info = Logistics.For(s.Design);
        // soyut kapasiteyle aynı verim: az sayıda tayfa çok koşucuyu temsil ediyorsa yük büyür
        float scale = MathF.Max(1f, info.Runners / agents.Count) * s.CrewFactor * (1f - 0.12f * c.Breaches);
        float speed = Logistics.Speed;
        bool flag = s.Id == sim.PlayerShipId;
        if(flag)speed*=1+.04f*sim.Mech.CommandSkills[11]+(BridgeOrders.Active(sim.Mech,14)?.35f:0);
        foreach (var a in agents)
        {
            if(a.Freight is {} cargo&&(!flag||!Manufacturing.Valid(sim.Mech,s,cargo)))
            {
                Drop(c,a);
                a.Path=null;
                a.Dest=a.Pos;
            }
            if (a.Wait > 0)
            {
                a.Wait -= dt;
                if (a.Wait <= 0 && a.Task == 3) FinishWork(sim, s, c, a);
                continue;
            }
            if (a.Task == 0) PickTask(sim, s, c, a);
            var skills=flag?Member(sim,a.Member)?.Skills:null;
            float pace=1;
            if(skills!=null&&a.Path!=null)
            {
                pace+=.05f*skills[0]+(a.Carry!=0?.08f*skills[2]:0);
                pace+=a.Task switch{6=>.20f*skills[4],3=>.25f*skills[9],4=>.12f*skills[12],_=>0};
            }
            if (a.Path!=null&&Move(a, pace*speed*dt*Logistics.WalkFactor(s.Design,a.Pos)))continue;
            switch (a.Task)
            {
                case 1: // kaynağa vardı: yükü al
                    if (a.Part < 0 || !s.IsPartAlive(a.Part) || a.Source < 0 || !s.IsPartAlive(a.Source)) { Drop(c, a); break; }
                    if (!Doors.For(s.Design).Connected(a.Pos,parts[a.Part].CellCenter)) { Drop(c,a); break; }
                    a.Carry = CrewDispatch.LoadKind(parts[a.Part].Def);
                    if (!RoomStores.Take(s,a.Source,a.Carry)) { Drop(c,a); break; }
                    a.Task = 2; Go(s, a, parts[a.Part].CellCenter); a.Wait = skills?[3]>0?.075f:.15f;
                    break;
                case 2: // silaha vardı: teslim et
                    if (a.Part >= 0 && s.IsPartAlive(a.Part))
                    {
                        float lvl = Member(sim, a.Member)?.Level ?? 1;
                        // Carriers move one charged cell. A skill bonus to a shell
                        // bundle must never multiply electrical energy in transit.
                        float amount = a.Carry==2 ? 1 : Logistics.Load * scale *
                            (1f + HaulBonus * (lvl - 1)+.1f*(skills?[1]??0));
                        c.Buffer[a.Part] = MathF.Min(Logistics.BufferShots, c.Buffer[a.Part] + amount);
                        s.Deliveries++;
                        if (flag) Credit(sim, a, XpHaul, 0);
                    }
                    Drop(c, a);
                    break;
                case 3: a.Wait = WorkTime/(1+.1f*(skills?[5]??0)+(flag?.06f*sim.Mech.CommandSkills[12]:0)); break;
                case 5:
                    a.Carry=4;
                    a.Task=6;
                    Go(s,a,parts[a.Part].CellCenter);
                    a.Wait=skills?[3]>0?.075f:.15f;
                    break;
                case 6:
                    if(a.Freight is {} job)
                    {
                        Manufacturing.Deliver(sim.Mech,job);
                        if(flag)Credit(sim,a,XpHaul,0);
                    }
                    Drop(c,a);
                    break;
                case 4:
                    if (a.Part < 0 || !s.IsPartAlive(a.Part))
                    { a.Task = 0; a.Part = -1; }
                    else if (flag && Member(sim,a.Member)?.Orders is { } pref &&
                             (pref.Repair >= pref.Operate || pref.Supply >= pref.Operate))
                    {
                        PickTask(sim, s, c, a);
                        if (a.Task == 4) a.Wait = 0.2f;
                    }
                    break;
            }
        }
    }

    private static void Drop(CrewState c, CrewAgent a)
    {
        if (a.Part >= 0 && a.Task is 1 or 2 && c.Incoming is { } inc) inc[a.Part] = MathF.Max(0, inc[a.Part] - 1);
        a.Task = 0; a.Carry = 0; a.Part = -1; a.Source = -1;
        a.Freight=null;
    }

    private static void FinishWork(Simulation sim, Ship s, CrewState c, CrewAgent a)
    {
        bool flag = s.Id == sim.PlayerShipId;
        var skills=flag?Member(sim,a.Member)?.Skills:null;
        if (a.Part >= 0 && a.Part < c.Fire.Length && c.Fire[a.Part] > 0)
        {
            float lvl = Member(sim, a.Member)?.Level ?? 1;
            c.Fire[a.Part] = MathF.Max(0.01f, c.Fire[a.Part] - WorkTime * (1f + EngineerBonus * lvl+.12f*(skills?[7]??0)));
            if (flag) Credit(sim, a, XpFire, 2);
        }
        else if (a.Part >= 0 && s.IsPartAlive(a.Part))
        {
            float max = s.Design.Parts[a.Part].Def.Hp;
            float lvl = Member(sim, a.Member)?.Level ?? 1;
            if (s.PartHp[a.Part] < max) { s.PartHp[a.Part] = MathF.Min(max, s.PartHp[a.Part] + max * 0.04f * (1f + EngineerBonus * lvl+.12f*(skills?[6]??0))); if (flag) Credit(sim, a, XpRepair, 1); }
        }
        else if (a.Part == -2 && c.Breaches > 0) { c.BreachWork -= WorkTime * (skills?[8]>0?.75f:.5f); if (flag) Credit(sim, a, XpRepair, 1); }
        a.Task = 0; a.Part = -1;
    }

    private static bool StationOccupied(Ship ship, CrewAgent agent, int part)
    {
        foreach (var other in ship.Agents!)
            if (other != agent && other.Task == 4 && other.Part == part) return true;
        return false;
    }

    private static void PickTask(Simulation sim, Ship s, CrewState c, CrewAgent a)
    {
        var parts = s.Design.Parts;
        var inc = c.Incoming!;
        var orders = Member(sim, a.Member)?.Orders ?? CrewOrders.Default(a.Role);
        var deck=Doors.For(s.Design);
        bool CanVisit(Vector2 point)=>deck.Connected(a.Pos,point);
        var places = For(s.Design);
        int assigned = orders.Resolve(s);
        int priority = 0;
        // Higher priorities win, ties favor emergency work, then supply.
        int gun = -1, src = -1;
        float low = Logistics.BufferShots - 0.5f;
        if (orders.Supply > 0)
        {
            foreach (int i in places.Consumers)
            {
                if (!s.IsPartAlive(i) || !CanVisit(parts[i].CellCenter)) continue;
                bool electric = CrewDispatch.LoadKind(parts[i].Def)==2;
                float fill = c.Buffer[i] + inc[i] * (electric ? 1 : Logistics.Load);
                // Each charging port accepts one courier at a time.
                if (electric && (inc[i]>0 || fill > Logistics.BufferShots-1)) continue;
                if (fill >= Logistics.BufferShots - 0.5f || (i != assigned && fill >= low)) continue;
                int source = CrewDispatch.FindSource(s.Design, i, s, orders.ResolveDepot(s));
                if (source < 0) continue;
                gun = i; src = source; low = fill; priority = orders.Supply;
                if (i == assigned) break;
            }
        }
        int station = -1;
        if (orders.Operate > priority)
        {
            float bestValue = 0;
            foreach (int i in places.Guns)
            {
                var d = parts[i].Def;
                if (!s.IsPartAlive(i) || !CanVisit(parts[i].CellCenter) ||
                    StationOccupied(s, a, i)) continue;
                float v = d.Damage * d.SustainedRate * Math.Max(1, d.Pellets);
                if (i == assigned || v > bestValue)
                {
                    bestValue = v; station = i; priority = orders.Operate;
                    if (i == assigned) break;
                }
            }
        }
        if (orders.Repair > 0 && orders.Repair >= priority)
        {
            // önce yangın, sonra yırtılma, sonra hasarlı parça
            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < parts.Count; i++)
            {
                if (c.Fire[i] <= 0 || !s.IsPartAlive(i) || !CanVisit(parts[i].CellCenter)) continue;
                float d = Manhattan(parts[i].CellCenter, a.Pos);
                if (d < bd) { bd = d; best = i; }
            }
            if (best >= 0) { a.Task = 3; a.Part = best; Go(s, a, parts[best].CellCenter); return; }
            if (c.Breaches > 0 && c.Holes.Count > 0 && CanVisit(c.Holes[0])) { a.Task = 3; a.Part = -2; Go(s, a, c.Holes[0]); return; }
            for (int i = 0; i < parts.Count; i++)
            {
                if (!s.IsPartAlive(i) || s.PartHp[i] >= parts[i].Def.Hp * 0.98f || !CanVisit(parts[i].CellCenter)) continue;
                float d = (i == assigned ? -1000f : 0f) + Manhattan(parts[i].CellCenter, a.Pos) + s.PartHp[i] / parts[i].Def.Hp * 6f;
                if (d < bd) { bd = d; best = i; }
            }
            if (best >= 0) { a.Task = 3; a.Part = best; Go(s, a, parts[best].CellCenter); return; }
        }
        if (s.Id==sim.PlayerShipId && orders.Supply>0 && gun<0 && orders.Supply>=priority &&
            Manufacturing.Next(sim.Mech,s,a) is {} job)
        {
            a.Task=5;
            a.Freight=job;
            a.Source=job.Source;
            a.Part=job.Room;
            Go(s,a,job.Point);
            return;
        }
        if (station >= 0)
        {
            if (a.Task == 4 && a.Part == station) return;
            a.Task = 4; a.Part = station;
            var post=parts[station].CellCenter + new Vector2(-0.35f, 0.25f);
            Go(s, a, CanVisit(post)?post:parts[station].CellCenter);
            return;
        }
        if (gun < 0)
        {
            // iş yok: evine döner, dinlenir
            if (a.Path is not null) return; // eve yürüyor
            var home = HomeOf(s, s.Agents!.IndexOf(a), s.Agents.Count);
            if (Manhattan(a.Pos, home) > 0.3f && CanVisit(home)) Go(s, a, home);
            else a.Wait = 0.4f;
            return;
        }
        a.Part = gun; a.Source = src; inc[gun] += 1;
        a.Task = 1; Go(s, a, parts[src].CellCenter);
    }

    private static void Go(Ship s, CrewAgent a, Vector2 dest)
    {
        var path=Logistics.Path(s.Design,a.Pos,dest,doors:true);
        if(path.Count==0)
        {
            Drop(Logistics.State(s),a);
            a.Path=null;
            a.Dest=a.Pos;
            a.Wait=.4f;
            return;
        }
        a.Dest=dest;
        a.Path=path;
        a.PathAt=0;
    }

    /// <summary>Yol noktalarını izler (koridor ucuz olduğu için yol koridordan geçer). Döner: hâlâ yolda mı.</summary>
    private static bool Move(CrewAgent a, float step)
    {
        if (a.Path is null) return false;
        while (a.PathAt < a.Path.Count && step > 0)
        {
            var to = a.Path[a.PathAt] - a.Pos;
            float d = to.Length();
            if (d <= step) { a.Pos = a.Path[a.PathAt]; a.PathAt++; step -= d; continue; }
            var dir = to / d;
            a.Pos += dir * step; a.Facing = dir; a.Walk += step;
            return true;
        }
        if (a.PathAt >= a.Path.Count) { a.Path = null; return false; }
        return true;
    }

    /// <summary>Topçu silahın başındaysa o silah daha hızlı atar (seviye başına %4).</summary>
    public static float GunFactor(Simulation sim, Ship s, int part)
    {
        if (s.Agents is not { } list) return 1f;
        foreach (var a in list)
            if (a.Task == 4 && a.Part == part && Manhattan(a.Pos, a.Dest) < 0.1f)
            {
                var member=Member(sim,a.Member);
                return 1f+GunnerBonus*(member?.Level??1)+.03f*(member?.Skills[11]??0)+.05f*(member?.Skills[13]??0);
            }
        return 1f;
    }

    public static void OnShot(Simulation sim, Ship s, int part)
    {
        if (s.Id != sim.PlayerShipId || s.Agents is not { } list) return;
        foreach (var a in list) if (a.Task == 4 && a.Part == part) { Credit(sim, a, XpShot, 3); return; }
    }

    /// <summary>Parça yok olunca içindeki tayfa: amiral gemisinde %25 kayıp (adlı tayfa ölür), diğerleri kaçar.</summary>
    public static void OnPartDestroyed(Simulation sim, Ship s, int part)
    {
        Salvage.Spill(sim,s,part);
        if (s.Agents is not { } list || part < 0 || part >= s.Design.Parts.Count) return;
        var center = s.Design.Parts[part].CellCenter;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var a = list[i];
            if (Manhattan(a.Pos, center) > 0.9f) continue;
            if (s.Id == sim.PlayerShipId && a.Member >= 0 && !sim.Mech.God)
            {
                uint h = unchecked((uint)(sim.Clock.Tick * 31 + part * 977 + a.Member * 131));
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                if ((h % 1000) / 1000f < LossChance && list.Count > 2)
                {
                    var mem = Member(sim, a.Member);
                    if (mem is not null) { sim.Mech.Roster.Remove(mem); sim.Mech.LastCrewLost = mem.Name; sim.Mech.CrewFallen.Add($"{mem.Name}|{sim.Day}|{mem.Level}"); Career.Add(sim, "crew_lost"); }
                    if (s.CrewLog is { } c) Drop(c, a);
                    list.RemoveAt(i);
                    continue;
                }
            }
            if (s.CrewLog is { } c2) Drop(c2, a);
        }
    }

    /// <summary>Limanda eksik tayfa tamamlanır (yeni isimler katılır).</summary>
    public static int Refill(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return 0;
        int before = sim.Mech.Roster.Count;
        Sync(sim);
        int added = sim.Mech.Roster.Count - before;
        if (added > 0 && p.Agents is not null) { sim.Mech.AgentCount -= p.Agents.Count; p.Agents = null; }
        return added;
    }

    /// <summary>Kare adımı: saniyede bir tavan temizliği; limanda kadro tamamlama.</summary>
    public static void StepWorld(Simulation sim, float dt)
    {
        var m = sim.Mech;
        m.RosterTick += dt;
        if (m.RosterTick < 1f) return;
        m.RosterTick = 0;
        RoleGear.StepSecond(sim);
        Cull(sim);
        if (sim.PlayerShip is { } p && sim.DockedStation(p) is not null && m.Roster.Count < CountFor(p.Design, true))
        {
            int n = Refill(sim);
            if (n > 0) m.LastCrewJoined = n;
        }
    }
}
