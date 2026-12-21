using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using SkiaSharp;

namespace LemonNeo.Plugin.LyricEffects;

internal sealed partial class LyricStage
{
    // Immutable draw command. The compositor can finish a frame after a song or view has changed.
    private sealed class DotField(Size size, SKPoint[] points, float pitch, SceneFrame frame, double edge, double fade)
        : ICustomDrawOperation
    {
        public Rect Bounds => new Rect(size).Inflate(size.Height);
        public bool HitTest(Point point) => false;
        public bool Equals(ICustomDrawOperation? other) => false;
        public void Dispose() { }

        public void Render(ImmediateDrawingContext context)
        {
            if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } feature) return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            using var paint = new SKPaint { IsAntialias = true };
            var e = (float)frame.Enter;
            var cx = (float)size.Width * .5f;
            var cy = (float)size.Height * .5f;
            var ahead = frame.Key.Dark ? new SKColor(176, 195, 219) : new SKColor(53, 72, 98);
            var lit = frame.Key.Dark ? new SKColor(101, 255, 226) : new SKColor(0, 69, 71);
            if (fade < 1)
                lit = new SKColor((byte)(ahead.Red + (lit.Red - ahead.Red) * fade),
                    (byte)(ahead.Green + (lit.Green - ahead.Green) * fade),
                    (byte)(ahead.Blue + (lit.Blue - ahead.Blue) * fade));
            foreach (var dot in points)
            {
                var x = dot.X - cx;
                var y = dot.Y - cy;
                var z = 1 + e * (1 + x / Math.Max(cx, 1) * .6f + MathF.Sin(y * .8f) * .23f);
                paint.Color = dot.X <= edge ? lit : ahead;
                var radius = Math.Max(.62f, pitch * .438f / z);
                canvas.DrawCircle(cx + x / z, cy + y / z + e * MathF.Cos(x) * cy, radius, paint);
            }
        }
    }

    private sealed partial class Scenery(SceneFrame frame, double level) : ICustomDrawOperation
    {
        public Rect Bounds => new(frame.Key.Size);
        public bool HitTest(Point point) => false;
        public bool Equals(ICustomDrawOperation? other) => false;
        public void Dispose() { }

        private float W => (float)frame.Key.Size.Width;
        private float H => (float)frame.Key.Size.Height;
        private float T => (float)frame.Seconds;
        private float P => (float)frame.Progress;
        private float E => (float)frame.Enter;
        private float Bass => (float)level;
        private bool Dark => frame.Key.Dark;
        private bool Moving => frame.Background;
        private SKColor Mint => Dark ? new(109, 246, 217) : new(0, 116, 116);
        private SKColor Gold => Dark ? new(255, 201, 123) : new(183, 74, 40);
        private SKColor Rose => Dark ? new(255, 129, 177) : new(170, 42, 90);
        private SKColor Sky => Dark ? new(143, 182, 255) : new(39, 82, 178);
        private SKColor Ink => Dark ? new(9, 16, 36) : new(240, 248, 255);
        private SKColor ColorAt(int i) => (i % 4) switch { 0 => Mint, 1 => Rose, 2 => Sky, _ => Gold };

        public void Render(ImmediateDrawingContext context)
        {
            if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } feature) return;
            using var lease = feature.Lease();
            var canvas = lease.SkCanvas;
            using var restore = new SKAutoCanvasRestore(canvas, true);
            canvas.ClipRect(SKRect.Create(W, H));
            using var paint = new SKPaint { IsAntialias = true };
            switch (frame.Key.Style)
            {
                case Style.Clock: Dial(canvas, paint); break;
                case Style.Orbit: Orbits(canvas, paint); break;
                case Style.Marquee: Dots(canvas, paint); break;
                case Style.Town: Street(canvas, paint); break;
                case Style.Prism: Prism(canvas, paint); break;
                case Style.Ink: Contours(canvas, paint); break;
                case Style.Spotlight: StageLights(canvas, paint); break;
                case Style.Fireworks: Fireworks(canvas, paint); break;
                case Style.Mist: Rain(canvas, paint); break;
                case Style.Tuning: PixelWorld(canvas, paint); break;
            }
        }

        private static float Fraction(float x) => x - MathF.Floor(x);
        private static float Random(int seed) => Fraction(MathF.Sin(seed * 12.9898f + 3.7f) * 43758.545f);
        private static void Line(SKCanvas c, SKPaint p, SKColor color, float x, float y, float x1, float y1,
            float stroke = 1)
        {
            p.Color = color;
            p.StrokeWidth = stroke;
            c.DrawLine(x, y, x1, y1, p);
        }

        private static void Glow(SKCanvas canvas, SKPaint paint, SKPoint center, float radius, SKColor color)
        {
            using var gradient = SKShader.CreateRadialGradient(center, radius,
                [color, color.WithAlpha(0)], null, SKShaderTileMode.Clamp);
            paint.Color = SKColors.White;
            paint.Shader = gradient;
            canvas.DrawCircle(center, radius, paint);
            paint.Shader = null;
        }

        private void Dial(SKCanvas canvas, SKPaint paint)
        {
            var r = Math.Min(W * .46f, H * .46f);
            var x = frame.Key.Immersive ? W / 2 : W * .19f;
            var y = H / 2;
            var turn = P * (frame.Key.Immersive ? MathF.Tau : MathF.PI) - MathF.PI / 2;
            for (var i = 0; i < 120; i++)
            {
                var a = i * MathF.Tau / 120 - MathF.PI / 2 - (1 - E) * MathF.PI / 30;
                var dx = MathF.Cos(a);
                var dy = MathF.Sin(a);
                if (!frame.Key.Immersive && dx < 0) continue;
                var len = i % 10 == 0 ? .13f : i % 5 == 0 ? .075f : .022f;
                Line(canvas, paint, i / 120f <= P ? Gold : Sky.WithAlpha(145),
                    x + dx * r, y + dy * r, x + dx * r * (1 - len), y + dy * r * (1 - len), i % 10 == 0 ? 3 : 1);
            }
            Line(canvas, paint, Gold, x, y, x + r * .88f * MathF.Cos(turn), y + r * .88f * MathF.Sin(turn), 2);
            paint.Color = Gold;
            canvas.DrawCircle(x, y, 5, paint);
        }

        private void Orbits(SKCanvas canvas, SKPaint paint)
        {
            canvas.Translate(W / 2, H / 2);
            canvas.RotateDegrees(-13 + E * 6);
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = 1.2f;
            for (var i = 0; i < 3; i++)
            {
                var rx = W * (.42f - .04f * i);
                var ry = H * (.29f + .057f * i);
                paint.Color = ColorAt(i).WithAlpha(100);
                canvas.DrawOval(0, 0, rx, ry, paint);
                var t = T * .42f + i * 2f;
                paint.Style = SKPaintStyle.Fill;
                canvas.DrawCircle(rx * MathF.Cos(t), ry * MathF.Sin(t), 4, paint);
                paint.Style = SKPaintStyle.Stroke;
            }
        }

        private void Dots(SKCanvas canvas, SKPaint paint)
        {
            // Star field moves independently behind the projected glyphs.
            canvas.Translate(W / 2, H / 2);
            if (Moving)
            {
                for (var i = 0; i < 130; i++)
                {
                    var z = .25f + 2 * Fraction(Random(i) - T * .16f);
                    paint.Color = ColorAt(i).WithAlpha((byte)(170 / (1 + z)));
                    canvas.DrawCircle((Random(i + 12) - .5f) * W / z, (Random(i + 381) - .5f) * H / z, 2 / z, paint);
                }
            }
        }

        private void Street(SKCanvas canvas, SKPaint paint)
        {
            // The road and buildings share a vanishing point. Near signs move faster than the skyline.
            var scroll = Moving ? .04f * MathF.Sin(T * .61f) + E * .09f : 0;
            var cx = W * (.5f + scroll);
            var horizon = H * .56f;
            Glow(canvas, paint, new SKPoint(cx, horizon), H * .67f, Rose.WithAlpha(140));
            for (var layer = 0; layer < 3; layer++)
            {
                var pitch = W * (.055f + .038f * layer);
                for (var i = -13; i <= 13; i++)
                {
                    if (Math.Abs(i) < 1 + layer) continue;
                    var x = W * .5f + (i - .5f) * pitch + scroll * W * (layer + 1) * .46f;
                    if (x > W || x + pitch < 0) continue;
                    var bottom = H * (.63f + layer * .126f);
                    var top = H * (.035f + Random(i + 49 * layer) * .35f);
                    paint.Color = Ink.WithAlpha((byte)(146 + 48 * layer));
                    canvas.DrawRect(x, top, pitch - 2, bottom - top, paint);
                    for (var row = 0; row < 10; row++)
                    for (var col = 0; col < 4; col++)
                    {
                        if (Random(row * 5 + col + i) > .52f) continue;
                        paint.Color = ColorAt(layer + col).WithAlpha(124);
                        canvas.DrawRect(x + pitch * (.085f + .22f * col), top + (row + 1) * (bottom - top) / 12,
                            pitch * .126f, Math.Max(2, H * .009f), paint);
                    }
                    if (layer == 0) continue;
                    var sx = i > 0 ? x : x + pitch * .78f;
                    paint.Color = ColorAt(Math.Abs(i) + layer);
                    canvas.DrawRoundRect(sx, top + 8, pitch * .21f, H * .21f, 3, 3, paint);
                    for (var j = 0; j < 4; j++)
                        Line(canvas, paint, Ink, sx + pitch * .04f, top + 18 + H * j * .05f,
                            sx + pitch * .17f, top + 20 + H * j * .05f, 3);
                }
            }
            for (var i = -5; i <= 5; i++)
                Line(canvas, paint, Mint.WithAlpha(90), cx, horizon, W * (.5f + i * .21f), H);
            for (var i = 0; i < 14; i++)
            {
                var depth = Fraction(i / 14f + (Moving ? T * .12f : 0));
                var y = horizon + (H - horizon) * depth * depth;
                Line(canvas, paint, Sky.WithAlpha(113), 0, y, W, y, 1 + depth);
            }
            Line(canvas, paint, Gold, 0, H * .824f, W, H * .824f, 2);
        }
    }
}
