using LearningApp.Models;

namespace LearningApp.Services;

/// <summary>Finds and loads question files from a directory (recursively).</summary>
public static class QuestionRepository
{
    public const string DefaultDirectoryName = "questions";
    private static readonly string[] Suffixes = [".single.txt", ".multi.txt"];

    /// <summary>
    /// Locates the questions directory: the configured path, then "questions" next to the executable
    /// or in any parent directory (so running from the repository works), then the current directory.
    /// Returns null when nothing is found.
    /// </summary>
    public static string? FindDefaultDirectory(string? configured)
    {
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
            return Path.GetFullPath(configured);

        var candidates = new List<string>();
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && dir is not null; i++)
        {
            candidates.Add(Path.Combine(dir.FullName, DefaultDirectoryName));
            dir = dir.Parent;
        }
        candidates.Add(Path.Combine(Directory.GetCurrentDirectory(), DefaultDirectoryName));

        return candidates.FirstOrDefault(Directory.Exists);
    }

    public static IReadOnlyList<QuestionFile> LoadDirectory(string directory)
    {
        var result = new List<QuestionFile>();
        if (!Directory.Exists(directory))
            return result;

        var files = Directory
            .EnumerateFiles(directory, "*.txt", SearchOption.AllDirectories)
            .Where(IsQuestionFile)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var relative = Path.GetRelativePath(directory, file);
            var group = Path.GetDirectoryName(relative) ?? "";
            var topic = StripSuffix(Path.GetFileName(file));
            try
            {
                var questions = QuestionParser.ParseFile(file, topic, group);
                if (questions.Count > 0)
                    result.Add(new QuestionFile(file, relative, topic, group, questions));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Chyba při načítání {file}: {ex.Message}");
            }
        }
        return result;
    }

    private static bool IsQuestionFile(string path)
    {
        var name = Path.GetFileName(path);
        return Suffixes.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase));
    }

    private static string StripSuffix(string fileName)
    {
        foreach (var s in Suffixes)
            if (fileName.EndsWith(s, StringComparison.OrdinalIgnoreCase))
                return fileName[..^s.Length];
        return Path.GetFileNameWithoutExtension(fileName);
    }
}
