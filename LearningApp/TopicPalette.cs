using Avalonia.Media;

namespace LearningApp;

/// <summary>Gives every topic a stable colour so lists are easy to scan.</summary>
public static class TopicPalette
{
    private static readonly string[] Colors =
    [
        "D32F2F", "3D7BE0", "2E9E4F", "E08A1E",
        "8E5CD9", "14A0A0", "96204A", "C2562F",
    ];

    private static readonly Dictionary<string, SolidColorBrush> Cache = new();
    private static readonly Dictionary<string, SolidColorBrush> SoftCache = new();

    public static IBrush BrushFor(string? key) => Get(key, Cache, "FF");

    /// <summary>Same hue at ~20 % opacity, for chip backgrounds.</summary>
    public static IBrush SoftBrushFor(string? key) => Get(key, SoftCache, "33");

    private static SolidColorBrush Get(string? key, Dictionary<string, SolidColorBrush> cache, string alpha)
    {
        key ??= "";
        lock (cache)
        {
            if (cache.TryGetValue(key, out var brush))
                return brush;

            var hash = 0;
            foreach (var c in key)
                hash = unchecked(hash * 31 + c);
            var hex = Colors[Math.Abs(hash % Colors.Length)];
            brush = new SolidColorBrush(Color.Parse($"#{alpha}{hex}"));
            cache[key] = brush;
            return brush;
        }
    }
}
