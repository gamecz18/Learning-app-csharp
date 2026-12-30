using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LearningApp.Models;
using LearningApp.Services;

namespace LearningApp.ViewModels;

/// <summary>Application shell: owns the loaded questions, settings and progress, and performs navigation.</summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private static readonly Random Rng = new();

    private readonly Dictionary<string, Question> _bySessionKey = new();

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    public AppSettings Settings { get; }
    public ProgressStore Progress { get; }
    public SessionStore Sessions { get; }
    public ObservableCollection<QuestionFile> Files { get; } = new();

    public string QuestionsDirectory { get; private set; } = "";

    public MainWindowViewModel()
    {
        Settings = AppSettings.Load();
        Progress = ProgressStore.Load();
        Sessions = SessionStore.Load();
        QuestionsDirectory = QuestionRepository.FindDefaultDirectory(Settings.QuestionsDirectory)
                             ?? Path.Combine(AppContext.BaseDirectory, QuestionRepository.DefaultDirectoryName);
        LoadQuestions();
        ShowMenu();
    }

    public IReadOnlyList<Question> AllQuestions => Files.SelectMany(f => f.Questions).ToList();

    public IReadOnlyList<Question> SelectedQuestions =>
        Files.Where(f => f.IsSelected).SelectMany(f => f.Questions).ToList();

    public int DueCount => SelectedQuestions.Count(q => Progress.IsDue(q, DateTime.Now));
    public int WeakCount => SelectedQuestions.Count(Progress.IsWeak);

    // ---- data ----------------------------------------------------------

    public void LoadQuestions()
    {
        Files.Clear();
        foreach (var file in QuestionRepository.LoadDirectory(QuestionsDirectory))
        {
            file.IsSelected = !Settings.DeselectedFiles.Contains(file.RelativePath, StringComparer.OrdinalIgnoreCase);
            Files.Add(file);
        }
        _bySessionKey.Clear();
        foreach (var q in AllQuestions)
            _bySessionKey.TryAdd(q.SessionKey, q);
    }

    public void ChangeQuestionsDirectory(string path)
    {
        if (!Directory.Exists(path))
            return;
        QuestionsDirectory = Path.GetFullPath(path);
        Settings.QuestionsDirectory = QuestionsDirectory;
        Settings.DeselectedFiles.Clear();
        Settings.Save();
        LoadQuestions();
        ShowMenu();
    }

    public void SaveSelection()
    {
        Settings.DeselectedFiles = Files.Where(f => !f.IsSelected).Select(f => f.RelativePath).ToList();
        Settings.Save();
    }

    public void SaveAll()
    {
        (CurrentPage as QuizViewModel)?.SaveSession();
        Settings.Save();
        Progress.Save();
    }

    /// <summary>Returns the questions shuffled, or in the original order when shuffling is turned off.</summary>
    public List<Question> Arrange(IEnumerable<Question> source)
    {
        var list = source.ToList();
        if (Settings.ShuffleQuestions)
            Shuffle(list);
        return list;
    }

    /// <summary>Splits off the first round; the rest waits for the next ones.</summary>
    public (List<Question> Round, List<Question> Upcoming) SplitRound(IReadOnlyList<Question> questions)
    {
        var size = RoundLength(questions.Count);
        return (questions.Take(size).ToList(), questions.Skip(size).ToList());
    }

    /// <summary>Length of the next round when the given number of questions is available.</summary>
    public int RoundLength(int available) =>
        Settings.RoundSize > 0 ? Math.Min(Settings.RoundSize, available) : available;

    public static void Shuffle<T>(IList<T> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = Rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ---- navigation ----------------------------------------------------

    private void Navigate(ViewModelBase page)
    {
        CurrentPage?.OnLeaving();
        CurrentPage = page;
    }

    public void ShowMenu() => Navigate(new MenuViewModel(this));
    public void ShowFileSelection() => Navigate(new FileSelectionViewModel(this));
    public void ShowExamSetup() => Navigate(new ExamSetupViewModel(this));
    public void ShowBrowse() => Navigate(new BrowseViewModel(this));
    public void ShowStats() => Navigate(new StatsViewModel(this));

    public void StartQuiz(QuizOptions options, QuizResume? resume = null) =>
        Navigate(new QuizViewModel(this, options, resume));

    /// <summary>Continues a saved run: the round in progress, or the next one when the last was completed.</summary>
    public void ContinueSession(string id)
    {
        if (Sessions.TryGet(id) is { } saved && Restore(saved) is { } restored)
            StartQuiz(restored.Options, restored.Resume);
        else
            ShowMenu();
    }

    /// <summary>
    /// Turns a saved run back into live questions. Questions that no longer exist are left out;
    /// returns null when none is left.
    /// </summary>
    public (QuizOptions Options, QuizResume Resume)? Restore(SavedSession saved)
    {
        var answers = saved.Round.Where(a => _bySessionKey.ContainsKey(a.Key)).ToList();
        var round = answers.Select(a => _bySessionKey[a.Key]).ToList();
        var upcoming = saved.Queue.Where(_bySessionKey.ContainsKey).Select(k => _bySessionKey[k]).ToList();
        var index = saved.Round.Take(saved.Index).Count(a => _bySessionKey.ContainsKey(a.Key));

        if (round.Count == 0)
        {
            (round, upcoming) = SplitRound(upcoming);
            index = 0;
        }
        if (round.Count == 0)
            return null;

        var options = new QuizOptions
        {
            Title = saved.Title,
            Questions = round,
            Mode = saved.Mode,
            TimeLimit = saved.TimeLimitSeconds is { } limit ? TimeSpan.FromSeconds(limit) : null,
            ShuffleOptions = saved.ShuffleOptions,
            SessionId = saved.Id,
            ParentSessionId = saved.ParentId,
            Upcoming = upcoming,
            SeriesDone = saved.SeriesDone,
        };
        var remaining = saved.RemainingSeconds is { } left ? TimeSpan.FromSeconds(left) : (TimeSpan?)null;
        return (options, new QuizResume(answers, Math.Min(index, round.Count - 1),
                                        TimeSpan.FromSeconds(saved.ElapsedSeconds), remaining));
    }

    public void StartFlashcards(string title, IReadOnlyList<Question> questions) =>
        Navigate(new FlashcardsViewModel(this, title, questions));

    public void ShowResults(QuizOptions options, IReadOnlyList<QuizResult> results, TimeSpan elapsed) =>
        Navigate(new ResultsViewModel(this, options, results, elapsed));

    public void ShowReview(ResultsViewModel results, bool onlyWrong) =>
        Navigate(new ReviewViewModel(this, results, onlyWrong));

    public void ShowResults(ResultsViewModel results) => Navigate(results);
}
