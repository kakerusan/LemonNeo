using System.Globalization;
using LemonNeo.Abstractions.Plugins;
using LemonNeo.Desktop.Abstractions.Lyrics;

namespace LemonNeo.Plugin.LyricEffects;

public sealed class LyricEffectsPlugin : ILyricEffectPlugin
{
    public PluginDescriptor Descriptor { get; } = new("LemonNeo.Plugin.LyricEffects", "Lyric Effects", "1.0.0");

    public ValueTask InitializeAsync(IPluginContext context, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public ValueTask ShutdownAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public IReadOnlyList<LyricEffect> GetEffects(CultureInfo culture)
    {
        var chinese = culture.TwoLetterISOLanguageName == "zh";
        LyricEffect Effect(Style style, string name, string translation, bool startsGroup = false) =>
            new((int)style, chinese ? translation : name, () => new LyricStage(style), startsGroup, style == Style.Still);

        return
        [
            Effect(Style.Still, "Still", "静止", startsGroup: true),
            Effect(Style.Radiance, "Radiance", "流光"),
            Effect(Style.Impressions, "Impressions", "心象"),
            Effect(Style.Steps, "Sky steps", "云阶"),
            Effect(Style.Confession, "Confession", "倾诉"),
            Effect(Style.Chorus, "Chorus", "群唱"),
            Effect(Style.Depth, "Depth", "浮名", startsGroup: true),
            Effect(Style.Orbit, "Orbit", "回环"),
            Effect(Style.Clock, "Clock", "时计"),
            Effect(Style.Monet, "Monet", "莫奈"),
            Effect(Style.Sonnet, "Sonnet", "商籁"),
            Effect(Style.Prism, "Prism", "凝彩", startsGroup: true),
            Effect(Style.Ink, "Ink", "隐喻"),
            Effect(Style.Spotlight, "Spotlight", "绘光"),
            Effect(Style.Fireworks, "Fireworks", "花火"),
            Effect(Style.Mist, "Mist", "雾笺"),
            Effect(Style.Tuning, "Tuning", "调谐"),
            Effect(Style.Marquee, "Marquee", "镜台", startsGroup: true),
            Effect(Style.Town, "Town", "町景")
        ];
    }
}

// Persisted values are independent of menu order and localized names.
internal enum Style
{
    Still = 1,
    Radiance = 2,
    Impressions = 3,
    Steps = 4,
    Confession = 5,
    Chorus = 6,
    Depth = 7,
    Orbit = 8,
    Clock = 9,
    Monet = 10,
    Sonnet = 11,
    Prism = 12,
    Ink = 13,
    Spotlight = 14,
    Fireworks = 15,
    Mist = 16,
    Tuning = 17,
    Marquee = 18,
    Town = 19
}
