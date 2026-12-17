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
    }

    sealed class Shard
    {
        public HullPiece? Section;
        public Wreckage.Tile[]? Surface;
        public Vector2 Origin, Speed, Eject;
        public float Start, Life, Angle, Spin;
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
        for (int i=0; i<sim.Events.Count && budget>0; i++)
        {
            var ev = sim.Events[i];
            if (ev.Kind != CombatEventKind.ShipDestroyed) continue;
            var source = ShardSource(sim,ev.ShipId);
            if (source?.Ai == Uzay.Sim.AI.AiKind.Drone) continue;
            var d = source == null ? null : DesignCells.For(source.Design);
            int n = Math.Min(budget,Math.Clamp(2+ev.SizeClass, 2, 7));
            var taken = new HashSet<int>();
            int actual = 0;
            for (int j=0; j<n; ++j)
            {
                int seed = unchecked(ev.ShipId * 7919 + j * 32749) & int.MaxValue;
                float direction = Mathf.Tau * j / n + ev.ShipId * .619f;
                var section = d == null ? null : SelectSection(source!,d,taken,direction,seed);
                float angle = source?.Angle ?? direction;
                Vector2 arm = section != null
                    ? Units.ToPixels(section.Design.CellToLocal(section.Pivot)).Rotated(angle)
                    : Vector2.FromAngle(direction) * (ev.Radius * .23f * Units.PixelsPerUnit);
                if (section != null) actual++;
                var axis = arm.LengthSquared() > 1 ? arm.Normalized() : Vector2.FromAngle(direction);
                float spin = source?.AngularVelocity ?? 0;
                var motion = Units.ToPixels(source?.Velocity ?? default) + new Vector2(-arm.Y,arm.X) * spin;
                var kick = axis.Rotated(.12f - (seed%53)*.004f) * Units.PixelsPerUnit;
                if (list.Count == 36) list.RemoveAt(0);
                list.Add(new Shard {
                    Seed = seed, Section = section, Origin = Units.ToPixels(ev.Position)+arm,
                    Speed = motion.LimitLength(240f), Eject = kick*(2.4f+seed%13*.21f),
                    Start = now, Life = 7.2f + seed%8*.38f,
                    Angle = angle, Spin = spin + (j%2==0 ? .48f : -.48f)*(1+seed%5*.27f)
                });
            }
            budget -= n;
            if (trace) GD.Print($"[Shards] ship={ev.ShipId} groups={n} sections={actual} cells={taken.Count}");
        }
        field.Tick = tick;
        field.Roster.Clear();
        for (int i=0; i<sim.Ships.Count; ++i) field.Roster.Add(sim.Ships[i]);
    }

    // Select disjoint, connected portions of the final hull. Traversing only
    // intact edges excludes all cells already flying as simulated HullPieces.
    static HullPiece? SelectSection(Ship ship, DesignCells d, HashSet<int> taken, float angle, int seed)
    {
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

        int count = 1, limit = 4 + seed%4;
        Span<int> cells = stackalloc int[7];
        cells[0] = start;
        taken.Add(start);
        var center = ShardPoint.Zero;
        var parts = new HashSet<int>();
        for (int i=0; i<count; ++i)
        {
            int k = cells[i];
            center += new ShardPoint(k%d.W+.5f,k/d.W+.5f);
            if (d.CellParts[k] is { } owners)
                foreach (int p in owners)
                    if (ship.IsPartAlive(p)) parts.Add(p);
            for (int side=0; side<4 && count<limit; ++side)
            {
                if ((d.Edges[k] & (1<<side)) == 0) continue;
                if ((side==1 && k%d.W==d.W-1) || (side==3 && k%d.W==0)) continue;
                int next = k + (side switch { 0 => -d.W, 1 => 1, 2 => d.W, _ => -1 });
                if ((uint)next >= d.Edges.Length || (d.Edges[next] & (1<<((side+2)%4))) == 0 ||
                    hp?[next] <= 0 || !taken.Add(next)) continue;
                cells[count++] = next;
            }
        }
        return new HullPiece {
            Id=seed, Style=ship.Style, Design=ship.Design, Pivot=center/count,
            Cells=cells[..count].ToArray(), Parts=parts.ToArray()
        };
    }

    static void DeathShards(CanvasItem layer, Simulation sim)
    {
        if (!shardFields.TryGetValue(sim,out var field) || field.Pieces.Count==0 ||
            field.SystemId != (sim.CurrentSystem?.Id ?? -1)) return;
        float now = WorldSeconds(sim);
        const float unit = Units.PixelsPerUnit;
        var box = Square196(Vector2.Zero,unit);
        var camera = layer.GetCanvasTransform();
        var screen = layer.GetViewportRect().Grow(5*unit*camera.X.Length());
        bool detail = Settings.VfxScale >= .45f && !crowd && camera.X.Length()>.68f;
        int budget = Budget(24);
        for (int i=field.Pieces.Count-1; i>=0 && budget>0; --i)
        {
            var shard = field.Pieces[i];
            float age = now-shard.Start;
            if (age < 0 || age >= shard.Life) continue;
            // Carry hull momentum and add the fracture impulse separately.
            float drift = (1-Mathf.Exp(-.17f*age))/.17f;
            var center = shard.Origin + (shard.Speed+shard.Eject)*drift;
            if (!screen.HasPoint(camera*center)) continue;
            budget--;
            float spin = shard.Angle + shard.Spin*drift;
            float alpha = 1-Mathf.SmoothStep(shard.Life*.65f,shard.Life,age);
            float heat = Soften(Mathf.Exp(-age*.75f)*alpha);
            var tone = new Color(new Color("8492a4").Lerp(new Color("ffbc84"),heat),alpha);
            var hot = new Color(new Color("f44218").Lerp(new Color("ffe597"),heat),heat);
            if (shard.Section != null)
            {
                var transform = new Transform2D(spin,center);
                shard.Surface ??= Wreckage.GetTiles(shard.Section);
                foreach (var tile in shard.Surface)
                {
                    var pos = transform*tile.Position;
                    layer.DrawSetTransform(pos,spin+tile.Rotation,Vector2.One);
                    layer.DrawTextureRectRegion(tile.Texture,box,tile.Source,tone);
                    if (!detail || tile.CutEdges==0) continue;
                    int side = System.Numerics.BitOperations.TrailingZeroCount((uint)tile.CutEdges);
                    layer.DrawSetTransform(pos,spin+side*Mathf.Pi*.5f,Vector2.One);
                    layer.DrawTextureRect(GridTexture("pr_torn"),box,false,tone);
                    if (heat>.018f) layer.DrawTextureRect(GridTexture("pr_shard_slag"),box,false,hot);
                }
            }
            else
            {
                // A fully vaporised hull has no surviving cells to sample.
                var rect = Square196(Vector2.Zero,unit*1.52f);
                layer.DrawSetTransform(center,spin,Vector2.One);
                layer.DrawTextureRect(GridTexture("pr_shard_rib"),rect,false,tone);
                if (heat>.018f) layer.DrawTextureRect(GridTexture("pr_shard_slag"),rect,false,hot);
            }
            if (!detail || age>5) continue;
            float small = 1-Mathf.SmoothStep(3,5,age);
            var chip = center + shard.Eject.Rotated((shard.Seed%2==0 ? 1 : -1)*1.27f)*(.18f+.68f*drift);
            layer.DrawSetTransform(chip,spin*3,Vector2.One);
            layer.DrawTextureRect(GridTexture("pr_shard_bus"),box,false,new Color(tone,small));
            if (heat>.018f) layer.DrawTextureRect(GridTexture("pr_shard_filament"),box,false,new Color(hot,heat*small));
        }
        layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }
}
