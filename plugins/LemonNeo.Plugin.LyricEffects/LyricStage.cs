using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LemonNeo.Desktop.Abstractions.Lyrics;

namespace LemonNeo.Plugin.LyricEffects;

internal sealed partial class LyricStage(Style selected) : ILyricEffectRenderer
{
    private SceneLayout? _layout;

    private readonly record struct LayoutKey(int Index, Size Size, Style Style, bool Immersive, bool Dark,
        Typeface Font, double Em, TextAlignment Alignment, string? Romanization, string? Translation,
        double LongWordDurationMultiplier);

    public void Render(DrawingContext context, in LyricEffectFrame source, ReadOnlySpan<float> spectrum,
        List<(Rect Area, int Index)> targets)
    {
        var style = source.ReduceMotion ? Style.Still : selected;
        var key = new LayoutKey(source.Index, source.Size, style, source.Immersive, source.Dark,
            source.Font, source.FontSize, source.Alignment, source.Romanization, source.Translation,
            source.LongWordDurationMultiplier);
        if (_layout is null || _layout.Key != key)
        {
            _layout?.Dispose();
            _layout = new SceneLayout(key, source);
        }

        var start = source.LineStartTimeMs ?? 0;
        var elapsed = Math.Max(0, source.PositionMs - start);
        var entering = style == Style.Still || source.PositionMs < start ? 0 : Math.Pow(1 - Math.Clamp(elapsed / 620, 0, 1), 3);
        var duration = source.LineEndTimeMs is { } end ? end - (double)start : 3000;
        var progress = source.LineProgress ?? Math.Clamp(elapsed / Math.Max(1, duration), 0, 1);
        var localTime = style == Style.Still ? 0 : source.PositionMs / 1000;
        var frame = new SceneFrame(key, localTime, progress, entering, source.MeshEnabled);
        _layout.Paint(context, frame, source, targets, spectrum);
    }

    public void Dispose()
    {
        _layout?.Dispose();
        _layout = null;
    }

    private readonly record struct SceneFrame(LayoutKey Key, double Seconds, double Progress,
        double Enter, bool Background);

    private sealed partial class SceneLayout : IDisposable
    {
        public LayoutKey Key { get; }
        private Rect Hero { get; set; }

        private readonly List<TextLayout> _layouts = [];
        private readonly List<Part> _parts = [];
        private readonly List<(int Index, TextLayout Label)> _others = [];
        private TextLayout? _translation;
        private TextLayout? _romanization;
        private TextLayout? _harmony;
        private int _harmonyIndex;
        private double _em;
        private double _auxiliaryY;
        private double _advance;
        private Geometry? _outline;
        private readonly IBrush _normal;
        private readonly IBrush _reached;
        private readonly IBrush _ink;
        private readonly IBrush _accent;
        private readonly IBrush _surface;
        private readonly IBrush _halo;

        public SceneLayout(LayoutKey key, in LyricEffectFrame source)
        {
            Key = key;
            _normal = key.Dark ? Brush.Parse("#C1CEDE") : Brush.Parse("#364458");
            _reached = key.Style switch
            {
                Style.Fireworks or Style.Radiance or Style.Clock => key.Dark ? Brush.Parse("#FFF0B8") : Brush.Parse("#601600"),
                Style.Town or Style.Tuning or Style.Mist => key.Dark ? Brush.Parse("#8CFFE6") : Brush.Parse("#003635"),
                _ => key.Dark ? Brushes.White : Brushes.Black
            };
            _ink = key.Dark ? Brush.Parse("#F0F6FF") : Brush.Parse("#101B2A");
            _accent = key.Dark ? Brush.Parse("#8AF1DA") : Brush.Parse("#005C59");
            _surface = key.Dark ? Brush.Parse("#DC081427") : Brush.Parse("#E2FAFBFF");
            _halo = new RadialGradientBrush
            {
                GradientStops = [new(Color.Parse(key.Dark ? "#65FFD8A5" : "#5C249E93"), 0),
                    new(Colors.Transparent, 1)]
            };
            try
            {
                Build(source);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            foreach (var layout in _layouts) layout.Dispose();
            _layouts.Clear();
            _parts.Clear();
            _others.Clear();
        }

        private TextLayout Type(string text, double size, IBrush brush, double width, bool wrap = true)
        {
            var layout = new TextLayout(text, Key.Font, size, brush,
                TextAlignment.Left, wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
                wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis, maxWidth: Math.Max(1, width));
            _layouts.Add(layout);
            return layout;
        }
    }
}
