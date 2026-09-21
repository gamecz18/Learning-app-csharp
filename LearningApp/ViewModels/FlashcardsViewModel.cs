using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

/// <summary>Flashcard mode: show the question, reveal the answer, self-rate. Feeds the spaced repetition boxes.</summary>
public partial class FlashcardsViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;
    private readonly List<Question> _cards;
    private readonly List<Question> _unknown = new();
    private int _index;
    private int _known;

    public FlashcardsViewModel(MainWindowViewModel shell, string title, IReadOnlyList<Question> questions)
    {
        _shell = shell;
        _cards = questions.ToList();
        Title = title;
        Show(0);
    }

    public string Title { get; }

    [ObservableProperty] private string _progressText = "";
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private string _topicText = "";
    [ObservableProperty] private string _frontText = "";
    [ObservableProperty] private string _optionsText = "";
    [ObservableProperty] private bool _hasOptions;
    [ObservableProperty] private string _backText = "";
    [ObservableProperty] private string _noteText = "";
    [ObservableProperty] private bool _hasNote;
    [ObservableProperty] private IImage? _questionImage;
    [ObservableProperty] private bool _hasImage;
    [ObservableProperty] private bool _isRevealed;
    [ObservableProperty] private bool _isFinished;
    [ObservableProperty] private string _summaryText = "";
    [ObservableProperty] private bool _hasUnknown;
    [ObservableProperty] private string _boxText = "";

    private void Show(int index)
    {
        _index = index;
        var q = _cards[index];
        ProgressText = $"Kartička {index + 1} / {_cards.Count}";
        ProgressValue = 100.0 * index / _cards.Count;
        TopicText = string.IsNullOrEmpty(q.Group) ? q.Topic : $"{q.Group} · {q.Topic}";
        FrontText = q.Text;
        HasOptions = !q.IsOpen;
        OptionsText = q.IsOpen ? "" : string.Join("\n", q.Options.Select(o => $"{o.Letter}) {o.Text}"));
        BackText = q.IsOpen ? string.Join("  |  ", q.AcceptedAnswers) : q.CorrectAnswerDisplay;
        QuestionImage = q.Image;
        HasImage = QuestionImage is not null;
        NoteText = q.Note;
        HasNote = q.HasNote;
        IsRevealed = false;

        var p = _shell.Progress.TryGet(q);
        BoxText = p is null || p.Attempts == 0 ? "nová" : $"box {p.Box}/5 · ✅ {p.Correct} ❌ {p.Wrong}";
    }

    [RelayCommand]
    private void Reveal() => IsRevealed = true;

    /// <summary>Space / Enter: reveal; afterwards nothing (rating needs an explicit choice).</summary>
    public void EnterPressed()
    {
        if (!IsRevealed && !IsFinished)
            Reveal();
    }

    [RelayCommand]
    private void Known() => Rate(true);

    [RelayCommand]
    private void Unknown() => Rate(false);

    private void Rate(bool known)
    {
        if (!IsRevealed || IsFinished)
            return;
        var q = _cards[_index];
        _shell.Progress.Record(q, known);
        if (known) _known++; else _unknown.Add(q);

        if (_index + 1 >= _cards.Count)
        {
            _shell.Progress.Save();
            IsFinished = true;
            ProgressValue = 100;
            HasUnknown = _unknown.Count > 0;
            SummaryText = $"Hotovo! Věděl/a jsi {_known} z {_cards.Count} kartiček" +
                          (HasUnknown ? $", {_unknown.Count} k zopakování." : ". 🎉");
            return;
        }
        Show(_index + 1);
    }

    [RelayCommand]
    private void RepeatUnknown()
    {
        if (_unknown.Count == 0) return;
        var list = _unknown.ToList();
        MainWindowViewModel.Shuffle(list);
        _shell.StartFlashcards("Kartičky – opakování neznámých", list);
    }

    [RelayCommand] private void Back() { _shell.Progress.Save(); _shell.ShowMenu(); }
}
