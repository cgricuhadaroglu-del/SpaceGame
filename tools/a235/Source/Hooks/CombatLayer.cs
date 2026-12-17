using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Style = SpaceNext.BattleTimeline.Style;

namespace SpaceNext;

public static partial class Hooks
{
    // CombatFx uses additive blending. One ordinary alpha layer per scene
    // keeps slag and smoke dark without tinting the projectiles themselves.
    sealed class HullCover { public bool Open; }
    static readonly ConditionalWeakTable<Uzay.Sim.Flight.Ship,HullCover> covers209 = new();

    // Interior and exterior share one timeline. A hot armor plate must leave
    // the screen with the roof, so it cannot hide a firefighter on the deck.
    static void SyncCover(ShipView view, bool distant)
    {
        if (view.Ship is {} ship && view.GetParent() is not EditorScreen)
            covers209.GetOrCreateValue(ship).Open = !distant && !CompactView(view) && InteriorRoof(view) < .75f;
    }

    sealed class CombatLayer
    {
        internal Simulation? Sim;
        internal BattleTimeline Cues = new();
        internal readonly Node2D Layer = new() { Name = "CombatSurface" };
        public CombatLayer(CombatFx parent)
        {
            parent.AddChild(Layer);
            Layer.Draw += Paint;
            Layer.TreeExiting += Release;
        }
        void Release()
        {
            Layer.Draw -= Paint;
            Layer.TreeExiting -= Release;
            Sim = null;
        }
        void Paint()
        {
            if (Sim is not {} sim) return;
            DeathShards(Layer,sim);
            var transform = Layer.GetCanvasTransform();
            var screen = Layer.GetViewportRect();
            float zoom = transform.X.Length();
            int full = Settings.VfxScale < .45f || zoom < .48f ? 0 : Budget(crowd ? 7 : 16);
            int strikes = Math.Min(full,crowd ? 3 : 8);
            float alpha = (float)sim.Clock.Alpha;
            double now = sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds;
            for (int i=Cues.Live.Count-1;i>=0;--i)
            {
                var cue = Cues.Live[i];
                float age = cue.Age(now);
                if (age < 0)
                {
                    // Delayed hardpoints travel with their parent even before
                    // ignition. Back-project from the scheduled world position.
                    float fuse = cue.Fuse(now);
                    if (fuse > .015f && full > 0)
                    {
                        var source = Units.ToPixels(cue.Point(now));
                        float span = cue.Radius * Units.PixelsPerUnit * (.26f + .46f*fuse);
                        if (!screen.Grow(span*zoom).HasPoint(transform*source)) continue;
                        var ink = cue.Style == Style.Core ? new Color(.41f,.88f,1) : new Color(1,.6f,.2f);
                        Mount197(Layer, "pr_nova_corona", Square196(source,span*(2.1f-fuse)),
                            cue.Seed*.17f,new Color(ink,Soften(fuse)));
                        Mount197(Layer, "pr_blast_igniter", Square196(source,span),
                            cue.Seed*.17f,new Color(ink.Lerp(Colors.White,fuse),Soften(fuse)));
                        --full;
                    }
                    continue;
                }
                if (age >= 1) continue;
                float radius = cue.Radius * Units.PixelsPerUnit;
                float rotation = cue.Seed % 113 * .51f;
                Vector2 at;
                if (cue.Attached)
                {
                    var s = sim.FindShip(cue.Owner);
                    if (s == null || !BattleTimeline.HasSurface(s,cue)) continue;
                    if (covers209.TryGetValue(s,out var cover) && cover.Open) continue;
                    var angle = s.InterpolatedAngle(alpha);
                    at = Units.ToPixels(s.InterpolatedPosition(alpha)) + Units.ToPixels(cue.Position).Rotated(angle);
                    rotation += angle;
                }
                else at = Units.ToPixels(cue.Point(now));

                if (!screen.Grow(radius * 1.6f * zoom).HasPoint(transform * at)) continue;
                if (cue.Style == Style.Melt)
                {
                    float glow = 1-Mathf.SmoothStep(.04f,.77f,age);
                    var area = Square196(at,radius*1.72f);
                    Mount197(Layer,"pr_melt_lip",area,rotation,new Color(Colors.White,1-Mathf.SmoothStep(.65f,1,age)));
                    if (glow > 0)
                        Mount197(Layer,"pr_melt_pool",area,rotation,
                            new Color(new Color("cb3211").Lerp(new Color("fff6ad"),glow),glow*Soften(1)));
                    continue;
                }
                if (cue.Style==Style.Strike)
                {
                    // One recorded hit drives both stages. The fastest sparks go
                    // first, with a slower spray of armour chips on solid hits.
                    // No armour chips for a round intercepted in open space.
                    float spread = 1-(1-age)*(1-age);
                    bool laser = cue.Damage==DamageType.Energy;
                    var color = laser
                        ? new Color(.72f+.28f*age,1,1,Soften(1-age))
                        : new Color(1,1-.35f*age,.96f-.77f*age,Soften(1-age));
                    Mount197(Layer,"pr_melt_sparks",Square196(at,radius*(.45f+1.74f*spread)),rotation,color);
                    if (cue.Owner<=0 || strikes<=0) continue;
                    if (!laser && age>.08f)
                    {
                        float hot = Mathf.SmoothStep(.08f,.19f,age)*(1-Mathf.SmoothStep(.36f,1,age));
                        Mount197(Layer,"pr_flash_spall",Square196(at,radius*(.22f+1.58f*age)),
                            rotation+.29f*age,new Color(1,1-.4f*age,1-.58f*age,Soften(hot)));
                        --strikes;
                    }
                    else if (laser && age<.38f)
                    {
                        // A brief cyan ablation flash leaves the separately
                        // attached, longer lived molten lip visible underneath.
                        float heat = 1-Mathf.SmoothStep(.04f,.38f,age);
                        Mount197(Layer,"pr_blast_igniter",Square196(at,radius*(.62f+1.5f*spread)),
                            rotation,new Color(.34f,.93f,1,Soften(.86f*heat)));
                        --strikes;
                    }
                    continue;
                }
                DrawBlast(Layer,at,radius,age,cue.Seed,(int)cue.Style,full-- > 0);
            }
        }
    }

