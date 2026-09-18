using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using LearningApp.Models;
using LearningApp.Services;

namespace LearningApp.ViewModels;

/// <summary>Application shell: owns the loaded questions, settings and progress, and performs navigation.</summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private static readonly Random Rng = new();

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    public AppSettings Settings { get; }
    public ProgressStore Progress { get; }
    public ObservableCollection<QuestionFile> Files { get; } = new();

    public string QuestionsDirectory { get; private set; } = "";

    public MainWindowViewModel()
    {
        Settings = AppSettings.Load();
        Progress = ProgressStore.Load();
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
        Settings.Save();
        Progress.Save();
    }

    /// <summary>Applies the shuffle / limit settings to a set of questions.</summary>
    public List<Question> PrepareRound(IEnumerable<Question> source, int? limit = null)
    {
        var list = source.ToList();
        if (Settings.ShuffleQuestions)
            Shuffle(list);
        var max = limit ?? Settings.QuestionsPerRound;
        if (max > 0 && list.Count > max)
            list = list.Take(max).ToList();
        return list;
    }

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

    public void StartQuiz(QuizOptions options) => Navigate(new QuizViewModel(this, options));

    public void StartFlashcards(string title, IReadOnlyList<Question> questions) =>
        Navigate(new FlashcardsViewModel(this, title, questions));

    public void ShowResults(QuizOptions options, IReadOnlyList<QuizResult> results, TimeSpan elapsed) =>
        Navigate(new ResultsViewModel(this, options, results, elapsed));

    public void ShowReview(ResultsViewModel results, bool onlyWrong) =>
        Navigate(new ReviewViewModel(this, results, onlyWrong));

    public void ShowResults(ResultsViewModel results) => Navigate(results);
}
