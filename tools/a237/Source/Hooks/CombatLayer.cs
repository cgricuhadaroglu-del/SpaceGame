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

    // The project validator requires every combat stamp below to be square.
    // Cache the visible area in this layer's own coordinates for the draw pass.
    // Each absolute transform replaces the preceding one, so only the final
    // stamp needs a reset. Preserve the original alpha order and orientations.
    sealed class CombatStamps(Node2D layer)
    {
        Rect2 bounds;
        bool valid, dirty;
        int submitted, clipped;

        public float Begin()
        {
            var camera = layer.GetGlobalTransformWithCanvas();
            var screen = layer.GetViewportRect();
            valid = screen.HasArea() && camera.IsFinite() && MathF.Abs(camera.Determinant()) > .000001f;
            if (valid)
            {
                bounds = camera.AffineInverse() * screen.Grow(4);
                valid = bounds.HasArea() && bounds.IsFinite();
            }
            return camera.X.Length();
        }

        public bool Outside(Vector2 point, float reach) => valid && FlightGeometry.Outside(
            bounds.Position.X,bounds.Position.Y,bounds.End.X,bounds.End.Y,point.X,point.Y,reach);

        public void Draw(string id, Rect2 square, float angle, Color tint)
        {
            if (!square.HasArea()) return;
            var at = square.GetCenter();
            if (Outside(at, BattleTimeline.StampReach(square.Size.X)))
            {
                if (trace) clipped++;
                return;
            }
            layer.DrawSetTransform(at,angle,Vector2.One);
            layer.DrawTextureRect(GridTexture(id),new Rect2(square.Size * -.5f,square.Size),false,tint);
            dirty = true;
            if (trace) submitted++;
        }

        public void End()
        {
            if (!dirty) return;
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
            dirty = false;
        }

        public void Report()
        {
            if (trace) GD.Print($"[CombatStamps] submitted={submitted} offscreen={clipped}");
        }
    }

    sealed class CombatLayer
    {
        internal Simulation? Sim;
        internal BattleTimeline Cues = new();
        internal readonly Node2D Layer = new() { Name = "CombatSurface" };
        static readonly Color meltCold = new("cb3211"), meltHot = new("fff6ad");
        readonly CombatStamps stamps;
        bool previouslyActive;
        public CombatLayer(CombatFx parent)
        {
            stamps = new(Layer);
            parent.AddChild(Layer);
            Layer.Draw += Paint;
            Layer.TreeExiting += Release;
        }
        void Release()
        {
            Layer.Draw -= Paint;
            Layer.TreeExiting -= Release;
            Sim = null;
            stamps.Report();
        }

        internal void Refresh(Simulation sim)
        {
            bool active = Cues.Live.Count != 0 || sim.Chunks.Count != 0 ||
                (shardFields.TryGetValue(sim,out var field) && field.Pieces.Count != 0);
            // One last redraw clears the cached list after the final particle.
            if (active || previouslyActive) Layer.QueueRedraw();
            previouslyActive = active;
        }

        void Paint()
        {
            if (Sim is not {} sim) return;
            DeathShards(Layer,sim);
            var cues = Cues.Frame;
            if (cues.IsEmpty) return;
            float zoom = stamps.Begin();
            int full = Settings.VfxScale < .45f || zoom < .48f ? 0 : Budget(crowd ? 7 : 16);
            int strikes = Math.Min(full,crowd ? 3 : 8);
            float alpha = (float)sim.Clock.Alpha;
            double now = sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds;
            for (int i=cues.Length-1;i>=0;--i)
            {
                ref readonly var cue = ref cues[i];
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
                        if (stamps.Outside(source,BattleTimeline.StampReach(span*(2.1f-fuse)))) continue;
                        var ink = cue.Style == Style.Core ? new Color(.41f,.88f,1) : new Color(1,.6f,.2f);
                        stamps.Draw( "pr_nova_corona", Square196(source,span*(2.1f-fuse)),
                            cue.Seed*.17f,new Color(ink,Soften(fuse)));
                        stamps.Draw( "pr_blast_igniter", Square196(source,span),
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

                // The opposing vents travel up to 1.06 radii and their
                // rotated corners add at most .70 * sqrt(2) more.
                float reach = cue.Style is Style.Strike or Style.Melt ? 1.6f : 2.06f;
                if (stamps.Outside(at, radius * reach)) continue;
                if (cue.Style == Style.Melt)
                {
                    float glow = 1-Mathf.SmoothStep(.04f,.77f,age);
                    var area = Square196(at,radius*1.72f);
                    stamps.Draw("pr_melt_lip",area,rotation,new Color(Colors.White,1-Mathf.SmoothStep(.65f,1,age)));
                    if (glow > 0)
                        stamps.Draw("pr_melt_pool",area,rotation,
                            new Color(meltCold.Lerp(meltHot,glow),glow*Soften(1)));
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
                    stamps.Draw("pr_melt_sparks",Square196(at,radius*(.45f+1.74f*spread)),rotation,color);
                    if (cue.Owner<=0 || strikes<=0) continue;
                    if (!laser && age>.08f)
                    {
                        float hot = Mathf.SmoothStep(.08f,.19f,age)*(1-Mathf.SmoothStep(.36f,1,age));
                        stamps.Draw("pr_flash_spall",Square196(at,radius*(.22f+1.58f*age)),
                            rotation+.29f*age,new Color(1,1-.4f*age,1-.58f*age,Soften(hot)));
                        --strikes;
                    }
                    else if (laser && age<.38f)
                    {
                        // A brief cyan ablation flash leaves the separately
                        // attached, longer lived molten lip visible underneath.
                        float heat = 1-Mathf.SmoothStep(.04f,.38f,age);
                        stamps.Draw("pr_blast_igniter",Square196(at,radius*(.62f+1.5f*spread)),
                            rotation,new Color(.34f,.93f,1,Soften(.86f*heat)));
                        --strikes;
                    }
                    continue;
                }
                DrawBlast(stamps,at,radius,age,cue.Seed,(int)cue.Style,full-- > 0);
            }
            stamps.End();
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
        if (surface.Cues.Advance(sim.CurrentSystem?.Id ?? -1,t.Tick,t.SimSeconds+t.Alpha*SimClock.StepSeconds,sim))
        {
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
        surface.Refresh(sim);
    }
}
