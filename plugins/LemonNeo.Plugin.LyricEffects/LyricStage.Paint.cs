using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LemonNeo.Desktop.Abstractions.Lyrics;

namespace LemonNeo.Plugin.LyricEffects;

internal sealed partial class LyricStage
{
    private sealed partial class SceneLayout
    {
        private int _start;
        private bool _fade;
        private double _harmonyStart;
        private double _harmonyEnd;
        private Color _shadeColor;
        private IBrush? _shade;
        private readonly IBrush _feather = LyricBrushes.Fade(Colors.White, true, .17);

        public void Paint(DrawingContext context, SceneFrame frame, in LyricEffectFrame source,
            List<(Rect, int)> targets, ReadOnlySpan<float> spectrum)
        {
            var style = Key.Style;
            var (width, height) = Key.Size;
            var time = frame.Seconds;
            var enter = frame.Enter;
            var position = source.PositionMs;
            var usesSpectrum = style is Style.Monet or Style.Fireworks or Style.Spotlight or Style.Tuning;
            var audio = usesSpectrum ? spectrum : [];
            var level = 0d;
            for (var i = 0; i < Math.Min(audio.Length, 8); i++)
                if (float.IsFinite(audio[i])) level = Math.Max(level, Math.Clamp(audio[i], 0, 1));

            if (style is Style.Prism or Style.Ink or Style.Spotlight or Style.Fireworks or Style.Mist or
                Style.Tuning or Style.Marquee or Style.Town or Style.Clock or Style.Orbit)
                context.Custom(new Scenery(frame, level));

            if (style == Style.Monet)
            {
                if (Key.Immersive && width > 740)
                    Cover(context, source.Artwork, new Point(width * .189, height * .47), Math.Min(width * .26, height * .53));
                var track = new Rect(Hero.Left, height * .83, Hero.Width, 2);
                context.FillRectangle(_normal, track);
                context.FillRectangle(_accent, track.WithWidth(track.Width * frame.Progress));
                if (audio.Length > 0)
                {
                    var stride = track.Width / audio.Length;
                    for (var i = 0; i < audio.Length; i++)
                    {
                        if (!float.IsFinite(audio[i]) || audio[i] <= .002f) continue;
                        var h = height * .11 * Math.Clamp(audio[i], 0, 1);
                        context.FillRectangle(_accent, new Rect(track.X + i * stride, track.Y - h - 5, stride * .55, h));
                    }
                }
            }
            if (style == Style.Clock && Key.Immersive)
            {
                using (context.PushOpacity(.62))
                    Cover(context, source.Artwork, new Point(width * .5, height * .166), Math.Min(width * .19, height * .2));
            }
            if (style == Style.Sonnet && _outline is { Bounds.Width: > 0 } shape)
            {
                var scale = Math.Min(3, width * .91 / shape.Bounds.Width);
                using var alpha = context.PushOpacity(.23);
                using var transform = context.PushTransform(Matrix.CreateScale(scale, scale) *
                    Matrix.CreateTranslation(width * .045, height * (.055 - enter * .045)));
                context.DrawGeometry(null, new Pen(_ink, .75), shape);
            }

            var auxiliaryEnd = _auxiliaryY + (_romanization?.Height ?? 0) + (_translation?.Height ?? 0);
            var harmony = _harmony is not null && position >= _harmonyStart && position < _harmonyEnd;
            if (harmony) auxiliaryEnd += _harmony!.Height + _em * .65;
            if (style is Style.Chorus or Style.Town)
            {
                var box = style == Style.Chorus ? _parts[0].Box : Hero;
                var plate = box.Inflate(new Thickness(_em * .42, _em * .26));
                var radius = style == Style.Chorus ? _em * .62 : _em * .14;
                context.DrawRectangle(_surface, new Pen(_accent, style == Style.Town ? 2.5 : 1), plate, radius, radius);
            }
            var tint = source.ReadingTint;
            var minimum = style switch
            {
                Style.Prism or Style.Town or Style.Ink => 170,
                Style.Mist or Style.Spotlight or Style.Marquee or Style.Tuning or Style.Fireworks => 108,
                _ => 0
            };
            if (tint.A < minimum) tint = Key.Dark ? Color.FromArgb((byte)minimum, 5, 11, 28)
                : Color.FromArgb((byte)minimum, 250, 252, 255);
            if (tint.A != 0)
            {
                if (_shade is null || _shadeColor != tint)
                {
                    _shadeColor = tint;
                    _shade = LyricBrushes.Fade(tint, false, .26);
                }
                var extent = new Rect(Hero.Center.X - Hero.Width * .76, Hero.Y - _em * 1.6,
                    Hero.Width * 1.52, auxiliaryEnd - Hero.Y + _em * 3.2);
                using var mask = context.PushOpacityMask(_feather, extent);
                context.FillRectangle(_shade, extent);
            }
            DrawNeighbors(context, frame, targets, auxiliaryEnd, source.ReadingTint.A > 0);
            if (style == Style.Tuning)
            {
                var line = _parts[0].Box;
                var pitch = Math.Max(2, _em / 10);
                using var alpha = context.PushOpacity(.24);
                for (var x = line.Left; x < line.Right; x += pitch * 1.55)
                    context.FillRectangle(_accent, new Rect(x, line.Bottom + 1, pitch, pitch));
            }
            if (style == Style.Sonnet)
            {
                var rule = new Pen(_accent);
                context.DrawLine(rule, Hero.TopLeft - new Vector(0, 8), Hero.TopRight - new Vector(0, 8));
                context.DrawLine(rule, Hero.BottomLeft + new Vector(0, 8), Hero.BottomRight + new Vector(0, 8));
            }
            for (var i = 0; i < _parts.Count; i++)
            {
                var part = _parts[i];
                var step = _parts.Count == 1 ? 0 : i / (double)(_parts.Count - 1);
                var drift = style switch
                {
                    Style.Impressions => new Vector(Math.Sin(i * 4 + Key.Index) * enter * _em, enter * _em * (step - .5)),
                    Style.Steps => new Vector(-_em * enter * (.6 + step), -_em * enter * step),
                    Style.Chorus => new Vector(-_em * .22 * enter, 0),
                    Style.Fireworks => new Vector(0, _em * enter * 1.5),
                    Style.Mist => new Vector(0, Math.Sin(time * .9) * _em * .035),
                    Style.Tuning => new Vector(_em * (.5 - frame.Progress) * .6, -_em * enter),
                    Style.Town => new Vector(0, 0),
                    _ => new Vector(0, _em * .48 * enter)
                };
                var box = part.Box.Translate(drift);
                if (style == Style.Steps)
                {
                    var dot = box.Left - _em * .33;
                    context.DrawEllipse(_accent, null, new Point(dot, box.Center.Y), 3.5, 3.5);
                    if (i > 0)
                    {
                        var previous = _parts[i - 1].Box;
                        context.DrawLine(new Pen(_accent), new Point(previous.Left - _em * .33, previous.Center.Y),
                            new Point(dot, box.Center.Y));
                    }
                }
                var scale = style switch
                {
                    Style.Marquee => 1 - .36 * enter,
                    Style.Depth or Style.Orbit => 1 - .24 * enter,
                    Style.Confession => 1 + .035 * Math.Sin(frame.Progress * Math.PI),
                    _ => 1
                };
                var tilt = style switch
                {
                    Style.Confession => (i % 2 == 0 ? -1 : 1) * .048 * Math.Sin(frame.Progress * Math.PI),
                    Style.Sonnet => -.1 * enter,
                    Style.Orbit => .14 * enter,
                    _ => 0
                };
                var local = Matrix.CreateTranslation(-box.Width / 2, -box.Height / 2) *
                            Matrix.CreateScale(scale, scale) * Matrix.CreateRotation(tilt) *
                            Matrix.CreateTranslation(box.Center.X, box.Center.Y);
                targets.Add((new Rect(box.Size).TransformToAABB(local), Key.Index));
                using var move = context.PushTransform(local);
                if (style == Style.Marquee && _points.Length > 0)
                {
                    using (context.PushOpacity(.22)) part.Text.Draw(context, default);
                    var fade = _fade ? Math.Clamp((position - _start) / 240, 0, 1) : 1;
                    context.Custom(new DotField(part.Box.Size, _points, _pitch, frame,
                        _fade ? part.Box.Width : LitWidth(part, position, frame), fade));
                }
                else PaintWords(context, part, position, frame);
            }

            var y = _auxiliaryY;
            if (harmony && _harmony is { } other)
            {
                y += _em * .34;
                var box = new Rect(Hero.Right - other.Width, y, other.Width, other.Height);
                context.DrawRectangle(_surface, new Pen(_accent), box.Inflate(_em * .23), _em * .36, _em * .36);
                other.Draw(context, box.TopLeft);
                targets.Add((box, _harmonyIndex));
                y = box.Bottom + _em * .31;
            }
            DrawAuxiliary(_romanization);
            DrawAuxiliary(_translation);
            void DrawAuxiliary(TextLayout? layout)
            {
                if (layout is null) return;
                var x = Key.Alignment == TextAlignment.Left ? _parts[0].Box.Left : Hero.Center.X - layout.Width / 2;
                x = Math.Clamp(x, Hero.Left, Math.Max(Hero.Left, Hero.Right - layout.Width));
                layout.Draw(context, new Point(x, y));
                targets.Add((new Rect(x, y, layout.Width, layout.Height), Key.Index));
                y += layout.Height;
            }
        }

