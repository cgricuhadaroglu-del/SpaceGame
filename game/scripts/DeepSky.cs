using Godot;
using System.Runtime.CompilerServices;

namespace Uzay.Game;

/// <summary>All views share the same authored star fields and independent gas banks.</summary>
internal static class DeepSky
{
    private readonly record struct SkyKey(Vector2 Size,Vector2 Camera,float Zoom,int Seed,
                                          Color Tint,bool Compact,Vector2I Pixels,bool Hdr);
    // Only the five non-animated layers are reused. Each viewport owns at most
    // one buffer. A moving camera always returns to the original layers immediately.
    private sealed class SkyStill
    {
        internal SkyKey Key;
        internal int Hold, Moving;
        internal int Submitted;
        internal SubViewport? Buffer;
        internal bool Queued;

        internal bool Draw(Background owner,SkyKey key)
        {
            if (Key != key)
            {
                Key=key;
                Hold=0;
                if (Buffer!=null && (++Moving>=12 || Buffer.Size!=key.Pixels || Buffer.UseHdr2D!=key.Hdr))
                {
                    Buffer.QueueFree();
                    Buffer=null;
                }
                return false;
            }
            if (++Hold<5) return false;
            Moving=0;
            if (Hold==5 && !Queued)
            {
                Queued=true;
                Callable.From(()=>
                {
                    Queued=false;
                    if (!GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree() || Key!=key) return;
                    if (Buffer==null)
                    {
                        Buffer=new SubViewport { Size=key.Pixels, UseHdr2D=key.Hdr, Disable3D=true,
                            GuiDisableInput=true, RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled };
                        owner.AddChild(Buffer);
                        var sheet=new Node2D { TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps };
                        sheet.Draw+=()=>Layers(sheet,Key.Size,Key.Camera,Key.Zoom,Key.Seed,Key.Tint,
                                                     0,false,Key.Compact,false,true);
                        Buffer.AddChild(sheet);
                    }
                    var back=Buffer.GetChild<Node2D>(0);
                    back.Scale=(Vector2)key.Pixels/key.Size;
                    back.QueueRedraw();
                    Submitted=Engine.GetFramesDrawn();
                    Buffer.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
                }).CallDeferred();
                return false;
            }
            if (Queued || Buffer==null || Engine.GetFramesDrawn()<=Submitted) return false;
            owner.DrawTextureRect(Buffer.GetTexture(),new Rect2(Vector2.Zero,key.Size),false);
            return true;
        }
    }

    private static readonly ConditionalWeakTable<Background,SkyStill> Stills=new();

    internal static void Draw(CanvasItem target, Vector2 size, Vector2 camera, float zoom, int seed,
                              Color tint, float time, bool reduced, bool compact = false, bool retain = false)
    {
        if (size.X < 1 || size.Y < 1) return;
        bool reused=false;
        if (retain && target is Background flight)
        {
            var viewport=flight.GetViewport();
            var pixels=(Vector2I)viewport.GetTexture().GetSize();
            if (pixels.X>0 && pixels.Y>0 && (long)pixels.X*pixels.Y<=4194304)
                reused=Stills.GetOrCreateValue(flight).Draw(flight,
                    new(size,camera,zoom,seed,tint,compact,pixels,viewport.UseHdr2D));
        }
        Layers(target,size,camera,zoom,seed,tint,time,reduced,compact,reused,false);
    }

    private static void Layers(CanvasItem target, Vector2 size, Vector2 camera, float zoom, int seed,
                               Color tint, float time, bool reduced, bool compact, bool reused, bool stillOnly)
    {
        var half = size * .5f;
        var side = Vector2.One * Mathf.Max(size.X, size.Y);
        if(!reused) target.DrawTextureRect(GridArt.Get("pr_night"), new Rect2(half - side * .5f, side), false);
        var eye = new System.Numerics.Vector2(camera.X, camera.Y);
        float density = Mathf.Clamp(size.Y / 880f, .78f, 1.65f);
        float contrast = compact ? .52f : 1;
        float angle = SkyMotion.Phase(seed, 21) * Mathf.Pi;
        Color light = Colors.White.Lerp(tint, .4f);

        var screen = target.GetScreenTransform();
        float densityScale = Mathf.Min(screen.X.Length(), screen.Y.Length());

        void Sheet(string sprite, SkyMotion.Plane plane, uint lane, float alpha, float scale = 1, float turn = 0)
        {
            var (point, pitch) = SkyMotion.Project(plane, eye, zoom, seed, lane, density);
            var origin = half + new Vector2(point.X, point.Y);
            float span = pitch * scale;
            float margin = span * .5f * (Mathf.Abs(Mathf.Cos(turn)) + Mathf.Abs(Mathf.Sin(turn)));
            var extent = new Vector2(span, span);
            var image = GridArt.Get(sprite);
            var color = new Color(light, alpha * contrast);
            var sheet = SkySheets.For(sprite,span*densityScale,image.GetWidth());
            var scaleToCell = new Transform2D(new Vector2(span,0), new Vector2(0,span),Vector2.Zero);
            var cell = new Rect2(-extent * .5f, extent);
            float x0 = origin.X - pitch * Mathf.Floor((origin.X + margin) / pitch);
            float y0 = origin.Y - pitch * Mathf.Floor((origin.Y + margin) / pitch);
            for (float y = y0; y < size.Y + margin; y += pitch)
            for (float x = x0; x < size.X + margin; x += pitch)
            {
                if (x + margin <= 0 || y + margin <= 0) continue;
                target.DrawSetTransform(new Vector2(x, y), turn, Vector2.One);
                if (sheet != null)
                {
                    target.DrawMesh(sheet,image,scaleToCell,color);
                    continue;
                }
                target.DrawTextureRect(image, cell, false, color);
            }
        }

        if (!reused)
        {
            Sheet("pr_star_far", SkyMotion.Far, 1, .92f);
            Sheet("pr_veil_bank", SkyMotion.Bank, 2, .76f, 1.16f, angle);
            Sheet("pr_veil_rift", SkyMotion.Rift, 3, .67f, 1.07f, angle - .32f);
            Sheet("pr_star_mid", SkyMotion.Middle, 4, .95f);
            if (!compact)
                Sheet("pr_veil_plume", SkyMotion.Plume, 5, .64f, .95f, angle + .54f);
        }
        if (stillOnly)
        {
            target.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            return;
        }
        float pulse = reduced || compact ? 0 : .063f * Mathf.Sin(time * .87f + angle);
        Sheet("pr_star_near", SkyMotion.Near, 6, .93f + pulse);
        if (!compact) Sheet("pr_drift", SkyMotion.Dust, 7, reduced ? .29f : .64f);
        target.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
