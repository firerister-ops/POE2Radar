using System.Numerics;
using POE2Radar.Core.Game;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using Vec = System.Numerics.Vector2;

namespace POE2Radar.Overlay;

internal readonly record struct RenderContext(int WindowWidth, int WindowHeight,
    POE2Radar.Core.Game.Vector3? PlayerWorld, float[]? CameraMatrix, IReadOnlyList<SelectedPath> SelectedPaths);

public sealed partial class OverlayRenderer : IDisposable
{
    private readonly OverlayWindow _window;
    private readonly ID2D1SolidColorBrush _bPath, _marker, _text;
    private readonly IDWriteTextFormat _font;
    private readonly TerrainBitmap _terrain;
    private bool _visible;

    public OverlayRenderer(OverlayWindow window)
    {
        _window = window;
        var rt = window.RenderTarget;
        _bPath = rt.CreateSolidColorBrush(PathColor(0));
        _marker = rt.CreateSolidColorBrush(new Color4(0.95f, 0.35f, 0.95f, 1));
        _text = rt.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 1f));
        _font = window.DWriteFactory.CreateTextFormat("Segoe UI", null, FontWeight.SemiBold,
            FontStyle.Normal, FontStretch.Normal, 13f, "ru-ru");
        _terrain = new TerrainBitmap(rt);
    }

    public void Clear()
    {
        if (!_visible) return;
        var rt = _window.RenderTarget;
        rt.BeginDraw();
        rt.Clear(OverlayWindow.ChromaKey);
        rt.EndDraw();
        _window.Present();
        _visible = false;
    }

    public void Draw(Vec player, Poe2Live.MapUi map, uint hash, Poe2Live.TerrainData? terrain,
        IReadOnlyList<Poe2Live.Landmark> marks, IReadOnlyList<(int x, int y)> points,
        POE2Radar.Core.Game.Vector3? world, float[]? camera)
    {
        var ctx = new RenderContext(_window.Width, _window.Height, world, camera,
            points.Count == 0 ? [] : [new SelectedPath(0, points)]);
        var rt = _window.RenderTarget;
        rt.BeginDraw();
        rt.Clear(OverlayWindow.ChromaKey);
        rt.TextAntialiasMode = Vortice.Direct2D1.TextAntialiasMode.Grayscale;
        try
        {
            if (map.IsVisible)
            {
                var center = new Vec(_window.Width * .5f + map.ShiftX, _window.Height * .5f + map.ShiftY - 20);
                var scale = map.Zoom * (_window.Height / 677f);
                if (terrain is not null)
                {
                    _terrain.EnsureBuiltRaw(terrain.Walkable, terrain.Width, terrain.Height, hash,
                        false, new TerrainBitmap.TerrainStyle(130,100,80,30,255,220,60,180));
                    if (_terrain.Bitmap is { } bitmap)
                    {
                        var origin = Project(Vec.Zero, player, center, scale);
                        var x = (Project(new Vec(terrain.Width, 0), player, center, scale) - origin) / terrain.Width;
                        var y = (Project(new Vec(0, terrain.Height), player, center, scale) - origin) / terrain.Height;
                        var previous = rt.Transform;
                        rt.Transform = new Matrix3x2(x.X, x.Y, y.X, y.Y, origin.X, origin.Y);
                        try { rt.DrawBitmap(bitmap, 1f, BitmapInterpolationMode.Linear, new Rect(0,0,terrain.Width,terrain.Height)); }
                        finally { rt.Transform = previous; }
                    }
                }
                foreach (var mark in marks)
                {
                    var p = Project(mark.Center, player, center, scale);
                    rt.FillEllipse(new Ellipse(p, 4, 4), _marker);
                    rt.DrawText(mark.CuratedName ?? mark.Name, _font, new Rect(p.X+7,p.Y-9,p.X+250,p.Y+10),
                        _text, DrawTextOptions.Clip);
                }
                DrawPaths(rt, ctx, player, center, scale);
            }
            else DrawPathsWorld(rt, ctx);
        }
        finally { rt.EndDraw(); }
        _window.Present();
        _visible = true;
    }

    public void Dispose()
    {
        _terrain.Dispose();
        _bPath.Dispose();
        _marker.Dispose();
        _text.Dispose();
        _font.Dispose();
    }
}
