using System.Globalization;

namespace NorthPole.Core.Editions;

/// <summary>Who may switch edition in a party's lobby.</summary>
public enum HostChoice
{
    /// <summary>Any enabled edition (the calendar's pick is still the default).</summary>
    Any,
    /// <summary>Only editions in season today (handover days between holidays).</summary>
    InSeason,
    Off,
}

/// <summary>Admin settings for choosing editions. Stored as JSON; every field is optional.</summary>
public sealed record EditionSettings
{
    /// <summary>Editions switched off (missing = on).</summary>
    public Dictionary<string, bool> Enabled { get; init; } = [];
    /// <summary>Admin changes to an edition's calendar window.</summary>
    public Dictionary<string, EditionCalendar> Calendars { get; init; } = [];
    /// <summary>Admin changes to an edition's default games, in order.</summary>
    public Dictionary<string, List<string>> Games { get; init; } = [];
    /// <summary>Used on dates outside every window. Default: Party Night.</summary>
    public string? Fallback { get; init; }
    /// <summary>Forces one edition for every new party (testing, themed weekends) until <see cref="ForcedUntil"/>.</summary>
    public string? Forced { get; init; }
    public DateTimeOffset? ForcedUntil { get; init; }
    public HostChoice HostChoice { get; init; } = HostChoice.Any;

    public static readonly EditionSettings Default = new();
}

/// <summary>An edition whose window contains the date, with how close its holiday is.</summary>
public sealed record EditionCandidate(Edition Edition, DateOnly Anchor, DateOnly Start, DateOnly End, int DaysFromAnchor, double Score);

/// <summary>Which edition a new party gets, why, and what else the host may pick.</summary>
public sealed record EditionDecision(Edition Edition, string Source, string Reason, IReadOnlyList<EditionCandidate> InSeason);

/// <summary>
/// Picks the edition for a new party. The most specific rule wins:
/// the SEASON env pin, then an admin-forced edition, then the calendar, then the fallback.
/// (A host's lobby pick comes after this, in the room.)
/// <para>
/// Calendar windows may overlap: those are handover days. The nearest holiday wins, and one that
/// has already passed counts double, so it fades quickly; ties go to the upcoming holiday.
/// </para>
/// </summary>
public sealed class EditionResolver(EditionCatalog catalog)
{
    public EditionCatalog Catalog => catalog;

    public bool IsEnabled(EditionSettings s, Edition e) => !s.Enabled.TryGetValue(e.Id, out var on) || on;

    public IEnumerable<Edition> Enabled(EditionSettings s) => catalog.All.Where(e => IsEnabled(s, e));

    public EditionCalendar? CalendarOf(EditionSettings s, Edition e) =>
        s.Calendars.TryGetValue(e.Id, out var c) ? c : e.Calendar;

    public IReadOnlyList<string> GamesOf(EditionSettings s, Edition e) =>
        s.Games.TryGetValue(e.Id, out var g) && g.Count > 0 ? g : e.Games;

    public Edition FallbackOf(EditionSettings s)
    {
        var f = catalog.Find(s.Fallback ?? EditionCatalog.PartyNight);
        return f is not null && IsEnabled(s, f) ? f : Enabled(s).FirstOrDefault(e => CalendarOf(s, e) is null) ?? catalog.Default;
    }

    public EditionDecision Resolve(EditionSettings s, DateOnly date, DateTimeOffset now, string? envPin = null)
    {
        var inSeason = InSeason(s, date);
        if (catalog.Find(envPin) is { } pinned)
            return new(pinned, "env", $"Pinned to {pinned.Label} by the SEASON environment variable.", inSeason);

        if (catalog.Find(s.Forced) is { } forced && IsEnabled(s, forced) && (s.ForcedUntil is null || s.ForcedUntil > now))
        {
            var until = s.ForcedUntil is { } u ? $" until {u.ToString("MMM d, h:mm tt", CultureInfo.InvariantCulture)}" : "";
            return new(forced, "forced", $"Forced to {forced.Label} by an admin{until}.", inSeason);
        }

        if (inSeason.Count > 0)
        {
            var best = inSeason[0];
            var reason = $"Calendar: {best.Edition.Label} season ({Day(best.Start)} – {Day(best.End)}). {Distance(best)}.";
            if (inSeason.Count > 1)
                reason += " Overlaps " + string.Join(", ", inSeason.Skip(1).Select(c => $"{c.Edition.Label} ({Distance(c)})")) + "; the nearest holiday wins.";
            return new(best.Edition, "calendar", reason, inSeason);
        }

        var fallback = FallbackOf(s);
        return new(fallback, "fallback", $"No holiday season on {Day(date)}, so the fallback: {fallback.Label}.", inSeason);
    }

    /// <summary>Enabled editions whose window contains the date, best first.</summary>
    public IReadOnlyList<EditionCandidate> InSeason(EditionSettings s, DateOnly date)
    {
        var list = new List<EditionCandidate>();
        foreach (var e in Enabled(s))
        {
            if (CalendarOf(s, e) is not { } cal) continue;
            if (!DateRule.TryParse(cal.Start, out var start, out _) || !DateRule.TryParse(cal.End, out var end, out _) || !DateRule.TryParse(cal.Anchor, out var anchor, out _)) continue;
            foreach (var y in new[] { date.Year - 1, date.Year })
            {
                var from = start.In(y);
                var to = end.In(y);
                if (to < from) to = end.In(y + 1);
                if (date < from || date > to) continue;
                var a = new[] { anchor.In(y), anchor.In(y + 1), anchor.In(y - 1) }.FirstOrDefault(d => d >= from && d <= to, anchor.In(y));
                var days = a.DayNumber - date.DayNumber;
                list.Add(new EditionCandidate(e, a, from, to, days, days >= 0 ? days : -2.0 * days));
                break;
            }
        }
        return list.OrderBy(c => c.Score).ThenBy(c => c.DaysFromAnchor >= 0 ? 0 : 1).ThenBy(c => c.Edition.Label).ToList();
    }

    /// <summary>What the host may switch to in the lobby (always includes the current pick when anything is offered).</summary>
    public IReadOnlyList<Edition> HostOptions(EditionSettings s, EditionDecision d) => d.Source == "env" || s.HostChoice == HostChoice.Off
        ? []
        : s.HostChoice == HostChoice.InSeason
            ? d.InSeason.Select(c => c.Edition).Prepend(d.Edition).Distinct().ToList()
            : Enabled(s).ToList();

    /// <summary>The next date the calendar pick changes, within a year (for the admin status line).</summary>
    public (DateOnly Date, Edition Edition)? NextChange(EditionSettings s, DateOnly from, DateTimeOffset now)
    {
        var current = Resolve(s with { Forced = null }, from, now).Edition;
        for (var d = from.AddDays(1); d <= from.AddDays(370); d = d.AddDays(1))
        {
            var e = Resolve(s with { Forced = null }, d, now).Edition;
            if (e.Id != current.Id) return (d, e);
        }
        return null;
    }

    private static string Day(DateOnly d) => d.ToString("MMM d", CultureInfo.InvariantCulture);

    private static string Distance(EditionCandidate c) => c.DaysFromAnchor switch
    {
        0 => $"{c.Edition.Label} is today",
        1 => $"{c.Edition.Label} is tomorrow",
        -1 => $"{c.Edition.Label} was yesterday",
        > 0 => $"{c.Edition.Label} is {c.DaysFromAnchor} days away",
        _ => $"{c.Edition.Label} was {-c.DaysFromAnchor} days ago",
    };
}
