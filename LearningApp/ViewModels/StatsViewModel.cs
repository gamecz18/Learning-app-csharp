using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;
using LearningApp.Services;

namespace LearningApp.ViewModels;

public sealed record TopicStatsRow(string Name, int Questions, int Seen, int Learned, int Attempts, int Correct, int Due)
{
    public string AccuracyText => Attempts == 0 ? "–" : $"{100.0 * Correct / Attempts:0} %";
    public double Accuracy => Attempts == 0 ? 0 : 100.0 * Correct / Attempts;
    public double LearnedPercent => Questions == 0 ? 0 : 100.0 * Learned / Questions;
    public string SeenText => $"{Seen} / {Questions}";
    public string LearnedText => $"{Learned} / {Questions}";
    public string DueText => Due == 0 ? "–" : Due.ToString();
    public IBrush Accent => TopicPalette.BrushFor(Name);
    public bool IsGood => Attempts > 0 && Accuracy >= 80;
    public bool IsOk => Attempts > 0 && Accuracy is >= 50 and < 80;
    public bool IsBad => Attempts > 0 && Accuracy < 50;
}

public sealed record BoxRow(int Box, int Count, int Max)
{
    public string Label => Box switch
    {
        0 => "0 · nové / špatně",
        1 => "1 · za 1 den",
        2 => "2 · za 3 dny",
        3 => "3 · za 7 dní",
        4 => "4 · za 14 dní",
        _ => $"{Box} · zvládnuté (30 dní)",
    };
    public double Percent => Max == 0 ? 0 : 100.0 * Count / Max;
    public IBrush Accent => Box switch
    {
        0 => new SolidColorBrush(Color.Parse("#D32F2F")),
        1 => new SolidColorBrush(Color.Parse("#E08A1E")),
        2 => new SolidColorBrush(Color.Parse("#C7B32A")),
        3 => new SolidColorBrush(Color.Parse("#14A0A0")),
        4 => new SolidColorBrush(Color.Parse("#3D7BE0")),
        _ => new SolidColorBrush(Color.Parse("#2E9E4F")),
    };
}

public sealed record HardQuestionRow(string Topic, string Text, int Correct, int Wrong)
{
    public string CountText => $"✅ {Correct} · ❌ {Wrong}";
    public IBrush Accent => TopicPalette.BrushFor(Topic);
}

public partial class StatsViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;

    public StatsViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
        Refresh();
    }

    [ObservableProperty] private string _overallText = "";
    [ObservableProperty] private string _chipAnswers = "";
    [ObservableProperty] private string _chipAccuracy = "";
    [ObservableProperty] private string _chipSeen = "";
    [ObservableProperty] private string _chipDue = "";
    [ObservableProperty] private List<BoxRow> _boxRows = new();
    [ObservableProperty] private List<TopicStatsRow> _topicRows = new();
    [ObservableProperty] private List<HardQuestionRow> _hardRows = new();
    [ObservableProperty] private bool _hasHard;
    [ObservableProperty] private bool _confirmReset;

    private void Refresh()
    {
        var questions = _shell.AllQuestions;
        var progress = _shell.Progress;
        var now = DateTime.Now;

        var attempts = 0;
        var correct = 0;
        var seen = 0;
        var boxes = new int[ProgressStore.MaxBox + 1];
        foreach (var q in questions)
        {
            var p = progress.TryGet(q);
            if (p is null || p.Attempts == 0)
            {
                boxes[0]++;
                continue;
            }
            seen++;
            attempts += p.Attempts;
            correct += p.Correct;
            boxes[p.Box]++;
        }
        var due = questions.Count(q => progress.IsDue(q, now));

        OverallText = attempts == 0
            ? "Zatím nemáš žádné odpovědi. Spusť procvičování nebo kartičky."
            : "Přehled tvého pokroku napříč všemi tématy.";

        ChipAnswers = $"🧮 {attempts} odpovědí";
        ChipAccuracy = attempts == 0 ? "📈 bez statistik" : $"📈 {100.0 * correct / attempts:0} % správně";
        ChipSeen = $"👀 viděno {seen}/{questions.Count}";
        ChipDue = $"🔁 {due} k opakování";

        var maxBox = boxes.Length == 0 ? 0 : boxes.Max();
        BoxRows = boxes.Select((c, i) => new BoxRow(i, c, maxBox)).ToList();

        TopicRows = _shell.Files
            .Select(f =>
            {
                var a = 0; var c = 0; var s = 0; var learned = 0; var d = 0;
                foreach (var q in f.Questions)
                {
                    var p = progress.TryGet(q);
                    if (progress.IsDue(q, now)) d++;
                    if (p is null || p.Attempts == 0) continue;
                    s++;
                    a += p.Attempts;
                    c += p.Correct;
                    if (p.Box >= 3) learned++;
                }
                return new TopicStatsRow(f.DisplayName, f.Questions.Count, s, learned, a, c, d);
            })
            .ToList();

        HardRows = questions
            .Select(q => (q, p: progress.TryGet(q)))
            .Where(t => t.p is { Wrong: > 0 })
            .OrderByDescending(t => t.p!.Wrong - t.p.Correct)
            .ThenByDescending(t => t.p!.Wrong)
            .Take(15)
            .Select(t => new HardQuestionRow(t.q.Topic, t.q.Text, t.p!.Correct, t.p.Wrong))
            .ToList();
        HasHard = HardRows.Count > 0;
    }

    [RelayCommand]
    private void Reset()
    {
        if (!ConfirmReset)
        {
            ConfirmReset = true;
            return;
        }
        _shell.Progress.Reset();
        ConfirmReset = false;
        Refresh();
    }

    [RelayCommand] private void CancelReset() => ConfirmReset = false;
    [RelayCommand] private void Back() => _shell.ShowMenu();
}
