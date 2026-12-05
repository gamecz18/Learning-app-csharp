using System.Text.Json;

namespace LearningApp.Services;

/// <summary>User preferences persisted in %LOCALAPPDATA%\LearningApp\settings.json.</summary>
public sealed class AppSettings
{
    public string? QuestionsDirectory { get; set; }
    /// <summary>Relative paths of files that are deselected (so newly added files are selected by default).</summary>
    public List<string> DeselectedFiles { get; set; } = new();
    public bool ShuffleQuestions { get; set; } = true;
    public bool ShuffleOptions { get; set; } = true;
    /// <summary>Maximum questions per practice round, 0 = all.</summary>
    public int QuestionsPerRound { get; set; } = 0;
    public int ExamQuestionCount { get; set; } = 30;
    public int ExamMinutes { get; set; } = 30;
    /// <summary>UI zoom factor (Ctrl + mouse wheel), 1.0 = 100 %.</summary>
    public double UiScale { get; set; } = 1.0;

    private static string FilePath => Path.Combine(ProgressStore.DataDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze načíst nastavení: {ex.Message}");
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ProgressStore.DataDirectory);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze uložit nastavení: {ex.Message}");
        }
    }
}
