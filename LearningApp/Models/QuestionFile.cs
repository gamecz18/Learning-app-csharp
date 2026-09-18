using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LearningApp.Models;

/// <summary>A question file (topic) together with the questions it contains and its selection state.</summary>
public sealed partial class QuestionFile : ObservableObject
{
    public QuestionFile(string path, string relativePath, string topic, string group, IReadOnlyList<Question> questions)
    {
        Path = path;
        RelativePath = relativePath;
        Topic = topic;
        Group = group;
        Questions = questions;
    }

    public string Path { get; }
    public string RelativePath { get; }
    public string Topic { get; }
    public string Group { get; }
    public IReadOnlyList<Question> Questions { get; }

    public int AbcdCount => Questions.Count(q => !q.IsOpen);
    public int OpenCount => Questions.Count(q => q.IsOpen);

    public string DisplayName => string.IsNullOrEmpty(Group) ? Topic : $"{Group} / {Topic}";
    public string CountText => $"{Questions.Count} otázek ({AbcdCount} ABCD, {OpenCount} otevřených)";

    /// <summary>Stable colour of this topic, used for the accent stripe in lists.</summary>
    public IBrush Accent => TopicPalette.BrushFor(Topic);

    [ObservableProperty]
    private bool _isSelected = true;
}
