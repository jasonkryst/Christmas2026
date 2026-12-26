using System.Globalization;
using System.Text.RegularExpressions;

namespace NorthPole.Core.Editions;

/// <summary>
/// A date that moves (or not) from year to year, written as a short rule:
/// <list type="bullet">
/// <item><c>12-25</c>: the same month and day every year.</item>
/// <item><c>easter</c>: Western (Gregorian) Easter Sunday.</item>
/// <item><c>nov-thu-4</c>: the 4th Thursday of November (<c>-last</c> for the last one).</item>
/// <item>Any of those plus or minus days: <c>easter-21d</c>, <c>nov-thu-4+1d</c>.</item>
/// </list>
/// </summary>
public sealed partial class DateRule
{
    private static readonly string[] Months = ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];
    private static readonly string[] Days = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];

    private enum Kind { Fixed, Easter, NthWeekday }

    private readonly Kind _kind;
    private readonly int _month, _day, _weekday, _nth, _offset;

    public string Text { get; }

    private DateRule(string text, Kind kind, int month, int day, int weekday, int nth, int offset)
    {
        Text = text; _kind = kind; _month = month; _day = day; _weekday = weekday; _nth = nth; _offset = offset;
    }

    [GeneratedRegex(@"^(?<base>[a-z0-9-]+?)(?:(?<sign>[+-])(?<n>\d{1,3})d)?$")]
    private static partial Regex Shape();

    [GeneratedRegex(@"^(?<m>\d{1,2})-(?<d>\d{1,2})$")]
    private static partial Regex FixedShape();

    [GeneratedRegex(@"^(?<m>[a-z]{3})-(?<w>[a-z]{3})-(?<n>[1-5]|last)$")]
    private static partial Regex NthShape();

    public static bool TryParse(string? text, out DateRule rule, out string? error)
    {
        rule = null!;
        error = null;
        var t = (text ?? "").Trim().ToLowerInvariant();
        var m = Shape().Match(t);
        if (!m.Success) { error = $"'{text}' isn't a date rule. Try 12-25, easter-21d or nov-thu-4."; return false; }
        var offset = m.Groups["n"].Success ? int.Parse(m.Groups["n"].Value, CultureInfo.InvariantCulture) * (m.Groups["sign"].Value == "-" ? -1 : 1) : 0;
        var b = m.Groups["base"].Value;
        if (b == "easter") { rule = new DateRule(t, Kind.Easter, 0, 0, 0, 0, offset); return true; }
        if (FixedShape().Match(b) is { Success: true } f)
        {
            var month = int.Parse(f.Groups["m"].Value, CultureInfo.InvariantCulture);
            var day = int.Parse(f.Groups["d"].Value, CultureInfo.InvariantCulture);
            if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(2024, month))
            { error = $"'{text}' isn't a real date."; return false; }
            rule = new DateRule(t, Kind.Fixed, month, day, 0, 0, offset);
            return true;
        }
        if (NthShape().Match(b) is { Success: true } n)
        {
            var month = Array.IndexOf(Months, n.Groups["m"].Value) + 1;
            var weekday = Array.IndexOf(Days, n.Groups["w"].Value);
            if (month == 0 || weekday < 0) { error = $"'{text}': use a month like nov and a day like thu."; return false; }
            var nth = n.Groups["n"].Value == "last" ? -1 : int.Parse(n.Groups["n"].Value, CultureInfo.InvariantCulture);
            rule = new DateRule(t, Kind.NthWeekday, month, 0, weekday, nth, offset);
            return true;
        }
        error = $"'{text}' isn't a date rule. Try 12-25, easter-21d or nov-thu-4.";
        return false;
    }

    public static DateRule Parse(string text) =>
        TryParse(text, out var r, out var e) ? r : throw new FormatException(e);

    /// <summary>The date this rule lands on in a given year (offsets can spill into the next or previous year).</summary>
    public DateOnly In(int year)
    {
        var d = _kind switch
        {
            // Feb 29 on a non-leap year falls back to Feb 28.
            Kind.Fixed => new DateOnly(year, _month, Math.Min(_day, DateTime.DaysInMonth(year, _month))),
            Kind.Easter => Easter(year),
            _ => NthWeekday(year, _month, (DayOfWeek)_weekday, _nth),
        };
        return d.AddDays(_offset);
    }

    public override string ToString() => Text;

    /// <summary>Gregorian Easter Sunday (Anonymous Gregorian algorithm / "Meeus").</summary>
    public static DateOnly Easter(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(y, month, day);
    }

    private static DateOnly NthWeekday(int year, int month, DayOfWeek weekday, int nth)
    {
        if (nth < 0)
        {
            var last = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
            return last.AddDays(-(((int)last.DayOfWeek - (int)weekday + 7) % 7));
        }
        var first = new DateOnly(year, month, 1);
        var d = first.AddDays(((int)weekday - (int)first.DayOfWeek + 7) % 7);
        return d.AddDays(7 * (nth - 1));
    }
}
