using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LemonNeo.Desktop.Abstractions.Lyrics;

namespace LemonNeo.Plugin.LyricEffects;

internal sealed partial class LyricStage
{
    private sealed partial class SceneLayout
    {
        private sealed record Part(int Start, TextLayout Text, TextLayout Reached)
        {
            public Rect Box { get; set; }
            public List<Fragment> Fragments { get; } = [];
        }

        private readonly record struct Fragment(Rect Area, double Advance, LyricAnimationTiming? Timing,
            double WithinWord, double WordWidth);

        private SkiaSharp.SKPoint[] _points = [];
        private float _pitch;
        private TextLayout? _inverted;

        private void Build(in LyricEffectFrame main)
        {
            var (width, height) = Key.Size;
            var style = Key.Style;
            var rows = main.Lines;
            var text = main.Line.Text;
            _start = main.LineStartTimeMs ?? 0;
            _fade = main.Line.Words is not { Count: > 0 } && (main.LineEndTimeMs is null || main.LineEndTimeMs <= _start);
            var cuts = PhraseStarts(text, style, main);
            var scattered = cuts.Count > 1;
            var column = style == Style.Monet && Key.Immersive && width > 740;
            var room = Math.Max(8, Math.Min(width * (column ? .52 : .86), 1420));
            var primary = room * (scattered ? .74 : style == Style.Chorus ? .84 : .94);
            var center = column ? width * .67 : width / 2;
            var left = Key.Alignment == TextAlignment.Left;
            var hasRows = style is Style.Orbit or Style.Clock or Style.Depth or Style.Town;
            var harmony = rows[Key.Index];
            var harmonyText = harmony.BackgroundLine?.Text ?? harmony.BackgroundText;
            _harmonyIndex = Key.Index;
            if (style == Style.Chorus && string.IsNullOrWhiteSpace(harmonyText) && Key.Index > 0 &&
                rows[Key.Index - 1].EffectiveEndTimeMs > main.LineStartTimeMs)
                harmonyText = rows[--_harmonyIndex].Text;

            var harmonyLine = _harmonyIndex == Key.Index ? harmony.BackgroundLine : rows[_harmonyIndex];
            _harmonyStart = harmonyLine?.EffectiveStartTimeMs ?? _start;
            _harmonyEnd = harmonyLine?.EffectiveEndTimeMs ?? main.LineEndTimeMs ?? double.MaxValue;
            _em = Math.Min(Key.Em * (Key.Immersive ? 2.15 : 1.32), Math.Max(16, height * .18));
            // Prefer reduced movement and smaller type to clipping a long lyric or its translations.
            double primaryHeight;
            double auxiliary;
            double gap;
            while (true)
            {
                gap = _em * (style == Style.Steps ? .38 : .19);
                for (var i = 0; i < cuts.Count; i++)
                {
                    var section = text[cuts[i]..(i + 1 < cuts.Count ? cuts[i + 1] : text.Length)];
                    var size = style switch
                    {
                        Style.Confession when i == cuts.Count - 1 => _em * 1.23,
                        Style.Sonnet when i > 0 => _em * .84,
                        Style.Impressions when i == 1 => _em * 1.1,
                        _ => _em
                    };
                    var normal = Type(section, size, _normal, primary);
                    var reached = Type(section, size, _reached, primary);
                    _parts.Add(new Part(cuts[i], normal, reached));
                }
                primaryHeight = _parts.Sum(p => p.Text.Height) + gap * (cuts.Count - 1);
                var auxSize = Math.Max(10, _em * .59);
                _romanization = Key.Romanization is { } reading ? Type(reading, auxSize, _ink, room) : null;
                _translation = Key.Translation is { } translated ? Type(translated, auxSize * 1.08, _ink, room) : null;
                _harmony = style == Style.Chorus && !string.IsNullOrWhiteSpace(harmonyText)
                    ? Type(harmonyText, _em * .76, _ink, primary * .85) : null;
                auxiliary = (_romanization?.Height ?? 0) + (_translation?.Height ?? 0)
                    + (_harmony is null ? 0 : _harmony.Height + _em * .65) + _em * .36;
                if (primaryHeight + auxiliary <= height * .79 || _em <= 11) break;
                Dispose();
                _em = Math.Max(11, _em * .87);
            }

            var top = (height - primaryHeight - auxiliary) / 2;
            var y = top;
            for (var i = 0; i < _parts.Count; i++)
            {
                var part = _parts[i];
                var fraction = _parts.Count == 1 ? .5 : i / (double)(_parts.Count - 1);
                var x = style switch
                {
                    Style.Steps => center - room * .45 + fraction * (room * .9 - part.Text.Width),
                    Style.Impressions => center - part.Text.Width / 2 +
                        (i % 2 == 0 ? -1 : 1) * (room - part.Text.Width) * .36,
                    Style.Chorus => center - room * .43,
                    Style.Confession when !left => center - part.Text.Width / 2 + (fraction - .5) * room * .18,
                    _ => left ? center - primary * .5 : center - part.Text.Width / 2
                };
                part.Box = new Rect(x, y, part.Text.Width, part.Text.Height);
                y += part.Text.Height + gap;
            }

            Hero = new Rect(center - room / 2, top, room, primaryHeight);
            _auxiliaryY = top + primaryHeight + _em * .33;
            if (hasRows || style == Style.Monet)
            {
                var count = style == Style.Monet || height < 320 ? 1 : 2;
                for (var i = Math.Max(0, Key.Index - count); i <= Math.Min(rows.Count - 1, Key.Index + count); i++)
                {
                    if (i == Key.Index || string.IsNullOrWhiteSpace(rows[i].Text)) continue;
                    _others.Add((i, Type(rows[i].Text, _em * .59, _ink, room * .87, false)));
                }
                _others.Sort((a, b) => Math.Abs(a.Index - Key.Index).CompareTo(Math.Abs(b.Index - Key.Index)));
            }
            if (style is Style.Marquee or Style.Sonnet && text.Length is > 0 and < 160)
            {
                var shaped = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    Key.Font, _em, _ink);
                _outline = shaped.BuildGeometry(default);
                if (style == Style.Marquee && _outline is { Bounds.Width: > 0, Bounds.Height: > 0 } geometry &&
                    _parts[0].Text.TextLines.Count == 1)
                {
                    // Sample the shaped glyphs once. Project the retained cloud on the render thread.
                    var bounds = geometry.Bounds;
                    var pitch = Math.Max(.8, Math.Max(_em / 36, Math.Sqrt(bounds.Width * bounds.Height / 22000)));
                    var dots = new List<SkiaSharp.SKPoint>();
                    for (var y0 = bounds.Top; y0 <= bounds.Bottom; y0 += pitch)
                    for (var x0 = bounds.Left; x0 <= bounds.Right; x0 += pitch)
                        if (geometry.FillContains(new Point(x0, y0)))
                            dots.Add(new((float)x0, (float)y0));
                    _points = dots.ToArray();
                    _pitch = (float)pitch;
                }
            }
            if (style == Style.Prism)
                _inverted = Type(text, _em, Key.Dark ? Brushes.Black : Brushes.White, primary);
            BuildFragments(main, text);
        }

