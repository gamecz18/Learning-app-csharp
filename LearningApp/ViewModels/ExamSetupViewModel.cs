using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

public partial class ExamSetupViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;

    public ExamSetupViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
        var available = shell.SelectedQuestions.Count;
        MaxCount = Math.Max(1, available);
        _questionCount = Math.Clamp(shell.Settings.ExamQuestionCount, 1, MaxCount);
        _minutes = Math.Max(0, shell.Settings.ExamMinutes);
        InfoText = $"K dispozici je {available} otázek z vybraných témat. " +
                   "Během zkoušky neuvidíš správné odpovědi – vyhodnotí se až na konci. " +
                   "Mezi otázkami můžeš přecházet a odpovědi měnit.";
    }

    public int MaxCount { get; }
    public string InfoText { get; }

    [ObservableProperty] private decimal _questionCount;
    [ObservableProperty] private decimal _minutes;
    [ObservableProperty] private bool _onlyAbcd;

    [RelayCommand]
    private void Start()
    {
        var count = Math.Clamp((int)QuestionCount, 1, MaxCount);
        var minutes = Math.Max(0, (int)Minutes);
        _shell.Settings.ExamQuestionCount = count;
        _shell.Settings.ExamMinutes = minutes;
        _shell.Settings.Save();

        var pool = _shell.SelectedQuestions.Where(q => !OnlyAbcd || !q.IsOpen).ToList();
        MainWindowViewModel.Shuffle(pool);
        var questions = pool.Take(count).ToList();
        if (questions.Count == 0)
            return;

        _shell.StartQuiz(new QuizOptions
        {
            Title = "Zkouška nanečisto",
            Questions = questions,
            Mode = QuizMode.Exam,
            TimeLimit = minutes > 0 ? TimeSpan.FromMinutes(minutes) : null,
            ShuffleOptions = _shell.Settings.ShuffleOptions,
        });
    }

    [RelayCommand] private void Back() => _shell.ShowMenu();
}
