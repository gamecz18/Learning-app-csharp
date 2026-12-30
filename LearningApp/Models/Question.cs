using System.Security.Cryptography;
using System.Text;
using Avalonia.Media;

namespace LearningApp.Models;

/// <summary>One answer option of an ABCD question.</summary>
public sealed record AnswerOption(string Letter, string Text);

/// <summary>A single question loaded from a question file.</summary>
public sealed class Question
{
    private static readonly char[] LetterSeparators = [',', ';', '+', ' ', '\t'];

    public Question(
        string text,
        IReadOnlyList<AnswerOption> options,
        string correctAnswer,
        string note,
        string sourceFile,
        string topic,
        string group,
        string? imagePath = null)
    {
        Text = text;
        Options = options;
        CorrectAnswer = correctAnswer;
        Note = note;
        SourceFile = sourceFile;
        Topic = topic;
        Group = group;
        ImagePath = imagePath;

        if (options.Count > 0)
        {
            CorrectLetters = correctAnswer
                .Split(LetterSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.TrimEnd(')', '.', ':').ToUpperInvariant())
                .Where(s => options.Any(o => o.Letter == s))
                .Distinct()
                .ToList();
            AcceptedAnswers = [correctAnswer];
        }
        else
        {
            CorrectLetters = [];
            var accepted = correctAnswer
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            AcceptedAnswers = accepted.Length > 0 ? accepted : [correctAnswer];
        }

        Id = ComputeId(text);
        SessionKey = ComputeId(string.Join('\n', options.Select(o => $"{o.Letter}) {o.Text}").Prepend(text).Prepend(topic).Prepend(group)));
    }

    /// <summary>Question text.</summary>
    public string Text { get; }

    /// <summary>Options in the order they appear in the file (A, B, C, ...). Empty for open questions.</summary>
    public IReadOnlyList<AnswerOption> Options { get; }

    /// <summary>Raw answer field from the file.</summary>
    public string CorrectAnswer { get; }

    /// <summary>Letters of all correct options; empty for open questions.</summary>
    public IReadOnlyList<string> CorrectLetters { get; }

    /// <summary>True when more than one option has to be ticked.</summary>
    public bool IsMultiChoice => CorrectLetters.Count > 1;

    /// <summary>Optional explanation shown after answering.</summary>
    public string Note { get; }

    public string SourceFile { get; }

    /// <summary>File name without the .single.txt / .multi.txt suffix.</summary>
    public string Topic { get; }

    /// <summary>Sub-folder (relative to the questions directory) the file lives in, or empty.</summary>
    public string Group { get; }

    /// <summary>Full path of an illustration belonging to the question, or null.</summary>
    public string? ImagePath { get; }

    public bool HasImage => ImagePath is not null;

    /// <summary>The illustration, loaded on first use.</summary>
    public IImage? Image => ImageCache.Get(ImagePath);

    /// <summary>Stable identifier derived from the question text, used for progress tracking.</summary>
    public string Id { get; }

    /// <summary>
    /// Identifies this exact question including its options. Unlike <see cref="Id"/> it tells apart questions
    /// sharing the same wording, and it changes when the options change (saved letters would no longer fit).
    /// </summary>
    public string SessionKey { get; }

    public bool IsOpen => Options.Count == 0;

    /// <summary>All accepted answers for an open question (first is the canonical one).</summary>
    public IReadOnlyList<string> AcceptedAnswers { get; }

    public string PrimaryAnswer => AcceptedAnswers[0];

    /// <summary>Text of the correct option(s) for ABCD questions, or the primary answer for open ones.</summary>
    public string CorrectAnswerDisplay
    {
        get
        {
            if (IsOpen)
                return PrimaryAnswer;
            var parts = CorrectLetters
                .Select(l => Options.FirstOrDefault(o => o.Letter == l))
                .Where(o => o is not null)
                .Select(o => $"{o!.Letter}) {o.Text}");
            var joined = string.Join("\n", parts);
            return joined.Length == 0 ? CorrectAnswer : joined;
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