        private double LitWidth(Part part, double position, SceneFrame frame)
        {
            var edge = 0d;
            foreach (var fragment in part.Fragments)
            {
                var lit = Progress(fragment, position, frame);
                if (lit > 0) edge = Math.Max(edge, fragment.Area.Left + lit * fragment.Area.Width);
            }
            return edge;
        }

        private double Progress(Fragment fragment, double position, SceneFrame frame)
        {
            var width = fragment.Timing is { } timing
                ? timing.Sample(position).Highlight * fragment.WordWidth - fragment.WithinWord
                : _fade ? fragment.Area.Width : frame.Progress * _advance - fragment.Advance;
            return Math.Clamp(width / fragment.Area.Width, 0, 1);
        }

        private void PaintWords(DrawingContext context, Part part, double position, SceneFrame frame)
        {
            var style = Key.Style;
            if (style == Style.Still)
            {
                part.Reached.Draw(context, default);
                return;
            }
            if (style == Style.Prism && part.Text.TextLines.Count == 1 && !_fade)
            {
                var split = LitWidth(part, position, frame);
                var block = new Rect(-4, -2, split + 4, part.Box.Height + 4);
                if (split > 0) context.DrawRectangle(_accent, null, block, 6, 6);
                part.Text.Draw(context, default);
                using var clip = context.PushClip(block);
                _inverted?.Draw(context, default);
                return;
            }
            if (style == Style.Fireworks)
            {
                for (var i = 0; i < part.Fragments.Count; i++)
                {
                    var rect = part.Fragments[i].Area;
                    if (rect.Width < 2 || rect.Height < 2) continue;
                    using var alpha = context.PushOpacity(.14 + .22 * Progress(part.Fragments[i], position, frame));
                    context.DrawRectangle((i + Key.Index) % 2 == 0 ? _accent : _halo, null, rect.Deflate(1), 3, 3);
                }
            }

            var individual = style is Style.Radiance or Style.Confession or Style.Fireworks;
            if (!individual) part.Text.Draw(context, default);
            if (style == Style.Mist)
            {
                using var moisture = context.PushOpacity(.21);
                foreach (var fragment in part.Fragments)
                {
                    var area = fragment.Area;
                    var cleared = Progress(fragment, position, frame);
                    if (cleared >= 1) continue;
                    context.DrawRectangle(_ink, null, new Rect(area.Left + cleared * area.Width,
                        area.Top, area.Width * (1 - cleared), area.Height), 4, 4);
                }
            }
            var fade = _fade ? Math.Clamp((position - _start) / 240, 0, 1) : 1;
            foreach (var fragment in part.Fragments)
            {
                var area = fragment.Area;
                var timing = individual ? fragment.Timing?.Sample(position) : null;
                var fraction = Progress(fragment, position, frame);
                var wave = Math.Sin(Math.PI * fraction);
                var lift = timing?.Lift ?? .095 * wave;
                if (style is Style.Radiance or Style.Spotlight or Style.Mist or Style.Ink && wave > .001)
                {
                    using var glow = context.PushOpacity(wave);
                    context.DrawEllipse(_halo, null, area.Center, _em * 1.6, _em * 1.06);
                }
                var scale = style switch
                {
                    Style.Confession => 1 + wave * .12,
                    Style.Fireworks => 1 + wave * .08,
                    _ => timing?.Scale ?? 1
                };
                var angle = style == Style.Radiance ? -.104 * wave : 0;
                var center = area.Center;
                using var move = context.PushTransform(individual
                    ? Matrix.CreateTranslation(-center.X, -center.Y) * Matrix.CreateScale(scale, scale) *
                      Matrix.CreateRotation(angle) * Matrix.CreateTranslation(center.X, center.Y - lift * _em)
                    : Matrix.Identity);
                if (individual)
                {
                    using var cell = context.PushClip(area);
                    part.Text.Draw(context, default);
                }
                if (fraction <= 0 || fade <= 0) continue;
                using var crop = context.PushClip(area.WithWidth(area.Width * fraction));
                using var opacity = context.PushOpacity(fade);
                part.Reached.Draw(context, default);
            }
        }

