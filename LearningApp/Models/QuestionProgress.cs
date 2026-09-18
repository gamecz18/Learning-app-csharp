namespace LearningApp.Models;

/// <summary>Persistent learning statistics of one question (Leitner box based spaced repetition).</summary>
public sealed class QuestionProgress
{
    public int Attempts { get; set; }
    public int Correct { get; set; }
    public int Wrong { get; set; }
    /// <summary>Current streak of correct answers.</summary>
    public int Streak { get; set; }
    /// <summary>Leitner box 0..5. 0 = not learned yet / last answer wrong.</summary>
    public int Box { get; set; }
    public DateTime? NextDue { get; set; }
    public DateTime? LastAnswered { get; set; }
    public bool LastWrong { get; set; }

    public double Accuracy => Attempts == 0 ? 0 : (double)Correct / Attempts;
}
