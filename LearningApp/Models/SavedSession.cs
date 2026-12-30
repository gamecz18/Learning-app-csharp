using LearningApp.Services;

namespace LearningApp.Models;

/// <summary>
/// An unfinished quiz as stored on disk. A practice run over many questions is split into rounds:
/// <see cref="Round"/> is the round in progress, <see cref="Queue"/> what has not been asked yet.
/// Questions are referenced by <see cref="Question.SessionKey"/>.
/// </summary>
public sealed class SavedSession
{
    public string Id { get; set; } = "";
    /// <summary>Run this one was started from (e.g. "repeat the wrong ones"), offered again afterwards.</summary>
    public string? ParentId { get; set; }
    public string Title { get; set; } = "";
    public QuizMode Mode { get; set; }
    public bool ShuffleOptions { get; set; }
    public DateTime SavedAt { get; set; }

    /// <summary>Questions already answered in the previous rounds.</summary>
    public int SeriesDone { get; set; }
    /// <summary>Empty when the last round was completed and the next one has not started yet.</summary>
    public List<SavedAnswer> Round { get; set; } = new();
    public List<string> Queue { get; set; } = new();

    public int Index { get; set; }
    public double ElapsedSeconds { get; set; }
    public double? TimeLimitSeconds { get; set; }
    public double? RemainingSeconds { get; set; }
}

/// <summary>State of one question of the round in progress.</summary>
public sealed class SavedAnswer
{
    public string Key { get; set; } = "";
    /// <summary>Original letters in the order they were displayed; null when not shown yet.</summary>
    public List<string>? OptionOrder { get; set; }
    public List<string> GivenLetters { get; set; } = new();
    public string? GivenText { get; set; }
    public bool Checked { get; set; }
    public bool IsCorrect { get; set; }
    public bool Overridden { get; set; }
    public AnswerVerdict Verdict { get; set; }

    public bool HasAnswer => GivenLetters.Count > 0 || !string.IsNullOrWhiteSpace(GivenText);
}

/// <summary>Where to continue inside a round. Answers are parallel to <see cref="QuizOptions.Questions"/>.</summary>
public sealed record QuizResume(IReadOnlyList<SavedAnswer> Answers, int Index, TimeSpan Elapsed, TimeSpan? Remaining);
