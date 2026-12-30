using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

public sealed record TopicRow(string Name, int Correct, int Total)
{
    public string PercentText => Total == 0 ? "–" : $"{100.0 * Correct / Total:0} %";
    public string CountText => $"{Correct} / {Total}";
    public double Percent => Total == 0 ? 0 : 100.0 * Correct / Total;
    public IBrush Accent => TopicPalette.BrushFor(Name);
    public bool IsGood => Percent >= 80;
    public bool IsOk => Percent is >= 50 and < 80;
    public bool IsBad => Percent < 50;
}

public partial class ResultsViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;
    private readonly QuizOptions _options;
    private readonly string? _nextSessionId;

    public ResultsViewModel(MainWindowViewModel shell, QuizOptions options, IReadOnlyList<QuizResult> results, TimeSpan elapsed)
    {
        _shell = shell;
        _options = options;
        Results = results;

        var correct = results.Count(r => r.IsCorrect);
        var total = results.Count;
        Percent = total == 0 ? 0 : 100.0 * correct / total;

        Title = options.Mode == QuizMode.Exam ? "Výsledek zkoušky nanečisto" : "Výsledky";
        ScoreText = $"{correct} / {total} správně";
        PercentText = $"{Percent:0.#} %";
        TimeText = $"Čas: {(int)elapsed.TotalMinutes} min {elapsed.Seconds} s";
        Verdict = Percent switch
        {
            >= 90 => "🏆 Výborně!",
            >= 70 => "👍 Dobrá práce!",
            >= 50 => "📖 Ještě trochu procvičuj.",
            _ => "💪 Nevzdávej to, příště to bude lepší!",
        };

        // What is left of this run, or of the one it was started from.
        var next = shell.Sessions.TryGet(options.SessionId) ?? shell.Sessions.TryGet(options.ParentSessionId);
        if (next is not null && shell.Restore(next) is { } restored)
        {
            _nextSessionId = next.Id;
            var left = restored.Options.Questions.Count + restored.Options.Upcoming.Count;
            NextRoundText = next.Round.Count > 0
                ? $"▶  Pokračovat: {next.Title}"
                : $"▶  Další kolo: {CzechText.Questions(restored.Options.Questions.Count)} (zbývá {left} z {restored.Options.SeriesTotal})";
        }

        WrongCount = total - correct;
        SkippedCount = results.Count(r => r.WasSkipped);

        TopicRows = results
            .GroupBy(r => string.IsNullOrEmpty(r.Question.Group) ? r.Question.Topic : $"{r.Question.Group} / {r.Question.Topic}")
            .Select(g => new TopicRow(g.Key, g.Count(r => r.IsCorrect), g.Count()))
            .OrderBy(r => r.Percent)
            .ThenBy(r => r.Name)
            .ToList();
    }

    public IReadOnlyList<QuizResult> Results { get; }
    public string Title { get; }
    public string ScoreText { get; }
    public string PercentText { get; }
    public string TimeText { get; }
    public string Verdict { get; }
    public double Percent { get; }
    public int WrongCount { get; }
    public int SkippedCount { get; }
    public bool HasNextRound => _nextSessionId is not null;
    public string NextRoundText { get; } = "";
    public bool HasWrong => WrongCount > 0;
    public bool HasSkipped => SkippedCount > 0;
    public string SkippedText => $"Nezodpovězeno: {SkippedCount}";
    public string CorrectCountText => $"{Results.Count(r => r.IsCorrect)} správně";
    public string WrongCountText => $"{WrongCount} chybně";
    public IReadOnlyList<TopicRow> TopicRows { get; }
    public bool HasMultipleTopics => TopicRows.Count > 1;

    public bool IsGood => Percent >= 80;
    public bool IsOk => Percent is >= 50 and < 80;
    public bool IsBad => Percent < 50;

    [RelayCommand]
    private void NextRound()
    {
        if (_nextSessionId is not null)
            _shell.ContinueSession(_nextSessionId);
    }

    [RelayCommand] private void ReviewAll() => _shell.ShowReview(this, onlyWrong: false);
    [RelayCommand] private void ReviewWrong() => _shell.ShowReview(this, onlyWrong: true);

    [RelayCommand]
    private void RetryWrong()
    {
        var wrong = Results.Where(r => !r.IsCorrect).Select(r => r.Question).ToList();
        if (wrong.Count == 0) return;
        MainWindowViewModel.Shuffle(wrong);
        _shell.StartQuiz(new QuizOptions
        {
            Title = "Oprava chyb",
            Questions = wrong,
            Mode = QuizMode.Practice,
            ParentSessionId = _nextSessionId,
            ShuffleOptions = _options.ShuffleOptions,
        });
    }

    [RelayCommand]
    private void RetryAll()
    {
        var all = _options.Questions.ToList();
        MainWindowViewModel.Shuffle(all);
        _shell.StartQuiz(new QuizOptions
        {
            Title = _options.Title,
            Questions = all,
            Mode = _options.Mode,
            TimeLimit = _options.TimeLimit,
            ParentSessionId = _nextSessionId,
            ShuffleOptions = _options.ShuffleOptions,
        });
    }

    [RelayCommand] private void Menu() => _shell.ShowMenu();
}
