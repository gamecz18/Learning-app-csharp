using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;
using LearningApp.Services;

namespace LearningApp.ViewModels;

public sealed record BrowseOption(string Display, bool IsCorrect);

public sealed class BrowseItem
{
    public BrowseItem(Question q, QuestionProgress? p, int number)
    {
        Number = number;
        Question = q;
        TopicText = string.IsNullOrEmpty(q.Group) ? q.Topic : $"{q.Group} · {q.Topic}";
        Accent = TopicPalette.BrushFor(q.Topic);
        AccentSoft = TopicPalette.SoftBrushFor(q.Topic);
        Options = q.Options.Select(o => new BrowseOption($"{o.Letter}) {o.Text}", q.CorrectLetters.Contains(o.Letter))).ToList();
        AnswerText = q.IsOpen ? string.Join("  |  ", q.AcceptedAnswers) : "";
        StatsText = p is null || p.Attempts == 0
            ? "ještě nezodpovězeno"
            : $"✅ {p.Correct} · ❌ {p.Wrong} · box {p.Box}/{ProgressStore.MaxBox}";
        IsWeak = p is { Attempts: > 0 } && (p.LastWrong || p.Wrong > p.Correct);
        TypeText = q.IsOpen ? "📝 otevřená" : q.IsMultiChoice ? "☑ více odpovědí" : "🔤 ABCD";
        Image = q.Image;
        HasImage = Image is not null;
    }

    public int Number { get; }
    public Question Question { get; }
    public string TopicText { get; }
    public string TypeText { get; }
    public IBrush Accent { get; }
    public IImage? Image { get; }
    public bool HasImage { get; }
    public IBrush AccentSoft { get; }
    public string Text => Question.Text;
    public bool IsOpen => Question.IsOpen;
    public IReadOnlyList<BrowseOption> Options { get; }
    public string AnswerText { get; }
    public string NoteText => Question.Note;
    public bool HasNote => Question.HasNote;
    public string StatsText { get; }
    public bool IsWeak { get; }
}

/// <summary>Read-only listing of all selected questions with answers, filterable by text.</summary>
public partial class BrowseViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;
    private readonly List<Question> _all;

    public BrowseViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
        _all = shell.SelectedQuestions.ToList();
        Refresh();
    }

    public ObservableCollection<BrowseItem> Items { get; } = new();

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _onlyWeak;
    [ObservableProperty] private string _countText = "";

    partial void OnSearchTextChanged(string value) => Refresh();
    partial void OnOnlyWeakChanged(bool value) => Refresh();

    private void Refresh()
    {
        var needle = AnswerChecker.Normalize(SearchText);
        Items.Clear();
        var n = 0;
        foreach (var q in _all)
        {
            n++;
            if (OnlyWeak && !_shell.Progress.IsWeak(q))
                continue;
            if (needle.Length > 0 && !Matches(q, needle))
                continue;
            Items.Add(new BrowseItem(q, _shell.Progress.TryGet(q), n));
        }
        CountText = $"Zobrazeno {Items.Count} z {_all.Count} otázek";
    }

    private static bool Matches(Question q, string needle)
    {
        if (AnswerChecker.Normalize(q.Text).Contains(needle)) return true;
        if (AnswerChecker.Normalize(q.Note).Contains(needle)) return true;
        if (AnswerChecker.Normalize(q.Topic).Contains(needle)) return true;
        if (q.IsOpen && q.AcceptedAnswers.Any(a => AnswerChecker.Normalize(a).Contains(needle))) return true;
        return q.Options.Any(o => AnswerChecker.Normalize(o.Text).Contains(needle));
    }

    [RelayCommand] private void ClearSearch() => SearchText = "";
    [RelayCommand] private void Back() => _shell.ShowMenu();
}
