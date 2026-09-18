using System.Text.Json;
using LearningApp.Models;

namespace LearningApp.Services;

/// <summary>
/// Persists per-question statistics in %LOCALAPPDATA%\LearningApp\progress.json and
/// schedules repetitions using a simple Leitner system (5 boxes).
/// </summary>
public sealed class ProgressStore
{
    /// <summary>Days until the next repetition for a question that just moved into box N.</summary>
    private static readonly int[] IntervalsDays = [0, 1, 3, 7, 14, 30];
    public const int MaxBox = 5;

    private readonly string _path;
    private Dictionary<string, QuestionProgress> _items;

    private ProgressStore(string path, Dictionary<string, QuestionProgress> items)
    {
        _path = path;
        _items = items;
    }

    public static string DataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LearningApp");

    public static ProgressStore Load()
    {
        var path = Path.Combine(DataDirectory, "progress.json");
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var items = JsonSerializer.Deserialize<Dictionary<string, QuestionProgress>>(json);
                if (items is not null)
                    return new ProgressStore(path, items);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze načíst statistiky: {ex.Message}");
        }
        return new ProgressStore(path, new Dictionary<string, QuestionProgress>());
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DataDirectory);
            var json = JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_path, json);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze uložit statistiky: {ex.Message}");
        }
    }

    public void Reset()
    {
        _items = new Dictionary<string, QuestionProgress>();
        Save();
    }

    public QuestionProgress? TryGet(Question q) => _items.GetValueOrDefault(q.Id);

    public bool IsNew(Question q) => TryGet(q) is not { Attempts: > 0 };

    public bool IsDue(Question q, DateTime now)
    {
        var p = TryGet(q);
        return p is null || p.Attempts == 0 || p.NextDue is null || p.NextDue <= now;
    }

    /// <summary>Questions that were answered wrong last time or are answered wrong more often than right.</summary>
    public bool IsWeak(Question q)
    {
        var p = TryGet(q);
        return p is { Attempts: > 0 } && (p.LastWrong || p.Wrong > p.Correct);
    }

    public void Record(Question q, bool correct, DateTime? now = null)
    {
        var time = now ?? DateTime.Now;
        if (!_items.TryGetValue(q.Id, out var p))
        {
            p = new QuestionProgress();
            _items[q.Id] = p;
        }

        p.Attempts++;
        p.LastAnswered = time;
        p.LastWrong = !correct;
        if (correct)
        {
            p.Correct++;
            p.Streak++;
            p.Box = Math.Min(MaxBox, p.Box + 1);
        }
        else
        {
            p.Wrong++;
            p.Streak = 0;
            p.Box = 0;
        }
        p.NextDue = time.Date.AddDays(IntervalsDays[p.Box]);
        if (p.Box == 0)
            p.NextDue = time; // due right away
    }

    public int Count => _items.Count;

    public IEnumerable<KeyValuePair<string, QuestionProgress>> All => _items;
}
