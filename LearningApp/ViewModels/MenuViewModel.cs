using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

public partial class MenuViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;

    public MenuViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
        _shuffleQuestions = shell.Settings.ShuffleQuestions;
        _shuffleOptions = shell.Settings.ShuffleOptions;
        _questionsPerRound = shell.Settings.QuestionsPerRound;
        Refresh();
    }

    [ObservableProperty] private string _statsText = "";
    [ObservableProperty] private string _selectionText = "";
    [ObservableProperty] private string _accuracyText = "";
    [ObservableProperty] private string _directoryText = "";
    [ObservableProperty] private bool _hasQuestions;
    [ObservableProperty] private bool _hasDue;
    [ObservableProperty] private bool _hasWeak;
    [ObservableProperty] private bool _hasAbcd;
    [ObservableProperty] private bool _hasOpen;
    [ObservableProperty] private string _message = "";

    // Chips shown on the coloured header band.
    [ObservableProperty] private string _chipQuestions = "";
    [ObservableProperty] private string _chipTopics = "";
    [ObservableProperty] private string _chipDue = "";
    [ObservableProperty] private string _chipWeak = "";
    [ObservableProperty] private string _chipLearned = "";
    [ObservableProperty] private string _chipAccuracy = "";
    [ObservableProperty] private double _learnedPercent;

    [ObservableProperty] private bool _shuffleQuestions;
    [ObservableProperty] private bool _shuffleOptions;
    [ObservableProperty] private decimal _questionsPerRound;

    partial void OnShuffleQuestionsChanged(bool value)
    {
        _shell.Settings.ShuffleQuestions = value;
        _shell.Settings.Save();
    }

    partial void OnShuffleOptionsChanged(bool value)
    {
        _shell.Settings.ShuffleOptions = value;
        _shell.Settings.Save();
    }

    partial void OnQuestionsPerRoundChanged(decimal value)
    {
        _shell.Settings.QuestionsPerRound = Math.Max(0, (int)value);
        _shell.Settings.Save();
    }

    public void Refresh()
    {
        var all = _shell.AllQuestions;
        var selected = _shell.SelectedQuestions;
        var abcd = selected.Count(q => !q.IsOpen);
        var open = selected.Count(q => q.IsOpen);

        HasQuestions = selected.Count > 0;
        HasAbcd = abcd > 0;
        HasOpen = open > 0;

        StatsText = all.Count == 0
            ? "Nebyly nalezeny žádné otázky – vyber složku s otázkami."
            : $"Načteno {all.Count} otázek z {_shell.Files.Count} souborů";

        var selectedFiles = _shell.Files.Count(f => f.IsSelected);
        SelectionText = $"Vybráno {selectedFiles} z {_shell.Files.Count} témat – {selected.Count} otázek ({abcd} ABCD, {open} otevřených).";

        var due = _shell.DueCount;
        HasDue = due > 0;

        var weak = _shell.WeakCount;
        HasWeak = weak > 0;

        var attempts = 0;
        var correct = 0;
        foreach (var q in selected)
        {
            var p = _shell.Progress.TryGet(q);
            if (p is null) continue;
            attempts += p.Attempts;
            correct += p.Correct;
        }
        var learned = selected.Count(q => _shell.Progress.TryGet(q) is { Box: >= 3 });

        ChipQuestions = $"📚 {selected.Count} otázek";
        ChipTopics = $"📁 {selectedFiles}/{_shell.Files.Count} témat";
        ChipDue = due == 0 ? "🔁 vše zopakováno" : $"🔁 {due} k opakování";
        ChipWeak = weak == 0 ? "🎯 žádné slabé" : $"🎯 {weak} slabých";
        ChipLearned = $"🌱 naučeno {learned}/{selected.Count}";
        ChipAccuracy = attempts == 0 ? "📈 bez statistik" : $"📈 úspěšnost {100.0 * correct / attempts:0} %";
        LearnedPercent = selected.Count == 0 ? 0 : 100.0 * learned / selected.Count;

        AccuracyText = attempts == 0
            ? "Zatím žádné odpovědi – statistiky se začnou počítat po prvním kole."
            : $"Odpovědí celkem {attempts}, správně {correct}.";

        DirectoryText = _shell.QuestionsDirectory;
    }

    private void Start(string title, IEnumerable<Question> questions, int? limit = null)
    {
        var list = _shell.PrepareRound(questions, limit);
        if (list.Count == 0)
        {
            Message = "Žádné otázky k dispozici pro tento výběr.";
            return;
        }
        _shell.StartQuiz(new QuizOptions
        {
            Title = title,
            Questions = list,
            Mode = QuizMode.Practice,
            ShuffleOptions = _shell.Settings.ShuffleOptions,
        });
    }

    [RelayCommand] private void StartAll() => Start("Procvičování – všechny otázky", _shell.SelectedQuestions);
    [RelayCommand] private void StartAbcd() => Start("Procvičování – ABCD", _shell.SelectedQuestions.Where(q => !q.IsOpen));
    [RelayCommand] private void StartOpen() => Start("Procvičování – otevřené", _shell.SelectedQuestions.Where(q => q.IsOpen));

    [RelayCommand]
    private void StartDue()
    {
        var now = DateTime.Now;
        // Learned-but-due first, then new ones, so repetitions are not crowded out by new material.
        var due = _shell.SelectedQuestions.Where(q => _shell.Progress.IsDue(q, now)).ToList();
        var ordered = due.Where(q => !_shell.Progress.IsNew(q)).Concat(due.Where(_shell.Progress.IsNew));
        Start("Opakování – co je dnes na řadě", ordered);
    }

    [RelayCommand]
    private void StartWeak() => Start("Procvičování slabých otázek", _shell.SelectedQuestions.Where(_shell.Progress.IsWeak), limit: 0);

    [RelayCommand]
    private void StartFlashcards()
    {
        var now = DateTime.Now;
        var selected = _shell.SelectedQuestions;
        var due = selected.Where(q => _shell.Progress.IsDue(q, now)).ToList();
        var list = _shell.PrepareRound(due.Count > 0 ? due : selected);
        if (list.Count == 0)
        {
            Message = "Žádné otázky k dispozici.";
            return;
        }
        _shell.StartFlashcards(due.Count > 0 ? "Kartičky – k opakování" : "Kartičky – všechny", list);
    }

    [RelayCommand] private void ShowExamSetup() => _shell.ShowExamSetup();
    [RelayCommand] private void ShowBrowse() => _shell.ShowBrowse();
    [RelayCommand] private void ShowStats() => _shell.ShowStats();
    [RelayCommand] private void ShowFileSelection() => _shell.ShowFileSelection();

    [RelayCommand]
    private void Reload()
    {
        _shell.LoadQuestions();
        Refresh();
        Message = "Otázky znovu načteny.";
    }

    /// <summary>Called from the view after the user picked a folder.</summary>
    public void ChangeDirectory(string path) => _shell.ChangeQuestionsDirectory(path);
}
