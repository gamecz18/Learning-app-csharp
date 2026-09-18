using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LearningApp.Models;

namespace LearningApp.Services;

public enum AnswerVerdict
{
    Wrong,
    /// <summary>Exact match (after normalisation: case, diacritics, punctuation, whitespace).</summary>
    Correct,
    /// <summary>Accepted with tolerance: small typo or the correct answer contained in a longer answer.</summary>
    Fuzzy,
}

/// <summary>Compares typed answers of open questions with the accepted answers.</summary>
public static partial class AnswerChecker
{
    [GeneratedRegex(@"[\p{P}\p{S}]")]
    private static partial Regex PunctuationRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    public static AnswerVerdict Check(Question question, string answer)
    {
        var given = Normalize(answer);
        if (given.Length == 0)
            return AnswerVerdict.Wrong;

        var accepted = question.AcceptedAnswers.Select(Normalize).Where(a => a.Length > 0).ToList();

        if (accepted.Any(a => a == given))
            return AnswerVerdict.Correct;

        foreach (var a in accepted)
        {
            // Whole-word containment: "16 preskoku" contains "16".
            if (a.Length >= 2 && Regex.IsMatch(given, $@"(^|\s){Regex.Escape(a)}(\s|$)"))
                return AnswerVerdict.Fuzzy;

            // Small typos, but never for short or numeric answers (993 vs 995 must stay wrong).
            if (a.Length >= 6 && !IsNumeric(a) && !IsNumeric(given))
            {
                var tolerance = a.Length <= 10 ? 1 : 2;
                if (Levenshtein(a, given) <= tolerance)
                    return AnswerVerdict.Fuzzy;
            }
        }
        return AnswerVerdict.Wrong;
    }

    /// <summary>Lower-case, strip diacritics, drop punctuation, collapse whitespace.</summary>
    public static string Normalize(string s)
    {
        var decomposed = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        var text = sb.ToString().Normalize(NormalizationForm.FormC);
        text = PunctuationRegex().Replace(text, " ");
        text = WhitespaceRegex().Replace(text, " ").Trim();
        return text;
    }

    private static bool IsNumeric(string s) => s.All(c => char.IsDigit(c) || c == ' ');

    public static int Levenshtein(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;

        var prev = new int[b.Length + 1];
        var curr = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;

        for (var i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                curr[j] = Math.Min(Math.Min(curr[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, curr) = (curr, prev);
        }
        return prev[b.Length];
    }
}
