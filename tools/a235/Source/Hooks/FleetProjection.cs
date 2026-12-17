using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;

namespace SpaceNext;

public static partial class Hooks
{
    sealed class Projection
    {
        public ulong Frame=ulong.MaxValue;
        public Rect2 Rect;
        public bool Valid;
        public bool Outside(Vector2 p,float reach) => Valid && FlightGeometry.Outside(
            Rect.Position.X,Rect.Position.Y,Rect.End.X,Rect.End.Y,p.X,p.Y,reach);
    }
    static readonly ConditionalWeakTable<CanvasItem, Projection> shotBounds = new();
    static int clippedRounds, clippedDetails, reducedFittings;

    // Evaluate once in the actual draw pass, after the camera's final pan.
    // Do not depend on the wider cull box from the simulation step.
    static bool HiddenRound(CanvasItem layer,Vector2 point,float scale)
    {
        var state=shotBounds.GetOrCreateValue(layer);
        if(state.Frame!=frame)
        {
            state.Frame=frame;
            state.Valid=false;
            var canvas=layer.GetGlobalTransformWithCanvas();
            var view=layer.GetViewportRect();
            if(view.HasArea() && canvas.IsFinite() && MathF.Abs(canvas.Determinant())>.000001f)
            {
                state.Rect=canvas.AffineInverse()*view.Grow(4);
                state.Valid=state.Rect.HasArea() && state.Rect.IsFinite();
            }
        }
        if(!state.Outside(point,FlightGeometry.RoundReach(scale)))return false;
        if(trace)clippedRounds++;
        return true;
    }

    // Skip only the transient equipment pass. Shield, engine plumes, the
    // static body and simulation effects have independent extents/lifetimes.
    static bool HiddenFittings(ShipView view, FlightGeometry geometry)
    {
        if(!crowd || NeedFull(view) || ShipView.ShowDebug || view.WarpStretch>.001f ||
           view.WarpAngle.HasValue || view.WarpOffset!=Vector2.Zero ||
           !tiers.TryGetValue(view,out var state) || state.Source!=null)return false;
        var xf=view.GetGlobalTransformWithCanvas();
        var rect=view.GetViewportRect();
        if(!rect.IsFinite() || !xf.IsFinite() || MathF.Abs(xf.Determinant())<.000001f)return false;
        // The design radius includes off-centre and rotated mounts. Keep
        // extra room for weapon recoil, flashes, debris and warning lights.
        float span=(view.Ship!.Design.Radius+geometry.LongMount*2+2)*Cell;
        float stretchX=xf.X.X*xf.X.X+xf.Y.X*xf.Y.X;
        float stretchY=xf.X.Y*xf.X.Y+xf.Y.Y*xf.Y.Y;
        float reach=span*MathF.Sqrt(MathF.Max(stretchX,stretchY))+24;
        if(!FlightGeometry.Outside(rect.Position.X,rect.Position.Y,rect.End.X,rect.End.Y,
                                  xf.Origin.X,xf.Origin.Y,reach))return false;
        state.CheckLive=true;
        if(trace)clippedDetails++;
        return true;
    }

    static bool DistantFittings(ShipView view) =>
        tiers.TryGetValue(view,out var state) && state.FineLod;
}