        private static List<int> PhraseStarts(string text, Style style, in LyricEffectFrame main)
        {
            var result = new List<int> { 0 };
            if (style is not (Style.Impressions or Style.Steps or Style.Confession or Style.Sonnet)) return result;
            var candidates = new List<int>();
            var ends = new List<int>();
            var boundaries = StringInfo.ParseCombiningCharacters(text);
            var offset = 0;
            if (main.Line.Words is { Count: > 0 } words)
                foreach (var word in words)
                {
                    offset += word.Text.Length;
                    if (offset < text.Length && Array.BinarySearch(boundaries, offset) >= 0) ends.Add(offset);
                }

            foreach (var i in boundaries)
            {
                if (i == 0 || char.IsWhiteSpace(text[i]) || char.IsPunctuation(text[i])) continue;
                var prior = text[i - 1];
                if (char.IsPunctuation(prior) || char.IsWhiteSpace(prior) ||
                    prior >= 0x2E80 && (ends.Count == 0 || ends.BinarySearch(i) >= 0))
                    candidates.Add(i);
            }
            var count = Math.Min(style is Style.Confession or Style.Sonnet ? 2 : 3, boundaries.Length / 2);
            for (var i = 1; i < count && candidates.Count > 0; i++)
            {
                var target = i * text.Length / count;
                var cut = candidates.MinBy(k => Math.Abs(k - target) +
                    (style == Style.Confession && char.IsPunctuation(text[k - 1]) ? -text.Length : 0));
                result.Add(cut);
                candidates.RemoveAll(k => k <= cut);
            }
            return result;
        }

        private void BuildFragments(in LyricEffectFrame main, string text)
        {
            var advances = new Dictionary<int, double>();
            var letters = new List<(Part Part, int Offset, Rect Area)>();
            for (var indexInLine = 0; indexInLine < _parts.Count; indexInLine++)
            {
                var part = _parts[indexInLine];
                var end = indexInLine + 1;
                var section = text[part.Start..(end == _parts.Count ? text.Length : _parts[end].Start)];
                var starts = StringInfo.ParseCombiningCharacters(section);
                for (var i = 0; i < starts.Length; i++)
                {
                    var from = starts[i];
                    if (char.IsWhiteSpace(section[from])) continue;
                    var length = (i + 1 < starts.Length ? starts[i + 1] : section.Length) - from;
                    foreach (var area in part.Text.HitTestTextRange(from, length))
                    {
                        if (area.Width <= 0 || area.Height <= 0) continue;
                        advances[part.Start + from] = area.Width;
                        letters.Add((part, part.Start + from, area));
                    }
                }
            }

            var timings = main.Line.Words is { Count: > 0 } words
                ? LyricAnimationTiming.Create(words, main.LongWordDurationMultiplier, advances, main.RomanizedIntervals)
                : [];
            var index = 0;
            for (var i = 0; i < letters.Count;)
            {
                var (_, offset, _) = letters[i];
                while (index < timings.Length && timings[index].Start + timings[index].Length <= offset) index++;
                LyricAnimationTiming? timing = index < timings.Length && timings[index].Start <= offset ? timings[index] : null;
                var last = i + 1;
                var width = letters[i].Area.Width;
                if (timing is { } t)
                    while (last < letters.Count && letters[last].Offset < t.Start + t.Length)
                        width += letters[last++].Area.Width;
                var within = 0d;
                for (; i < last; i++)
                {
                    var (part, _, area) = letters[i];
                    part.Fragments.Add(new(area, _advance, timing, within, width));
                    _advance += area.Width;
                    within += area.Width;
                }
            }
        }
    }
}
