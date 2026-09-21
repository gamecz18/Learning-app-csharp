using System.Text;
using System.Text.RegularExpressions;
using LearningApp.Models;

namespace LearningApp.Services;

/// <summary>
/// Parses the text question format:
/// <code>
/// Otázka: Text otázky?
/// Obrázek: obrazky/q001.png
/// A) První možnost
/// B) Druhá možnost
/// Odpověď: B
/// Poznámka: Doplňující informace
/// </code>
/// More than one correct option is written as "Odpověď: B, D".
/// Open questions have no options; alternatives in the answer are separated by "|".
/// Blocks in a .multi.txt file are separated by a line of "---".
/// </summary>
public static partial class QuestionParser
{
    [GeneratedRegex(@"^\s*-{3,}\s*$")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(@"^([A-Ja-j])[\)\.:]\s*(.*)$")]
    private static partial Regex OptionRegex();

    private static readonly string[] QuestionKeys = ["otázka:", "otazka:", "question:"];
    private static readonly string[] AnswerKeys = ["odpověď:", "odpoved:", "answer:"];
    private static readonly string[] NoteKeys = ["poznámka:", "poznamka:", "note:"];
    private static readonly string[] ImageKeys = ["obrázek:", "obrazek:", "image:"];

    public static IReadOnlyList<Question> ParseFile(string path, string topic, string group)
    {
        var content = File.ReadAllText(path, Encoding.UTF8);
        var baseDir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? "";
        var questions = new List<Question>();
        foreach (var block in SplitBlocks(content))
        {
            var q = ParseBlock(block, path, topic, group, baseDir);
            if (q is not null)
                questions.Add(q);
        }
        return questions;
    }

    public static IEnumerable<string> SplitBlocks(string content)
    {
        var current = new StringBuilder();
        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (SeparatorRegex().IsMatch(line))
            {
                if (current.Length > 0)
                    yield return current.ToString();
                current.Clear();
            }
            else
            {
                current.AppendLine(line);
            }
        }
        if (current.Length > 0)
            yield return current.ToString();
    }

    public static Question? ParseBlock(string block, string sourceFile = "", string topic = "", string group = "", string baseDir = "")
    {
        var text = new StringBuilder();
        var note = new StringBuilder();
        var answer = new StringBuilder();
        var options = new List<(string Letter, StringBuilder Text)>();
        StringBuilder? current = null;
        string? imageFile = null;

        foreach (var rawLine in block.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
                continue;

            if (TryStripKey(line, QuestionKeys, out var value))
            {
                text.Clear().Append(value);
                current = text;
                continue;
            }
            if (TryStripKey(line, AnswerKeys, out value))
            {
                answer.Clear().Append(value);
                current = answer;
                continue;
            }
            if (TryStripKey(line, NoteKeys, out value))
            {
                note.Clear().Append(value);
                current = note;
                continue;
            }
            if (TryStripKey(line, ImageKeys, out value))
            {
                imageFile = value;
                current = null;
                continue;
            }

            var m = OptionRegex().Match(line);
            if (m.Success)
            {
                var sb = new StringBuilder(m.Groups[2].Value.Trim());
                options.Add((m.Groups[1].Value.ToUpperInvariant(), sb));
                current = sb;
                continue;
            }

            // Continuation line: append to whatever field is currently being read.
            if (current is not null)
            {
                if (current.Length > 0)
                    current.Append(' ');
                current.Append(line);
            }
        }

        var questionText = text.ToString().Trim();
        var correct = answer.ToString().Trim();
        if (questionText.Length == 0 || correct.Length == 0)
            return null;

        var optionList = options
            .OrderBy(o => o.Letter, StringComparer.Ordinal)
            .Select(o => new AnswerOption(o.Letter, o.Text.ToString().Trim()))
            .ToList();

        if (optionList.Count > 0)
        {
            var letters = correct
                .ToUpperInvariant()
                .Split([',', ';', '+', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => s.TrimEnd(')', '.', ':'))
                .ToList();
            if (!letters.Any(l => optionList.Any(o => o.Letter == l)))
                return null; // the answer does not name any of the options - invalid question
        }

        string? imagePath = null;
        if (!string.IsNullOrWhiteSpace(imageFile))
        {
            var candidate = Path.IsPathRooted(imageFile) ? imageFile : Path.Combine(baseDir, imageFile);
            imagePath = Path.GetFullPath(candidate);
        }

        return new Question(questionText, optionList, correct, note.ToString().Trim(),
                            sourceFile, topic, group, imagePath);
    }

    private static bool TryStripKey(string line, string[] keys, out string value)
    {
        foreach (var key in keys)
        {
            if (line.StartsWith(key, StringComparison.OrdinalIgnoreCase))
            {
                value = line[key.Length..].Trim();
                return true;
            }
        }
        value = "";
        return false;
    }
}
