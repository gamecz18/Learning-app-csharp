using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace LearningApp;

/// <summary>Loads question illustrations from disk once and keeps them in memory.</summary>
public static class ImageCache
{
    private static readonly Dictionary<string, IImage?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static IImage? Get(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        lock (Cache)
        {
            if (Cache.TryGetValue(path, out var cached))
                return cached;

            IImage? image = null;
            try
            {
                if (File.Exists(path))
                    image = new Bitmap(path);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Nelze načíst obrázek {path}: {ex.Message}");
            }
            Cache[path] = image;
            return image;
        }
    }
}
