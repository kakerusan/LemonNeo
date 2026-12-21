using SkiaSharp;

namespace LemonNeo.Plugin.LyricEffects;

internal sealed partial class LyricStage
{
    private sealed partial class Scenery
    {
        private void Prism(SKCanvas canvas, SKPaint paint)
        {
            canvas.Translate(W / 2, H / 2);
            canvas.RotateDegrees(-18 + 7 * E);
            for (var i = -3; i < 4; i++)
            {
                paint.Color = ColorAt(i + 4 + frame.Key.Index).WithAlpha(142);
                var y = Moving ? MathF.Sin(T * .55f + i * 1.61f) * .28f : 0;
                canvas.DrawRoundRect((i - .5f) * W * .232f, H * (y - .58f), W * .255f, H * 1.16f, 32, 32, paint);
            }
            var pitch = Math.Max(10, W / 75);
            paint.Color = Ink.WithAlpha(105);
            for (var x = -W * .55f; x < W * .55f; x += pitch)
            for (var y = -H * .6f; y < H * .6f; y += pitch)
                canvas.DrawCircle(x, y, pitch * (.19f + .11f * MathF.Cos(x * .025f + P * 5)), paint);
        }

        private void Contours(SKCanvas canvas, SKPaint paint)
        {
            canvas.Translate(W * (.5f + .054f * E), H * .5f);
            canvas.RotateDegrees(E * 16 + (frame.Key.Index % 5) * 72);
            paint.Style = SKPaintStyle.Stroke;
            using var path = new SKPath();
            var phase = Moving ? T * .57f : frame.Key.Index;
            var radius = Math.Min(W, H);
            for (var layer = 0; layer < 19; layer++)
            {
                path.Rewind();
                var r = radius * (.21f + layer * .016f);
                for (var i = 0; i <= 96; i++)
                {
                    var angle = i * MathF.Tau / 96;
                    var wave = (1 + .14f * MathF.Sin(angle * 3 + phase + layer * .18f) +
                        .1f * MathF.Cos(angle * 6 - phase * .66f)) * r;
                    var x = wave * MathF.Cos(angle);
                    var y = wave * MathF.Sin(angle);
                    if (i == 0) path.MoveTo(x, y);
                    else path.LineTo(x, y);
                }
                path.Close();
                paint.Color = (layer % 6 == 0 ? Gold : Mint).WithAlpha((byte)(65 + layer * 6));
                paint.StrokeWidth = layer == 17 ? 4 : 1;
                canvas.DrawPath(path, paint);
            }
            if (!Moving) return;
            paint.Style = SKPaintStyle.Fill;
            for (var i = 0; i < 95; i++)
            {
                var r = radius * (.33f + Random(i) * .46f);
                paint.Color = Gold.WithAlpha(146);
                canvas.DrawCircle(r * MathF.Cos(i), r * MathF.Sin(i + T * .15f), 1 + Random(i + 41) * 3, paint);
            }
        }

        private void StageLights(SKCanvas canvas, SKPaint paint)
        {
            for (var i = 0; i < 3; i++)
            {
                var x = W * (.17f + .33f * i);
                var end = W * (.12f + P * .76f) + (i - 1) * W * .14f;
                var color = ColorAt(i + 1).WithAlpha((byte)(88 + Bass * 90));
                using var path = new SKPath();
                path.MoveTo(x, -6);
                path.LineTo(end + W * .20f, H * .9f);
                path.LineTo(end - W * .20f, H * .9f);
                path.Close();
                using var shader = SKShader.CreateLinearGradient(new(x, 0), new(end, H * .9f),
                    [color, color.WithAlpha(0)], null, SKShaderTileMode.Clamp);
                paint.Color = SKColors.White;
                paint.Shader = shader;
                canvas.DrawPath(path, paint);
                paint.Shader = null;
                Glow(canvas, paint, new SKPoint(x, 0), H * .19f, color);
            }
            Glow(canvas, paint, new SKPoint(W * (.1f + P * .8f), H * .5f), H * .45f, Gold.WithAlpha(158));
            if (!Moving) return;
            for (var i = 1; i <= 85; i++)
            {
                var y = Fraction(Random(i) - T * .034f);
                if (y is > .34f and < .64f) continue;
                paint.Color = Gold.WithAlpha((byte)(90 + 100 * Random(153 + i)));
                canvas.DrawCircle(Random(i + 81) * W + 8 * MathF.Cos(T + i), y * H, .8f + 2 * Random(i), paint);
            }
        }