    static readonly ConditionalWeakTable<CombatFx,CombatLayer> surfaces209 = new();

    public static bool UseMuzzle(CombatEvent e) => e.Kind == CombatEventKind.Fired;

    // Sync runs once after all fixed steps. No gameplay events are consumed or
    // altered here: the audio director and the hull lights see the same list.
    public static void BattleFrame(CombatFx owner, Simulation simulation)
    {
        if (!render || simulation == null) return;
        var surface = surfaces209.GetValue(owner,static parent=>new CombatLayer(parent));
        if (surface.Sim != simulation)
        {
            surface.Sim = simulation;
            surface.Cues = new();
        }
        var sim = simulation;
        var t = sim.Clock;
        if (surface.Cues.Advance(sim.CurrentSystem?.Id ?? -1,t.Tick,t.SimSeconds+t.Alpha*SimClock.StepSeconds))
        {
            surface.Cues.ClearDetached(sim);
            for (int i=0;i<sim.Events.Count;i++)
            {
                var e = sim.Events[i];
                if (e.Kind is CombatEventKind.Fired or CombatEventKind.ShieldHit or CombatEventKind.ShieldBreak) continue;
                var source = ShardSource(sim,e.ShipId);
                BreachEvent(sim,source,e);
                int before = surface.Cues.Live.Count;
                surface.Cues.Record(e,source);
                if (trace && surface.Cues.Live.Count > before)
                {
                    var first = surface.Cues.Live[before];
                    GD.Print($"[Battle] tick={t.Tick} ship={e.ShipId} kind={e.Kind} weapon={e.WeaponId} style={first.Style} count={surface.Cues.Live.Count-before}");
                }
            }
            CollectShards(sim);
        }
        surface.Layer.QueueRedraw();
    }
}
