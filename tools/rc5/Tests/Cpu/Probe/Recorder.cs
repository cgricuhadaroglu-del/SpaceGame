using Godot;
using Uzay.Game;
using Uzay.Sim;
using System.Diagnostics;
namespace CpuProbe;
public static class Recorder
{
    private struct Row {
        public int Before, After, Steps, Shots, Events;
        public long Total, Update, Fingerprint, Alloc, AllAlloc;
        public ulong Hash;
    }
    static int n;
    static readonly int total = int.Parse(System.Environment.GetEnvironmentVariable("CPU_TOTAL") ?? "175");
    static readonly Row[] rows = new Row[total];
    static long prev, lastAlloc;
    // FNV-style hash of raw floating-point bits, preserving iteration order and all compared fields.
    static ulong Fingerprint(Simulation sim) {
        ulong h = 0xcbf29ce484222325UL;
        void Mix(int x) => h = unchecked((h ^ (uint)x) * 0x100000001b3UL);
        void Float(float x) => Mix(BitConverter.SingleToInt32Bits(x));
        void V(System.Numerics.Vector2 p) {Float(p.X);Float(p.Y);}
        Mix(sim.CurrentSystem.Id); Mix(sim.Ships.Count); Float((float)sim.Clock.SimSeconds);
        Float((float)sim.Credits);
        for (int i = 0; i < sim.Ships.Count; i++) {
            var s = sim.Ships[i];
            Mix(s.Id); Mix(s.Faction); Mix((int)s.Ai);
            V(s.Position); V(s.Velocity); Float(s.Angle); Float(s.HullHp); Float(s.Shield);
            Mix(s.CurrentTargetId ?? -1); Mix(s.Disabled?1:0); Mix(s.Destroyed?1:0); Float(s.Ammo);
            for (int j=0; j<s.Design.Parts.Count; ++j) Float(s.PartHp[j]);
        }
        Mix(sim.Projectiles.Count);
        for(int i=0; i<sim.Projectiles.Count; i++) {
            var p=sim.Projectiles[i];
            V(p.Position); V(p.Velocity); Mix((int)p.Type);
        }
        Mix(sim.Events.Count);
        for(int i=0; i<sim.Events.Count; i++) {
            var e=sim.Events[i];
            Mix((int)e.Kind); Mix(e.ShipId); Mix(e.PartIndex); V(e.Position);
        }
        return h;
    }
    static double Us(long ticks) => ticks * 1000000.0 / Stopwatch.Frequency;
    public static int Tick(Simulation sim, double delta, Main game) {
        if (n>total) return sim.Update(delta);
        long alloc = GC.GetAllocatedBytesForCurrentThread();
        long now = Stopwatch.GetTimestamp();
        if (n>0) {
            rows[n-1].Total = now-prev;
            rows[n-1].AllAlloc = alloc-lastAlloc;
        }
        if(n==total) {
            ++n;
            string path = System.Environment.GetEnvironmentVariable("CPU_OUT")!;
            using (var f=System.IO.File.CreateText(path)) {
                f.WriteLine("frame,before,after,steps,shots,events,frame_us,sim_us,hash_us,sim_bytes,main_bytes,hash64");
                for(int i=0;i<rows.Length;++i) {
                    var z=rows[i];
                    f.WriteLine(FormattableString.Invariant($"{i+1},{z.Before},{z.After},{z.Steps},{z.Shots},{z.Events},{Us(z.Total):F3},{Us(z.Update):F3},{Us(z.Fingerprint):F3},{z.Alloc},{z.AllAlloc},{z.Hash:x16}"));
                }
            }
            GD.Print("CPU_DONE ",total);
            game.GetTree().Root.PropagateNotification((int)Node.NotificationWMCloseRequest);
            return sim.Update(delta);
        }
        prev = now;
        lastAlloc = alloc;
        ref Row row=ref rows[n++];
        row.Before = sim.Ships.Count;
        long start = Stopwatch.GetTimestamp();
        int steps = sim.Update(delta);
        long stop = Stopwatch.GetTimestamp();
        row.Alloc = GC.GetAllocatedBytesForCurrentThread() - alloc;
        row.Update = stop-start;
        row.Steps=steps;
        row.After=sim.Ships.Count;
        row.Shots=sim.Projectiles.Count;
        row.Events=sim.Events.Count;
        long t=Stopwatch.GetTimestamp();
        row.Hash=Fingerprint(sim);
        row.Fingerprint=Stopwatch.GetTimestamp()-t;
        return steps;
    }
}