        private void Fireworks(SKCanvas canvas, SKPaint paint)
        {
            if (!Moving) return;
            for (var burst = 0; burst < 5; burst++)
            {
                var age = Fraction(P * 1.45f + .24f * burst);
                var x = W * (.12f + .19f * burst);
                var y = H * (burst % 2 == 0 ? .18f : .79f);
                var r = Math.Min(W, H) * (.136f + .1f * Bass);
                var color = ColorAt(burst + frame.Key.Index).WithAlpha((byte)(255 * (1 - age * age)));
                Glow(canvas, paint, new SKPoint(x, y), r, color.WithAlpha((byte)(75 * (1 - age))));
                for (var i = 0; i < 39; i++)
                {
                    var a = i * MathF.Tau / 39;
                    var velocity = r * (1 + Random(i + burst * 53));
                    SKPoint At(float t) => new(x + velocity * MathF.Cos(a) * t,
                        y + velocity * MathF.Sin(a) * t + r * t * t * .66f);
                    var head = At(age);
                    var tail = At(Math.Max(0, age - .075f));
                    Line(canvas, paint, color, head.X, head.Y, tail.X, tail.Y, 1.5f);
                    canvas.DrawCircle(head, 2.2f * (1 - age), paint);
                }
            }
        }

        private void Rain(SKCanvas canvas, SKPaint paint)
        {
            var pad = Math.Min(W, H) * .062f;
            paint.Color = Sky.WithAlpha(42);
            canvas.DrawRoundRect(pad, pad, W - 2 * pad, H - 2 * pad, 28, 28, paint);
            Line(canvas, paint, Sky.WithAlpha(110), pad, H - pad, W - pad, H - pad, 2);
            for (var i = 0; i < 18; i++)
            {
                var r = H * (.023f + Random(i) * .086f);
                Glow(canvas, paint, new SKPoint(W * Random(i + 60), H * (.67f + .23f * Random(i + 115))),
                    r, ColorAt(i).WithAlpha(119));
            }
            if (!Moving) return;
            for (var i = 1; i <= 108; i++)
            {
                var k = Random(i);
                var x = W * Random(i + 42);
                var y = Fraction(T * (.04f + k * .146f) + Random(i + 3)) * H;
                if (x > W * .07f && x < W * .93f && y > H * .31f && y < H * .72f) continue;
                Line(canvas, paint, Sky.WithAlpha(123), x, y, x + k, y - k * 24, 1 + k);
                paint.Color = Mint.WithAlpha(114);
                canvas.DrawOval(x, y, 1 + k * 2, 1 + k * 3.2f, paint);
            }
        }

        private void PixelWorld(SKCanvas canvas, SKPaint paint)
        {
            var size = Math.Max(2, MathF.Floor(Math.Min(W / 114, H / 65)));
            var floor = H * .84f;
            paint.IsAntialias = false;
            for (var i = 0; i < W / size; i++)
            {
                var rise = MathF.Floor(3 * MathF.Cos(i * .14f + (Moving ? T * .6f : 0)) + 4);
                paint.Color = Sky.WithAlpha(103);
                canvas.DrawRect(i * size, floor - rise * size, size, rise * size, paint);
            }
            Line(canvas, paint, Mint, 0, floor, W, floor, size);
            // Original little radio with two eyes and an aerial.
            var jump = Moving ? MathF.Round(Bass * 3 + MathF.Abs(MathF.Sin(T * 4))) : 0;
            var cx = W * .68f;
            var cy = floor - (10 + jump) * size;
            ReadOnlySpan<int> radio = [0x002, 0x004, 0x008, 0x7fe, 0xfff, 0xddd, 0xfff, 0xf8f, 0x7fe, 0x204];
            for (var row = 0; row < radio.Length; row++)
            for (var bit = 0; bit < 12; bit++)
            {
                if ((radio[row] & 1 << bit) == 0) continue;
                paint.Color = row > 2 ? Gold : Rose;
                canvas.DrawRect(cx + bit * size, cy + row * size, size, size, paint);
            }
            for (var i = 1; i <= 34; i++)
            {
                var x = Fraction(Random(i) - (Moving ? T * .015f : 0)) * W;
                var y = Random(i + 6) * H * .32f;
                var color = ColorAt(i).WithAlpha(175);
                Line(canvas, paint, color, x - size, y, x + size, y, size * .46f);
                Line(canvas, paint, color, x, y - size, x, y + size, size * .46f);
            }
        }
    }
}
