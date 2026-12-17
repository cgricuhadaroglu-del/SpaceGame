using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using ShardPoint = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // A ship may leave Simulation.Ships before CombatFx sees ShipDestroyed.
    // Keep the last render's sorted roster by reference for exactly one step.
    sealed class ShardField
    {
        public long Tick = -1;
        public int SystemId = -1;
        public readonly List<Ship> Roster = new();
        public readonly List<Shard> Pieces = new(36);
        // Scratch IDs belong to this world. Section cells and part indices
        // are copied before the sets are reused for the next burst.
        public readonly HashSet<int> Seen = new();
        public readonly HashSet<int> Taken = new();
        public readonly HashSet<int> Parts = new();
    }

    sealed class Shard
    {
        public required HullPiece Section;
        public Wreckage.Fragment? Surface;
        public Vector2 Origin, Speed, Eject;
        public float Start, Life, Angle, Spin, Cooling, Mass;
        public int Seed;
    }

    static readonly ConditionalWeakTable<Simulation, ShardField> shardFields = new();

    static Ship? ShardSource(Simulation sim, int id)
    {
        if (sim.FindShip(id) is { } live) return live;
        if (!shardFields.TryGetValue(sim, out var state) || state.SystemId != (sim.CurrentSystem?.Id ?? -1) ||
            sim.Clock.Tick < state.Tick) return null;
        int lo = 0, hi = state.Roster.Count - 1;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            var s = state.Roster[mid];
            if (s.Id == id) return s;
            if (s.Id > id) hi = mid - 1;
            else lo = mid + 1;
        }
        return null;
    }

    static void CollectShards(Simulation sim)
    {
        var field = shardFields.GetOrCreateValue(sim);
        long tick = sim.Clock.Tick;
        if (field.SystemId != (sim.CurrentSystem?.Id ?? -1) || tick < field.Tick)
        {
            field.Pieces.Clear();
            field.Roster.Clear();
            field.SystemId = (sim.CurrentSystem?.Id ?? -1);
        }
        else if (field.Tick == tick) return;
        float now = WorldSeconds(sim);
        var list = field.Pieces;
        for (int i = list.Count-1; i >= 0; --i)
            if (now-list[i].Start >= list[i].Life) list.RemoveAt(i);

        int budget = Budget(18);
        field.Seen.Clear();
        for (int i=0; i<sim.Events.Count && budget>0; i++)
        {
            var ev = sim.Events[i];
            if (ev.Kind != CombatEventKind.ShipDestroyed) continue;
            var source = ShardSource(sim,ev.ShipId);
            if (source == null || source.Ai == Uzay.Sim.AI.AiKind.Drone ||
                !field.Seen.Add(ev.ShipId)) continue;
            var design = DesignCells.For(source.Design);
            // A breach, when known, biases the pressure wave. An internal
            // breakup has no external strike and uses the centre of mass.
            var impact = Vector2.Zero;
            for (int e=i-1; e>=0 && e>=i-64; --e)
            {
                var hit = sim.Events[e];
                if (hit.ShipId != ev.ShipId || hit.Kind is not
                    (CombatEventKind.HullBreak or CombatEventKind.Hit or CombatEventKind.PartDestroyed)) continue;
                impact = Units.ToPixels(hit.Position - ev.Position)
                              .LimitLength(ev.Radius * Units.PixelsPerUnit * .64f);
                break;
            }
            int n = Math.Min(budget, Math.Clamp(3+ev.SizeClass, 3, 8));
            var taken = field.Taken;
            taken.Clear();
            int actual = 0;
            Vector2 impulse = Vector2.Zero;
            float totalMass = 0;
            for (int j=0; j<n; ++j)
            {
                int seed = unchecked(ev.ShipId * 7919 + j * 32749) & int.MaxValue;
                float angle = source.Angle;
                // Advance by the golden angle to vary the order of the breaks,
                // including when the allocation allows only two or three groups.
                float direction = j*2.399963f + (impact.LengthSquared()>1 ?
                                  impact.Angle()-angle : (seed%47)*.132f);
                var section = SelectSection(source,design,taken,field.Parts,direction,seed,out var mass,out var inertia);
                // No speculative spare plate if every cell is lost or detached.
                if (section == null) break;
                var arm = Units.ToPixels(source.Design.CellToLocal(section.Pivot)).Rotated(angle);
                var radial = arm-impact*.55f;
                var axis = radial.LengthSquared()>1 ? radial.Normalized() : Vector2.FromAngle(angle+direction);
                float spin = source.AngularVelocity;
                var motion = Units.ToPixels(source.Velocity) + new Vector2(-arm.Y,arm.X) * spin;
                float skew = (seed%61-30)*.007f;
                float launch = (7f + (seed%11)*.47f) / Mathf.Sqrt(2+mass);
                var kick = axis.Rotated(skew) * (Units.PixelsPerUnit*launch);
                // An off-centre load produces less rotation on a long,
                // massive fragment. Keep the parent's own angular speed.
                float lever = arm.Cross(axis)/Units.PixelsPerUnit + skew*2;
                float torque = Mathf.Clamp(lever*launch*mass/(1+inertia),-1.8f,1.8f);
                var shard = new Shard {
                    Seed = seed, Section = section, Origin = Units.ToPixels(ev.Position)+arm,
                    Speed = motion, Eject = kick, Mass = mass,
                    Start = now, Life = 8.4f + seed%8*.41f,
                    Angle = angle, Spin = spin + torque, Cooling = .28f + .64f / Mathf.Sqrt(mass)
                };
                if (list.Count >= 36) list.RemoveAt(0);
                list.Add(shard);
                impulse += kick * mass;
                totalMass += mass;
                actual++;
            }
            // Cancel artificial centre-of-mass drift among the rendered pieces.
            // A lone surviving shard recoils from the vaporised remainder.
            if (actual > 1)
                for (int j=list.Count-actual; j<list.Count; ++j) list[j].Eject -= impulse / totalMass;
            budget -= n;
            if (trace) GD.Print($"[Shards] ship={ev.ShipId} groups={actual} sections={actual} cells={taken.Count} mass={totalMass:F1} impact={impact.Length():F1}");
        }
        field.Tick = tick;
        field.Roster.Clear();
        field.Roster.AddRange(sim.Ships);
    }

    // Select disjoint, connected portions of the final hull. Traversing only
    // intact edges excludes all cells already flying as simulated HullPieces.
    static HullPiece? SelectSection(Ship ship, DesignCells d, HashSet<int> taken, HashSet<int> parts,
                                    float angle, int seed,
                                    out float mass, out float inertia)
    {
        mass = 0;
        inertia = 0;
        int start = -1;
        float best = float.NegativeInfinity;
        var normal = new ShardPoint(MathF.Cos(angle), MathF.Sin(angle));
        var hp = ship.Cells?.Hp;
        for (int i=0; i<d.Hull.Length; ++i)
        {
            if (!d.Hull[i] || hp?[i] <= 0 || taken.Contains(i)) continue;
            float score = ShardPoint.Dot(normal,new ShardPoint(i%d.W,i/d.W)) + d.Area[i]*.8f;
            if (score <= best) continue;
            start=i;
            best=score;
        }
        if (start < 0) return null;

        int count = 1, limit = Math.Clamp(3 + d.Count/22 + seed%5, 3, 15);
        Span<int> cells = stackalloc int[15];
        cells[0] = start;
        taken.Add(start);
        var center = ShardPoint.Zero;
        parts.Clear();
        for (int i=0; i<count; ++i)
        {
            int k = cells[i];
            float cellMass = d.Area[k];
            if (d.CellParts[k] is { } owners)
                foreach (int p in owners)
                    if (ship.IsPartAlive(p))
                    {
                        parts.Add(p);
                        cellMass += ship.Design.Parts[p].Def.Mass / Math.Max(1, d.PartCells[p].Length);
                    }
            // Incremental centre and polar moment avoid subtracting large
            // nearly equal moments for small pieces of a large hull.
            var point = new ShardPoint(k%d.W+.5f,k/d.W+.5f);
            var delta = point - center;
            mass += cellMass;
            center += delta * (cellMass / mass);
            inertia += cellMass * (1f/6f + ShardPoint.Dot(delta,point-center));
            for (int turn=0; turn<4 && count<limit; ++turn)
            {
                int side = (seed + turn) & 3;
                if ((d.Edges[k] & (1<<side)) == 0) continue;
                if ((side==1 && k%d.W==d.W-1) || (side==3 && k%d.W==0)) continue;
                int next = k + (side switch { 0 => -d.W, 1 => 1, 2 => d.W, _ => -1 });
                if ((uint)next >= d.Edges.Length || !d.Hull[next] || (d.Edges[next] & (1<<((side+2)%4))) == 0 ||
                    hp?[next] <= 0 || !taken.Add(next)) continue;
                cells[count++] = next;
            }
        }
        return new HullPiece {
            Id=seed, Style=ship.Style, Design=ship.Design, Pivot=center, Faction=ship.Faction,
            Cells=cells[..count].ToArray(), Parts=parts.ToArray()
        };
    }

    // Real simulated chunks already have their own hull and Wreckage.Debris
    // draws its first two showers. Only equip different, genuinely cut edges.
    sealed class Rupture
    {
        internal readonly int Index;
        internal readonly int Side = -1;
        internal Rupture(HullPiece piece)
        {
            float reach = -1;
            var tiles = Wreckage.Surface(piece).Tiles;
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (tile.CutEdges == 0 || tile.EjectSide >= 0 || tile.Position.LengthSquared() <= reach) continue;
                Index = i;
                Side = System.Numerics.BitOperations.TrailingZeroCount((uint)tile.CutEdges);
                reach = tile.Position.LengthSquared();
            }
        }
    }
    static readonly ConditionalWeakTable<HullPiece,Rupture> ruptures = new();

    // Parse the fixed metal colours once, not inside the shard loop.
    static readonly Color socketCold = new("e84a1c"), socketHot = new("fff9c7");
    static readonly Color finCold = new("8da2b7"), finHot = new("ffc185");
    static readonly Color plateCold = new("8293a6"), plateHot = new("ffcf9b");
    static readonly Color slagCold = new("ef5017"), slagHot = new("ffeda9");

    // Fracture hardware follows its bearing. The two shards leave the broken
    // lip with its initial tangential velocity and never orbit it afterwards.
    static void BrokenSocket(CanvasItem layer, Vector2 center, Vector2 local, int side,
                             float rotation, float spin, float age, float heat, int seed, float alpha,
                             Wreckage.Bearings bearings, int index)
    {
        const float unit = Units.PixelsPerUnit;
        float edge = side * Mathf.Pi * .5f;
        var point = bearings.Place(index, local, out float bearing);
        var socket = Square196(point, unit);
        Mount197(layer,"pr_chip_socket",socket,bearing+edge,new Color(1,1,1,alpha));
        if (heat > .015f)
            Mount197(layer,"pr_chip_filament",socket,bearing+edge,
                     new Color(socketCold.Lerp(socketHot,heat),heat*alpha));
        if (age >= 4.5f) return;

        float initial = rotation - spin * age;
        var normal = Vector2.Up.Rotated(initial+edge);
        var lever = local.Rotated(initial) + normal * (.5f * unit);
        float drift = (1-Mathf.Exp(-.08f*age))/.08f;
        var free = center + lever + new Vector2(-lever.Y,lever.X)*(spin*drift);
        float fade = alpha * (1-Mathf.SmoothStep(2.3f,4.5f,age));
        float handed = (seed & 1) == 0 ? 1 : -1;
        float speed = (1.1f + (seed%13)*.07f) * unit;
        var fin = free + normal.Rotated(.57f * handed) * (speed*drift);
        var bus = free + normal.Rotated(-.39f * handed) * (speed*1.7f*drift);
        var metal = new Color(finCold.Lerp(finHot,heat),fade);
        Mount197(layer,"pr_chip_fin",Square196(fin,.69f*unit),rotation+handed*3.6f*age,metal);
        float turn = rotation-handed*2.4f*age;
        var line = Square196(bus,.55f*unit);
        Mount197(layer,"pr_shard_bus",line,turn,metal);
        if (heat>.02f)
            Mount197(layer,"pr_shard_filament",line,turn,new Color(1,.8f,.38f,heat*fade));
    }

    static void DeathShards(CanvasItem layer, Simulation sim)
    {
        if (!shardFields.TryGetValue(sim,out var field) ||
            field.SystemId != (sim.CurrentSystem?.Id ?? -1)) return;
        if (field.Pieces.Count == 0 && sim.Chunks.Count == 0) return;
        float now = WorldSeconds(sim);
        const float unit = Units.PixelsPerUnit;
        var box = Square196(Vector2.Zero,unit);
        var camera = layer.GetCanvasTransform();
        var screen = layer.GetViewportRect().Grow(8*unit*camera.X.Length());
        bool detail = Settings.VfxScale >= .45f && !crowd && camera.X.Length()>.68f;
        int sockets = detail ? Budget(9) : 0;
        if (sockets > 0)
        {
            float t = (float)sim.Clock.Alpha;
            for (int i=sim.Chunks.Count-1; i>=0 && sockets>0; --i)
            {
                var piece = sim.Chunks[i];
                float age = Mathf.Max(0, piece.MaxLife - piece.Life - (1-t)*(float)SimClock.StepSeconds);
                if (age > 8 || piece.Cells.Length < 3) continue;
                var at = Units.ToPixels(ShardPoint.Lerp(piece.PrevPosition,piece.Position,t));
                var end = ruptures.GetValue(piece,static p=>new Rupture(p));
                if (end.Side<0) continue;
                var surface = Wreckage.Surface(piece);
                float angle = Mathf.LerpAngle(piece.PrevAngle,piece.Angle,t);
                var bearings = new Wreckage.Bearings(surface,at,angle,piece.Spin,age);
                if (!screen.HasPoint(camera*bearings.Place(end.Index,surface.Tiles[end.Index].Position,out _))) continue;
                BrokenSocket(layer,at,surface.Tiles[end.Index].Position,end.Side,angle,piece.Spin,age,
                    Soften(Mathf.Exp(-.43f*age)),piece.Id,1-Mathf.SmoothStep(6,8,age),bearings,end.Index);
                --sockets;
            }
        }
        int budget = Budget(24);
        for (int i=field.Pieces.Count-1; i>=0 && budget>0; --i)
        {
            var shard = field.Pieces[i];
            float age = now-shard.Start;
            if (age < 0 || age >= shard.Life) continue;
            // Match the drag and constant spin of the real HullPiece solver.
            float drift = (1-Mathf.Exp(-.08f*age))/.08f;
            var center = shard.Origin + (shard.Speed+shard.Eject)*drift;
            // The released halves may still be visible after the old pivot
            // leaves the frame. First reject a conservative travel bound.
            bool near = screen.HasPoint(camera*center);
            float reach = shard.Section.Cells.Length;
            if (!near && !screen.Grow(unit*camera.X.Length()*
                (3*reach+(2+reach*Mathf.Abs(shard.Spin))*drift)).HasPoint(camera*center)) continue;
            float rotation = shard.Angle + shard.Spin*age;
            float alpha = 1-Mathf.SmoothStep(shard.Life*.65f,shard.Life,age);
            float heat = Soften(Mathf.Exp(-age*shard.Cooling));
            var tone = new Color(plateCold.Lerp(plateHot,heat),alpha);
            var hot = new Color(slagCold.Lerp(slagHot,heat),heat*alpha);
            var surface = shard.Surface ??= Wreckage.Surface(shard.Section);
            var bearings = new Wreckage.Bearings(surface,center,rotation,shard.Spin,age);
            if (!near)
            {
                for (int j=0; j<surface.Tiles.Length && !near; ++j)
                    near = screen.HasPoint(camera*bearings.Place(j,surface.Tiles[j].Position,out _));
                if (!near) continue;
            }
            budget--;
            int socket = -1;
            for (int j=0; j<surface.Tiles.Length; ++j)
            {
                var tile = surface.Tiles[j];
                var pos = bearings.Place(j,tile.Position,out float turn);
                layer.DrawSetTransform(pos,turn+tile.Rotation,Vector2.One);
                layer.DrawTextureRectRegion(tile.Texture,box,tile.Source,tone);
                if (detail && !tile.Shaped) bearings.Seam(layer,j,pos,turn,tone,Soften(1f));
                if (!detail || tile.CutEdges==0) continue;
                if (tile.EjectSide>=0 && socket < 0 && sockets > 0) socket = j;
                for (int side=0; side<4; ++side)
                {
                    if ((tile.CutEdges & (1<<side))==0) continue;
                    if (socket==j && tile.EjectSide==side) continue;
                    layer.DrawSetTransform(pos,turn+side*Mathf.Pi*.5f,Vector2.One);
                    layer.DrawTextureRect(GridTexture("pr_torn"),box,false,tone);
                    if (heat>.018f) layer.DrawTextureRect(GridTexture("pr_shard_slag"),box,false,hot);
                }
            }
            if (socket>=0)
            {
                var end = surface.Tiles[socket];
                BrokenSocket(layer,center,end.Position,end.EjectSide,rotation,shard.Spin,
                             age,heat,shard.Seed,alpha,bearings,socket);
                --sockets;
            }
        }
        layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }
}
