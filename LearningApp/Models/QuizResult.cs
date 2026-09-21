namespace LearningApp.Models;

public enum QuizMode
{
    /// <summary>Immediate feedback after each question.</summary>
    Practice,
    /// <summary>No feedback until the end, optional time limit (exam simulation).</summary>
    Exam,
}

/// <summary>Configuration for one quiz run.</summary>
public sealed class QuizOptions
{
    public required string Title { get; init; }
    public required IReadOnlyList<Question> Questions { get; init; }
    public QuizMode Mode { get; init; } = QuizMode.Practice;
    public TimeSpan? TimeLimit { get; init; }
    public bool ShuffleOptions { get; init; } = true;
}

/// <summary>Outcome of one answered question.</summary>
public sealed class QuizResult
{
    public required Question Question { get; init; }
    /// <summary>What the user answered, in a human readable form ("B) text" or the typed text). Empty when skipped.</summary>
    public required string GivenAnswer { get; init; }
    /// <summary>Option letters chosen (original letters from the file); empty for open questions.</summary>
    public IReadOnlyList<string> GivenLetters { get; init; } = [];
    public required bool IsCorrect { get; init; }
    public bool WasOverridden { get; init; }
    public bool WasSkipped => string.IsNullOrEmpty(GivenAnswer);
}
