using System.Security.Cryptography;
using System.Text;

namespace LearningApp.Models;

/// <summary>One answer option of an ABCD question.</summary>
public sealed record AnswerOption(string Letter, string Text);

/// <summary>A single question loaded from a question file.</summary>
public sealed class Question
{
    public Question(
        string text,
        IReadOnlyList<AnswerOption> options,
        string correctAnswer,
        string note,
        string sourceFile,
        string topic,
        string group)
    {
        Text = text;
        Options = options;
        CorrectAnswer = correctAnswer;
        Note = note;
        SourceFile = sourceFile;
        Topic = topic;
        Group = group;

        AcceptedAnswers = options.Count == 0
            ? correctAnswer.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [correctAnswer];
        if (AcceptedAnswers.Count == 0)
            AcceptedAnswers = [correctAnswer];

        Id = ComputeId(text);
    }

    /// <summary>Question text.</summary>
    public string Text { get; }

    /// <summary>Options in the order they appear in the file (A, B, C, ...). Empty for open questions.</summary>
    public IReadOnlyList<AnswerOption> Options { get; }

    /// <summary>Letter of the correct option (ABCD) or the answer text (open question, may contain "|" alternatives).</summary>
    public string CorrectAnswer { get; }

    /// <summary>Optional explanation shown after answering.</summary>
    public string Note { get; }

    public string SourceFile { get; }

    /// <summary>File name without the .single.txt / .multi.txt suffix.</summary>
    public string Topic { get; }

    /// <summary>Sub-folder (relative to the questions directory) the file lives in, or empty.</summary>
    public string Group { get; }

    /// <summary>Stable identifier derived from the question text, used for progress tracking.</summary>
    public string Id { get; }

    public bool IsOpen => Options.Count == 0;

    /// <summary>All accepted answers for an open question (first is the canonical one).</summary>
    public IReadOnlyList<string> AcceptedAnswers { get; }

    public string PrimaryAnswer => AcceptedAnswers[0];

    /// <summary>Text of the correct option for ABCD questions, or the primary answer for open ones.</summary>
    public string CorrectAnswerDisplay
    {
        get
        {
            if (IsOpen)
                return PrimaryAnswer;
            var opt = Options.FirstOrDefault(o => o.Letter == CorrectAnswer);
            return opt is null ? CorrectAnswer : $"{opt.Letter}) {opt.Text}";
        }
    }

    public bool HasNote => !string.IsNullOrWhiteSpace(Note);

    private static string ComputeId(string text)
    {
        var normalized = string.Join(' ', text.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(bytes)[..16].ToLowerInvariant();
    }
}
