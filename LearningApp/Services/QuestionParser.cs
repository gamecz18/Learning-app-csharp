using System.Text;
using System.Text.RegularExpressions;
using LearningApp.Models;

namespace LearningApp.Services;

/// <summary>
/// Parses the text question format:
/// <code>
/// Otázka: Text otázky?
/// A) První možnost
/// B) Druhá možnost
/// Odpověď: B
/// Poznámka: Doplňující informace
/// </code>
/// Open questions have no options; alternatives in the answer are separated by "|".
/// Blocks in a .multi.txt file are separated by a line of "---".
/// </summary>
public static partial class QuestionParser
{
    [GeneratedRegex(@"^\s*-{3,}\s*$")]
    private static partial Regex SeparatorRegex();

    [GeneratedRegex(@"^([A-Ha-h])[\)\.:]\s*(.*)$")]
    private static partial Regex OptionRegex();

    private static readonly string[] QuestionKeys = ["otázka:", "otazka:", "question:"];
    private static readonly string[] AnswerKeys = ["odpověď:", "odpoved:", "answer:"];
    private static readonly string[] NoteKeys = ["poznámka:", "poznamka:", "note:"];

    public static IReadOnlyList<Question> ParseFile(string path, string topic, string group)
    {
        var content = File.ReadAllText(path, Encoding.UTF8);
        var questions = new List<Question>();
        foreach (var block in SplitBlocks(content))
        {
            var q = ParseBlock(block, path, topic, group);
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

    public static Question? ParseBlock(string block, string sourceFile = "", string topic = "", string group = "")
    {
        var text = new StringBuilder();
        var note = new StringBuilder();
        var answer = new StringBuilder();
        var options = new List<(string Letter, StringBuilder Text)>();
        StringBuilder? current = null;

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
            correct = correct.ToUpperInvariant();
            // "Odpověď: B) text" -> "B"
            if (correct.Length > 1 && ")..:".Contains(correct[1]))
                correct = correct[..1];
            if (optionList.All(o => o.Letter != correct))
                return null; // correct letter does not match any option - invalid question
        }

        return new Question(questionText, optionList, correct, note.ToString().Trim(), sourceFile, topic, group);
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
