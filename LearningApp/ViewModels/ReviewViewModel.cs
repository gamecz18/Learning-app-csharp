using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

public sealed record ReviewOption(string Display, bool IsCorrect, bool IsGivenWrong)
{
    public string Marker => IsCorrect ? "✅" : IsGivenWrong ? "❌" : "";
}

/// <summary>Walks through the results of a finished quiz question by question.</summary>
public partial class ReviewViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;
    private readonly ResultsViewModel _results;
    private readonly List<QuizResult> _items;
    private int _index;

    public ReviewViewModel(MainWindowViewModel shell, ResultsViewModel results, bool onlyWrong)
    {
        _shell = shell;
        _results = results;
        _items = (onlyWrong ? results.Results.Where(r => !r.IsCorrect) : results.Results).ToList();
        Title = onlyWrong ? "Přehled chyb" : "Přehled odpovědí";
        Show(0);
    }

    public string Title { get; }
    public ObservableCollection<ReviewOption> Options { get; } = new();

    [ObservableProperty] private string _progressText = "";
    [ObservableProperty] private string _topicText = "";
    [ObservableProperty] private string _questionText = "";
    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isCorrect;
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private string _givenText = "";
    [ObservableProperty] private string _correctText = "";
    [ObservableProperty] private string _noteText = "";
    [ObservableProperty] private bool _hasNote;
    [ObservableProperty] private IImage? _questionImage;
    [ObservableProperty] private bool _hasImage;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _canGoNext;

    private void Show(int index)
    {
        if (_items.Count == 0)
            return;
        _index = index;
        var r = _items[index];
        var q = r.Question;

        ProgressText = $"{index + 1} / {_items.Count}";
        TopicText = string.IsNullOrEmpty(q.Group) ? q.Topic : $"{q.Group} · {q.Topic}";
        QuestionText = q.Text;
        IsOpen = q.IsOpen;
        IsCorrect = r.IsCorrect;
        StatusText = r.WasSkipped ? "⏭ Nezodpovězeno" : r.IsCorrect ? (r.WasOverridden ? "✅ Přijato jako správné" : "✅ Správně") : "❌ Špatně";
        GivenText = r.WasSkipped ? "–" : r.GivenAnswer;
        CorrectText = q.IsOpen ? string.Join("  |  ", q.AcceptedAnswers) : q.CorrectAnswerDisplay;
        NoteText = q.Note;
        HasNote = q.HasNote;
        QuestionImage = q.Image;
        HasImage = QuestionImage is not null;
        CanGoBack = index > 0;
        CanGoNext = index < _items.Count - 1;

        Options.Clear();
        foreach (var o in q.Options)
        {
            var isCorrect = q.CorrectLetters.Contains(o.Letter);
            var isGivenWrong = !isCorrect && r.GivenLetters.Contains(o.Letter);
            Options.Add(new ReviewOption($"{o.Letter}) {o.Text}", isCorrect, isGivenWrong));
        }
    }

    [RelayCommand] private void Previous() { if (_index > 0) Show(_index - 1); }
    [RelayCommand] private void Next() { if (_index < _items.Count - 1) Show(_index + 1); }
    [RelayCommand] private void Back() => _shell.ShowResults(_results);
}
