using System.Text.Json;
using LearningApp.Models;

namespace LearningApp.Services;

/// <summary>Persists unfinished quizzes in %LOCALAPPDATA%\LearningApp\sessions.json.</summary>
public sealed class SessionStore
{
    /// <summary>Only the most recent runs are kept.</summary>
    private const int MaxSessions = 5;

    private readonly List<SavedSession> _items;

    private SessionStore(List<SavedSession> items) => _items = items;

    private static string FilePath => Path.Combine(ProgressStore.DataDirectory, "sessions.json");

    /// <summary>Unfinished quizzes, most recent first.</summary>
    public IReadOnlyList<SavedSession> Items => _items.OrderByDescending(s => s.SavedAt).ToList();

    public static SessionStore Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return new SessionStore(JsonSerializer.Deserialize<List<SavedSession>>(File.ReadAllText(FilePath)) ?? new());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze načíst rozdělané kvízy: {ex.Message}");
        }
        return new SessionStore(new List<SavedSession>());
    }

    public SavedSession? TryGet(string? id) => _items.FirstOrDefault(s => s.Id == id);

    public void Put(SavedSession session)
    {
        session.SavedAt = DateTime.Now;
        _items.RemoveAll(s => s.Id == session.Id);
        _items.Insert(0, session);
        while (_items.Count > MaxSessions)
            _items.Remove(_items.MinBy(s => s.SavedAt)!);
        Save();
    }

    public void Remove(string id)
    {
        if (_items.RemoveAll(s => s.Id == id) > 0)
            Save();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(ProgressStore.DataDirectory);
            // Written after every answer, so never leave a half-written file behind.
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_items));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Nelze uložit rozdělané kvízy: {ex.Message}");
        }
    }
}