        private void Cover(DrawingContext context, IImage? bitmap, Point center, double side)
        {
            var box = new Rect(center.X - side / 2, center.Y - side / 2, side, side);
            context.DrawEllipse(_surface, new Pen(_accent), center, side * .53, side * .53);
            if (bitmap is null) return;
            using var rounded = context.PushClip(new RoundedRect(box, side * (Key.Style == Style.Clock ? .5 : .065)));
            var size = bitmap.Size;
            var span = Math.Min(size.Width, size.Height);
            context.DrawImage(bitmap, new Rect((size.Width - span) / 2, (size.Height - span) / 2, span, span), box);
        }

        private void DrawNeighbors(DrawingContext context, SceneFrame frame, List<(Rect, int)> targets,
            double auxiliaryEnd, bool mesh)
        {
            var style = Key.Style;
            var (width, height) = Key.Size;
            foreach (var (index, label) in _others)
            {
                var delta = index - Key.Index;
                if (style == Style.Town && delta != 1) continue;
                var depth = Math.Abs(delta);
                var phase = delta + frame.Enter;
                var scale = Math.Max(.5, 1 - Math.Abs(phase) * .17);
                var x = Hero.Center.X;
                var y = delta < 0 ? Hero.Top - _em * (depth + .42) : auxiliaryEnd + _em * (depth + .32);
                var angle = 0d;
                switch (style)
                {
                    case Style.Orbit:
                        x += width * .23 * Math.Sin(phase * 1.43);
                        angle = -.19 * Math.Sin(phase);
                        y += _em * frame.Enter;
                        break;
                    case Style.Clock:
                        x += Math.Cos(phase * 1.24) * width * .25;
                        angle = -Math.Sin(phase) * .28;
                        break;
                    case Style.Depth:
                        x += Math.Sin(index * 2.27) * width * .16;
                        y += frame.Enter * _em;
                        break;
                    case Style.Town:
                        y = Math.Max(y, height * .77);
                        x += Math.Sin(frame.Seconds * .92) * width * .07;
                        break;
                    case Style.Monet:
                        x = Hero.Left + label.Width * scale / 2;
                        if (delta > 0) continue;
                        break;
                }
                x = Math.Clamp(x, label.Width * scale / 2, width - label.Width * scale / 2);
                var local = Matrix.CreateTranslation(-label.Width / 2, -label.Height / 2) *
                            Matrix.CreateScale(scale, scale) * Matrix.CreateRotation(angle) * Matrix.CreateTranslation(x, y);
                var box = new Rect(0, 0, label.Width, label.Height);
                var target = box.TransformToAABB(local);
                if (style == Style.Clock && Key.Immersive && target.Intersects(new Rect(width * .38, 0, width * .24, height * .28)))
                    continue;
                var overlaps = false;
                foreach (var previous in targets)
                    if (target.Inflate(8).Intersects(previous.Item1)) overlaps = true;
                if (overlaps || target.Top < 0 || target.Bottom > height ||
                    target.Bottom > Hero.Top - _em * .44 && target.Top < auxiliaryEnd + _em * .12) continue;
                using var transform = context.PushTransform(local);
                if (mesh || style == Style.Town) context.DrawRectangle(_surface, null, box.Inflate(5), 6, 6);
                using var alpha = context.PushOpacity(depth == 1 ? .9 : .77);
                label.Draw(context, default);
                targets.Add((target, index));
            }
        }
    }
}
