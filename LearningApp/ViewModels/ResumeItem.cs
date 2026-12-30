using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

/// <summary>An unfinished quiz offered in the menu.</summary>
public sealed class ResumeItem
{
    public ResumeItem(SavedSession saved, QuizOptions options, QuizResume resume, Action continueQuiz, Action discard)
    {
        Title = saved.Title;
        ContinueCommand = new RelayCommand(continueQuiz);
        DiscardCommand = new RelayCommand(discard);

        var parts = new List<string>();
        var groups = options.Questions.Concat(options.Upcoming).Select(q => q.Group).Distinct().Take(2).ToList();
        if (groups is [{ Length: > 0 } group])
            parts.Add(group);

        var count = options.Questions.Count;
        if (saved.Round.Count == 0)
            parts.Add($"další kolo: {CzechText.Questions(count)}");
        else if (options.Mode == QuizMode.Exam)
            parts.Add($"zodpovězeno {resume.Answers.Count(a => a.HasAnswer)} z {count}");
        else
            parts.Add($"otázka {resume.Index + 1} z {count}");

        if (options.IsSeries)
            parts.Add($"celkem hotovo {options.SeriesDone + resume.Answers.Count(a => a.Checked)} z {options.SeriesTotal}");
        if (resume.Remaining is { } left)
            parts.Add($"zbývá {(int)left.TotalMinutes}:{left.Seconds:00} min");

        parts.Add(saved.SavedAt.Date == DateTime.Today ? $"dnes {saved.SavedAt:H:mm}" : $"{saved.SavedAt:d. M. H:mm}");
        Detail = string.Join(" · ", parts);
    }

    public string Title { get; }
    public string Detail { get; }
    public IRelayCommand ContinueCommand { get; }
    public IRelayCommand DiscardCommand { get; }
}

internal static class CzechText
{
    /// <summary>"1 otázka", "3 otázky", "25 otázek".</summary>
    public static string Questions(int count) => count switch
    {
        1 => "1 otázka",
        >= 2 and <= 4 => $"{count} otázky",
        _ => $"{count} otázek",
    };
}
