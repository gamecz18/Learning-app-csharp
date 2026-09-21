using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;
using LearningApp.Services;

namespace LearningApp.ViewModels;

/// <summary>Runs one quiz (practice with immediate feedback, or exam with evaluation at the end).</summary>
public partial class QuizViewModel : ViewModelBase
{
    private sealed class AnswerRecord
    {
        public readonly HashSet<string> GivenLetters = new(StringComparer.Ordinal);
        public string? GivenText;
        public bool Checked;
        public bool IsCorrect;
        public bool Overridden;
        public AnswerVerdict Verdict;

        public bool HasAnswer => GivenLetters.Count > 0 || !string.IsNullOrWhiteSpace(GivenText);
    }

    private readonly MainWindowViewModel _shell;
    private readonly QuizOptions _options;
    private readonly List<Question> _questions;
    private readonly AnswerRecord[] _records;
    private readonly List<OptionItem>?[] _shuffled;
    private readonly DateTime _startedAt = DateTime.Now;
    private readonly DispatcherTimer? _timer;
    private bool _finished;

    public QuizViewModel(MainWindowViewModel shell, QuizOptions options)
    {
        _shell = shell;
        _options = options;
        _questions = options.Questions.ToList();
        _records = new AnswerRecord[_questions.Count];
        _shuffled = new List<OptionItem>?[_questions.Count];
        Title = options.Title;
        IsExam = options.Mode == QuizMode.Exam;

        if (options.TimeLimit is { } limit)
        {
            HasTimer = true;
            _deadline = _startedAt + limit;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, _) => UpdateTimer();
            _timer.Start();
            UpdateTimer();
        }

