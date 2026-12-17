using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    // The impact is stored in ship coordinates. Its two fronts remain on the
    // moving shield, even after the ship turns or crosses another vessel.
    readonly record struct ShieldContact(Vector2 Point, float Angle, double Start);
    sealed class ShieldSkin
    {
        public readonly ShieldContact[] Hits = new ShieldContact[4];
        public int Count;
        public bool Online;
        public long Tick = -1;
        public double Transition = double.NegativeInfinity;
        public float Seam;
        public void Add(ShieldContact hit)
        {
            int slot = 0;
            for (int i = 0; i < Count; i++)
            {
                // A shotgun burst should produce one readable crest at each
                // contact instead of stacking flares on the very same pixels.
                if (hit.Start-Hits[i].Start < .09 && hit.Point.DistanceSquaredTo(Hits[i].Point)<144)
                {
                    Hits[i] = hit;
                    return;
                }
                if (Hits[i].Start < Hits[slot].Start) slot=i;
            }
            Hits[Count<Hits.Length ? Count++ : slot]=hit;
        }
    }

    static readonly ConditionalWeakTable<Ship,ShieldSkin> fields = new();

    static void TrackField(Ship ship, ShieldSkin skin, Simulation sim, Vector2 center, double now, bool log)
    {
        long tick=sim.Clock.Tick;
        if (skin.Tick==tick) return;
        bool online=ship.Shield>0 && ship.ShieldMax>0;
        if (tick<skin.Tick || skin.Tick<0)
        {
            skin.Count=0;
            skin.Online=online;
            skin.Transition=double.NegativeInfinity;
        }
        bool broke=false;
        if (sim.Events.Count!=0)
        {
            var index=battleIndices.GetOrCreateValue(sim);
            for (int i=index.First(sim,ship.Id); i>=0; i=index.Next(i))
            {
                var e=sim.Events[i];
                // ShieldBreak is centred on the ship. Its paired ShieldHit is
                // the actual contact that starts the unzipping of the ring.
                if (e.Kind==CombatEventKind.ShieldBreak) { broke=true; continue; }
                if (e.Kind!=CombatEventKind.ShieldHit) continue;
                var point=Units.ToPixels(FlightModel.Rotate(e.Position-ship.Position,-ship.Angle));
                skin.Seam=(point-center).Angle();
                skin.Add(new ShieldContact(point,skin.Seam,now));
                if (log) GD.Print($"[Field] hit tick={tick} local={point} shield={ship.Shield:F2}");
            }
        }
        if (skin.Online!=online || broke && !online)
        {
            skin.Online=online;
            skin.Transition=now;
            if (log) GD.Print($"[Field] {(online?"reform":"break")} tick={tick} shield={ship.Shield:F2}");
        }
        skin.Tick=tick;
    }

    static void ShieldWave(CanvasItem layer, ShipView view, Ship ship)
    {
        if (ship.Disabled || ship.Destroyed || capturing || view.GetParent() is EditorScreen) return;
        if (ship.ShieldMax<=0 && !fields.TryGetValue(ship,out _)) return;
        var d=ship.Design;
        var center=-Units.ToPixels(d.Stats.CenterOfMass);
        float radius=(d.Radius-d.Stats.CenterOfMass.Length())*Units.PixelsPerUnit+6f;
        if (radius<=0) return;
        float fill=ship.ShieldMax<=0?0:Mathf.Clamp(ship.Shield/ship.ShieldMax,0,1);
        float recent=Mathf.Clamp(ship.ShieldRegenTimer/3f,0,1);
        // Far ships only need a single faint perimeter. An intact shield
        // remains visible at low detail on the player's own vessel.
        bool detail=Gfx.Q>0 && (view.IsPlayer || ships<25 && !CompactView(view));
        if ((scene ?? Session.Sim) is not {} sim) return;
        var skin=fields.GetOrCreateValue(ship);
        double now=sim.Clock.SimSeconds+sim.Clock.Alpha*SimClock.StepSeconds;
        TrackField(ship,skin,sim,center,now,trace && view.IsPlayer);
        float elapsed=(float)(now-skin.Transition);
        bool collapsing=!skin.Online && elapsed<.68f;
        bool forming=skin.Online && elapsed<1.18f;
        if (!skin.Online && !collapsing) { skin.Count=0; return; }

        float fade=collapsing?1-Mathf.SmoothStep(0,.4f,elapsed):
                   forming?Mathf.SmoothStep(.2f,1.17f,elapsed):1;
        float brightness=(.07f+.16f*fill+Soften(.27f*recent))*fade;
        if (brightness>.01f && (detail || view.IsPlayer || recent>.01f || collapsing || forming))
            Boundary(layer,center,radius,new Color(.52f,.89f,1,brightness),"shield");

        // Sixteen hand-authored curved plates. Low charge opens dark gaps
        // in alternate groups. On failure the split travels away from the hit,
        // and on regeneration the field latches back from the opposite side.
        if (detail)
        {
            const float step=Mathf.Tau/16;
            float baseGlow=(.066f+.24f*fill+Soften(.35f*recent));
            for(int k=0;k<16;k++)
            {
                float angle=k*step;
                float pulse=baseGlow*(.22f+.78f*Mathf.SmoothStep(0,.28f,fill-.17f*(k%4)));
                float bend=0;
                float reach=radius;
                var axis=Vector2.FromAngle(angle);
                Color hue=Colors.White;
                if (collapsing || forming)
                {
                    float dist=Mathf.Abs(Mathf.AngleDifference(skin.Seam,angle))/Mathf.Pi;
                    if (collapsing)
                    {
                        float t=Mathf.Clamp((elapsed-dist*.31f)/.36f,0,1);
                        if(t>=1)continue;
                        reach*=1-.24f*t*t;
                        bend=(k%2==0?1:-1)*t*t*.67f;
                        pulse=Soften((.5f+.44f*Mathf.Sin(t*Mathf.Pi))*(1-t));
                        hue=new Color(.85f,.74f,1);
                        if (t>0)
                        {
                            // The contact unzips the field along its tangent.
                            // Cracks enter and disappear before the tiles drift.
                            float tear=Mathf.SmoothStep(0,.12f,t)*(1-Mathf.SmoothStep(.32f,.84f,t));
                            if (tear>.015f)
                                Mount197(layer,"pr_field_crack",Square196(center+axis*reach,.44f*reach),
                                         angle+Mathf.Pi*.5f+bend,new Color(Colors.White,Soften(tear)));
                        }
                        if (t>0 && !gentle)
                        {
                            var pos=center+axis.Rotated(bend*.18f)*radius*(1+.14f*t);
                            Mount197(layer,"pr_field_shard",Square196(pos,radius*.123f),angle+4*bend,
                                     new Color(hue,.87f*(1-t)));
                        }
                    }
                    else
                    {
                        float t=Mathf.Clamp((elapsed-(1-dist)*.71f)/.46f,0,1);
                        if (t<=0)continue;
                        reach*=1-.19f*(1-t)*(1-t);
                        pulse=pulse*t+Soften(.69f*Mathf.Sin(t*Mathf.Pi));
                        hue=new Color(.68f,1,.94f);
                        if (t<1)
                            Mount197(layer,"pr_field_stitch",Square196(center+axis*reach,.41f*reach),
                                     angle+Mathf.Pi*.5f,new Color(Colors.White,Soften(Mathf.Sin(t*Mathf.Pi))));
                    }
                }
                if(pulse>.015f)
                    Mount197(layer,"pr_field_facet",Square196(center+axis*reach,.391f*reach),
                             angle+Mathf.Pi*.5f+bend,new Color(hue,pulse));
            }
        }

        int kept=0;
        for (int i=0;i<skin.Count;i++)
        {
            var hit=skin.Hits[i];
            float t=(float)(now-hit.Start)/.54f;
            if(t>=1 || t<0)continue;
            skin.Hits[kept++]=hit;
            if (!detail && i>0)continue;
            float gain=Soften(1-t);
            float crest=Mathf.Clamp(radius*.39f,9,110);
            float spark=1-Mathf.SmoothStep(.015f,.54f,t);
            if (spark>0)
                Mount197(layer,"pr_field_touch",Square196(hit.Point,crest*(.47f+t)),
                         hit.Angle+Mathf.Pi*.25f,new Color(Colors.White,gain*spark));
            if (detail && skin.Online && t<.63f)
            {
                float stress=Soften((1-.56f*fill)*(1-Mathf.SmoothStep(.14f,.63f,t)));
                var rim=center+Vector2.FromAngle(hit.Angle)*radius;
                Mount197(layer,"pr_field_crack",Square196(rim,crest*(.61f+t)),hit.Angle+Mathf.Pi*.5f,
                         new Color(Colors.White,stress));
            }
            float arc=(1-(1-t)*(1-t))*1.54f;
            // The crest is authored left-to-right. Flip the negative front
            // across its local tangent without reversing the outward bevel.
            for(int side=-1;side<=1;side+=2)
            {
                float a=hit.Angle+arc*side;
                var pos=center+Vector2.FromAngle(a)*radius;
                layer.DrawSetTransform(pos,a+Mathf.Pi*.5f,new Vector2(side,1));
                layer.DrawTextureRect(GridTexture("pr_field_crest"),FxArea(Vector2.Zero,crest*(.5f+.23f*t)),
                                      false,new Color(Colors.White,gain*.95f));
            }
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
        }
        skin.Count=kept;
    }
}
