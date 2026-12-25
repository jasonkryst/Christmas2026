using System.Globalization;
using System.Text;

namespace NorthPole.Core.Text;

/// <summary>Forgiving text comparison for typed answers (kids misspell; phones autocorrect).</summary>
public static class AnswerMatcher
{
    private static readonly string[] Articles = ["the ", "a ", "an "];

    /// <summary>Lowercase, strip accents/punctuation, collapse spaces, drop a leading article and a trailing plural "s".</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        var lastSpace = false;
        foreach (var c in decomposed)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(c);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) { sb.Append(c); lastSpace = false; }
            else if (c == '&') { sb.Append(" and "); lastSpace = false; }
            else if (!lastSpace && sb.Length > 0) { sb.Append(' '); lastSpace = true; }
        }
        var s = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), " +", " ").Trim();
        foreach (var a in Articles)
            if (s.StartsWith(a, StringComparison.Ordinal) && s.Length > a.Length) { s = s[a.Length..]; break; }
        if (s.Length > 3 && s.EndsWith('s') && !s.EndsWith("ss", StringComparison.Ordinal)) s = s[..^1];
        return s;
    }

    /// <summary>True when the guess matches any accepted answer, allowing small typos (scaled to length).</summary>
    public static bool IsMatch(string? guess, IEnumerable<string?> accepted)
    {
        var g = Normalize(guess);
        if (g.Length == 0) return false;
        foreach (var a in accepted)
        {
            var n = Normalize(a);
            if (n.Length == 0) continue;
            if (g == n) return true;
            if (Distance(g, n) <= AllowedTypos(n.Length)) return true;
            // "rudolph the red nosed reindeer" vs "rudolph": accept when the key word is fully contained and long enough
            if (n.Length >= 5 && (" " + g + " ").Contains(" " + n + " ", StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>Close but not quite: used to say "So close!" without accepting.</summary>
    public static bool IsClose(string? guess, IEnumerable<string?> accepted)
    {
        var g = Normalize(guess);
        if (g.Length < 3) return false;
        return accepted.Select(Normalize).Where(n => n.Length > 0)
            .Any(n => Distance(g, n) <= AllowedTypos(n.Length) + 2 || (g.Length >= 4 && n.Contains(g, StringComparison.Ordinal)));
    }

    public static bool AreSimilar(string a, string b)
    {
        var x = Normalize(a); var y = Normalize(b);
        if (x.Length == 0 || y.Length == 0) return false;
        return x == y || Distance(x, y) <= AllowedTypos(Math.Max(x.Length, y.Length));
    }

    private static int AllowedTypos(int length) => length switch { <= 3 => 0, <= 6 => 1, <= 12 => 2, _ => 3 };

    /// <summary>Levenshtein distance.</summary>
    public static int Distance(string a, string b)
    {
        if (a.Length == 0) return b.Length;
        if (b.Length == 0) return a.Length;
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + cost);
            }
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }
}