        ShowQuestion(0);
    }

    private readonly DateTime _deadline;
    private int _index;

    public string Title { get; }
    public bool IsExam { get; }
    public bool IsPractice => !IsExam;
    public bool HasTimer { get; }

    public ObservableCollection<OptionItem> Options { get; } = new();

    [ObservableProperty] private string _progressText = "";
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private string _topicText = "";
    [ObservableProperty] private string _questionText = "";
    [ObservableProperty] private string _questionIcon = "";
    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private bool _isMulti;
    [ObservableProperty] private string _hintText = "";
    [ObservableProperty] private bool _hasHint;
    [ObservableProperty] private IImage? _questionImage;
    [ObservableProperty] private bool _hasImage;
    [ObservableProperty] private string _openAnswer = "";
    [ObservableProperty] private bool _isAnswered;
    [ObservableProperty] private bool _canEditAnswer = true;
    [ObservableProperty] private string _feedbackText = "";
    [ObservableProperty] private bool _hasFeedback;
    [ObservableProperty] private bool _isFeedbackCorrect;
    [ObservableProperty] private string _noteText = "";
    [ObservableProperty] private bool _hasNote;
    [ObservableProperty] private bool _canGoBack;
    [ObservableProperty] private bool _canGoNext;
    [ObservableProperty] private bool _canCheck;
    [ObservableProperty] private bool _showCheckButton;
    [ObservableProperty] private bool _showOverride;
    [ObservableProperty] private string _nextText = "Další ▶";
    [ObservableProperty] private string _timeText = "";
    [ObservableProperty] private bool _timeIsLow;
    [ObservableProperty] private string _answeredSummary = "";

    partial void OnOpenAnswerChanged(string value)
    {
        if (IsOpen && !IsAnswered)
            CanCheck = !string.IsNullOrWhiteSpace(value);
        if (IsExam && IsOpen)
        {
            var rec = _records[_index] ??= new AnswerRecord();
            rec.GivenText = value;
            CanGoNext = true;
            UpdateAnsweredSummary();
        }
    }

    private Question Current => _questions[_index];

    // ---- display -------------------------------------------------------

    private void ShowQuestion(int index)
    {
        _index = index;
        var q = _questions[index];
        var rec = _records[index];

        ProgressText = $"Otázka {index + 1} / {_questions.Count}";
        ProgressValue = 100.0 * index / _questions.Count;
        TopicText = string.IsNullOrEmpty(q.Group) ? q.Topic : $"{q.Group} · {q.Topic}";
        QuestionText = q.Text;
        QuestionIcon = q.IsOpen ? "📝" : q.IsMultiChoice ? "☑" : "🔤";
        IsOpen = q.IsOpen;
        IsMulti = q.IsMultiChoice;
        QuestionImage = q.Image;
        HasImage = QuestionImage is not null;
        CanGoBack = index > 0;
        NextText = index == _questions.Count - 1 ? (IsExam ? "Vyhodnotit ✔" : "Dokončit ✔") : "Další ▶";

        HasHint = q.IsMultiChoice;
        HintText = q.IsMultiChoice ? $"Správných odpovědí je {q.CorrectLetters.Count} – označ všechny." : "";
        ShowCheckButton = q.IsOpen || q.IsMultiChoice;

        HasFeedback = false;
        FeedbackText = "";
        HasNote = false;
        NoteText = "";
        ShowOverride = false;

        Options.Clear();
        if (!q.IsOpen)
        {
            foreach (var item in GetOptions(index))
            {
                item.ResetState();
                item.IsMulti = q.IsMultiChoice;
                Options.Add(item);
            }
        }

        if (rec is null)
        {
            IsAnswered = false;
            CanEditAnswer = true;
            OpenAnswer = "";
            CanCheck = false;
            CanGoNext = IsExam; // exam allows skipping
        }
        else if (IsExam)
        {
            IsAnswered = false;
            CanEditAnswer = true;
            OpenAnswer = rec.GivenText ?? "";
            foreach (var o in Options)
                o.IsSelected = rec.GivenLetters.Contains(o.OriginalLetter);
            CanGoNext = true;
            CanCheck = false;
        }
        else
        {
            // practice, already answered -> restore feedback
            IsAnswered = true;
            CanEditAnswer = false;
            OpenAnswer = rec.GivenText ?? "";
            RevealPractice(rec);
            CanGoNext = true;
            CanCheck = false;
        }
        UpdateAnsweredSummary();
    }

    private List<OptionItem> GetOptions(int index)
    {
        if (_shuffled[index] is { } cached)
            return cached;

        var q = _questions[index];
        var pairs = q.Options.ToList();
        if (_options.ShuffleOptions)
            MainWindowViewModel.Shuffle(pairs);
        var letters = q.Options.Select(o => o.Letter).OrderBy(l => l, StringComparer.Ordinal).ToList();

        var items = new List<OptionItem>();
        for (var i = 0; i < pairs.Count; i++)
            items.Add(new OptionItem(letters[i], pairs[i].Letter, pairs[i].Text));

        _shuffled[index] = items;
        return items;
    }

    private void RevealPractice(AnswerRecord rec)
    {
        var q = Current;
        foreach (var o in Options)
        {
            o.IsLocked = true;
            o.IsSelected = rec.GivenLetters.Contains(o.OriginalLetter);
            o.ShowCorrect = q.CorrectLetters.Contains(o.OriginalLetter);
            o.ShowWrong = o.IsSelected && !o.ShowCorrect;
        }

        HasFeedback = true;
        IsFeedbackCorrect = rec.IsCorrect;
        if (rec.Overridden)
            FeedbackText = "✅ Přijato jako správné.";
        else if (rec.IsCorrect && rec.Verdict == AnswerVerdict.Fuzzy)
            FeedbackText = $"✅ Správně (s tolerancí). Přesná odpověď: {q.PrimaryAnswer}";
        else if (rec.IsCorrect)
            FeedbackText = "✅ Správně!";
        else
            FeedbackText = $"❌ Špatně. Správná odpověď:\n{CorrectDisplay(q)}";

        ShowOverride = !rec.IsCorrect;
        HasNote = q.HasNote;
        NoteText = q.Note;
    }

    private string CorrectDisplay(Question q)
    {
        if (q.IsOpen)
            return q.PrimaryAnswer;
        var shown = q.CorrectLetters
            .Select(l => Options.FirstOrDefault(o => o.OriginalLetter == l))
            .Where(o => o is not null)
            .Select(o => o!.Display);
        var joined = string.Join("\n", shown);
        return joined.Length == 0 ? q.CorrectAnswer : joined;
    }

    private void UpdateAnsweredSummary()
    {
        if (IsExam)
        {
            var answered = _records.Count(r => r is { } rec && rec.HasAnswer);
            AnsweredSummary = $"Zodpovězeno {answered} / {_questions.Count}";
        }
        else
        {
            var done = _records.Count(r => r is { Checked: true });
            var ok = _records.Count(r => r is { Checked: true, IsCorrect: true });
            AnsweredSummary = $"Správně {ok} / {done}";
        }
    }

    private void UpdateTimer()
    {
        var remaining = _deadline - DateTime.Now;
        if (remaining <= TimeSpan.Zero)
        {
            TimeText = "⏰ 00:00";
            TimeIsLow = true;
            _timer?.Stop();
            Finish();
            return;
        }
        TimeText = $"⏱ {(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}";
        TimeIsLow = remaining < TimeSpan.FromMinutes(2);
    }

    // ---- input ---------------------------------------------------------

    [RelayCommand]
    private void SelectOption(OptionItem? item)
    {
        if (item is null || _finished)
            return;
        if (IsPractice && IsAnswered)
            return;

        var rec = _records[_index] ??= new AnswerRecord();

        if (IsMulti)
        {
            item.IsSelected = !item.IsSelected;
            if (item.IsSelected)
                rec.GivenLetters.Add(item.OriginalLetter);
            else
                rec.GivenLetters.Remove(item.OriginalLetter);

            CanCheck = IsPractice && rec.GivenLetters.Count > 0;
            if (IsExam)
                CanGoNext = true;
            UpdateAnsweredSummary();
            return;
        }

        foreach (var o in Options)
            o.IsSelected = ReferenceEquals(o, item);
        rec.GivenLetters.Clear();
        rec.GivenLetters.Add(item.OriginalLetter);

        if (IsExam)
        {
            CanGoNext = true;
            UpdateAnsweredSummary();
        }
        else
        {
            Check();
        }
    }

    /// <summary>Selects an option by its displayed letter (keyboard shortcut A-J / 1-9).</summary>
    public void SelectByKey(char key)
    {
        if (IsOpen)
            return;
        var upper = char.ToUpperInvariant(key);
        OptionItem? item = null;
        if (char.IsDigit(upper))
        {
            var idx = upper - '1';
            if (idx >= 0 && idx < Options.Count)
                item = Options[idx];
        }
        else
        {
            item = Options.FirstOrDefault(o => o.Letter == upper.ToString());
        }
        if (item is not null)
            SelectOption(item);
    }

    /// <summary>Enter: check the answer, or move on when it was already checked.</summary>
    public void EnterPressed()
    {
        if (IsPractice && !IsAnswered)
        {
            if (CanCheck)
                Check();
        }
        else if (CanGoNext)
        {
            Next();
        }
    }

    [RelayCommand]
    private void Check()
    {
        if (_finished || IsAnswered)
            return;

        var q = Current;
        var rec = _records[_index] ??= new AnswerRecord();

        if (q.IsOpen)
        {
            if (string.IsNullOrWhiteSpace(OpenAnswer))
                return;
            rec.GivenText = OpenAnswer.Trim();
            rec.Verdict = AnswerChecker.Check(q, rec.GivenText);
            rec.IsCorrect = rec.Verdict != AnswerVerdict.Wrong;
        }
        else
        {
            if (rec.GivenLetters.Count == 0)
                return;
            rec.IsCorrect = rec.GivenLetters.SetEquals(q.CorrectLetters);
            rec.Verdict = rec.IsCorrect ? AnswerVerdict.Correct : AnswerVerdict.Wrong;
        }

        rec.Checked = true;
        IsAnswered = true;
        CanEditAnswer = false;
        CanCheck = false;
        CanGoNext = true;

        if (IsPractice)
        {
            _shell.Progress.Record(q, rec.IsCorrect);
            _shell.Progress.Save();
            RevealPractice(rec);
        }
        UpdateAnsweredSummary();
    }

    [RelayCommand]
    private void Override()
    {
        var rec = _records[_index];
        if (rec is null || !rec.Checked || rec.IsCorrect)
            return;
        rec.IsCorrect = true;
        rec.Overridden = true;
        // Undo the wrong record and store a correct one instead.
        var p = _shell.Progress.TryGet(Current);
        if (p is not null)
        {
            p.Attempts--;
            p.Wrong--;
        }
        _shell.Progress.Record(Current, true);
        _shell.Progress.Save();
        RevealPractice(rec);
        UpdateAnsweredSummary();
    }

    [RelayCommand]
    private void Previous()
    {
        if (_index > 0)
            ShowQuestion(_index - 1);
    }

    [RelayCommand]
    private void Next()
    {
        if (_finished)
            return;
        if (IsExam && IsOpen)
        {
            var rec = _records[_index] ??= new AnswerRecord();
            rec.GivenText = OpenAnswer.Trim();
        }
        if (_index + 1 >= _questions.Count)
            Finish();
        else
            ShowQuestion(_index + 1);
    }

    [RelayCommand]
    private void Finish()
    {
        if (_finished)
            return;
        _finished = true;
        _timer?.Stop();

        var results = new List<QuizResult>();
        for (var i = 0; i < _questions.Count; i++)
        {
            var q = _questions[i];
            var rec = _records[i];

            if (IsExam)
            {
                rec ??= new AnswerRecord();
                if (q.IsOpen)
                {
                    var typed = rec.GivenText?.Trim() ?? "";
                    rec.Verdict = typed.Length == 0 ? AnswerVerdict.Wrong : AnswerChecker.Check(q, typed);
                    rec.IsCorrect = rec.Verdict != AnswerVerdict.Wrong;
                }
                else
                {
                    rec.IsCorrect = rec.GivenLetters.Count > 0 && rec.GivenLetters.SetEquals(q.CorrectLetters);
                }
                rec.Checked = true;
                _shell.Progress.Record(q, rec.IsCorrect);
            }
            else if (rec is null || !rec.Checked)
            {
                continue; // practice: skipped / unanswered questions are not counted
            }

            string given;
            if (q.IsOpen)
            {
                given = rec.GivenText ?? "";
            }
            else if (rec.GivenLetters.Count == 0)
            {
                given = "";
            }
            else
            {
                given = string.Join("\n", q.Options
                    .Where(o => rec.GivenLetters.Contains(o.Letter))
                    .Select(o => $"{o.Letter}) {o.Text}"));
            }

            results.Add(new QuizResult
            {
                Question = q,
                GivenAnswer = given,
                GivenLetters = rec.GivenLetters.ToList(),
                IsCorrect = rec.IsCorrect,
                WasOverridden = rec.Overridden,
            });
        }
        _shell.Progress.Save();

        if (results.Count == 0)
        {
            _shell.ShowMenu();
            return;
        }
        _shell.ShowResults(_options, results, DateTime.Now - _startedAt);
    }

    [RelayCommand]
    private void Quit()
    {
        _timer?.Stop();
        if (IsExam)
        {
            _finished = true;
            _shell.ShowMenu();
            return;
        }
        Finish();
    }

    public override void OnLeaving()
    {
        _timer?.Stop();
    }
}
