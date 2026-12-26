using System.Text.Json;
using NorthPole.Core.Games;

namespace NorthPole.Core.Editions;

/// <summary>All editions, loaded from the JSON files embedded in this assembly.</summary>
public sealed class EditionCatalog
{
    public const string Christmas = "christmas";
    public const string PartyNight = "party-night";

    private readonly Dictionary<string, Edition> _byId;

    public EditionCatalog(IEnumerable<Edition> editions)
    {
        All = editions.ToList();
        _byId = All.ToDictionary(e => e.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Edition> All { get; }

    /// <summary>The edition used when nothing else applies, and for rooms saved before editions existed.</summary>
    public Edition Default => _byId[Christmas];

    public Edition? Find(string? id) => id is not null && _byId.TryGetValue(id, out var e) ? e : null;

    public Edition Get(string? id) => Find(id) ?? Default;

    private static readonly Lazy<EditionCatalog> Builtin = new(Load);

    /// <summary>The built-in editions (Editions/Data/*.json).</summary>
    public static EditionCatalog Load() => LoadFrom(typeof(EditionCatalog).Assembly
        .GetManifestResourceNames().Where(n => n.StartsWith("edition.", StringComparison.Ordinal))
        .Select(n => { using var s = typeof(EditionCatalog).Assembly.GetManifestResourceStream(n)!; return JsonSerializer.Deserialize<EditionFile>(s, Options)!; }));

    public static EditionCatalog Shared => Builtin.Value;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static EditionCatalog LoadFrom(IEnumerable<EditionFile> files) => new(files.Select(f => new Edition
    {
        Id = f.Id,
        Name = f.Name,
        Label = f.Label,
        Emoji = f.Emoji,
        Calendar = f.Calendar,
        Avatars = f.Avatars,
        Games = f.Games,
        Skins = f.Skins ?? [],
        Words = f.Words,
        Awards = f.Awards,
        Missions = f.Missions,
        QuickNotes = f.QuickNotes,
        Reactions = f.Reactions,
    }).OrderBy(e => e.Id == Christmas ? 0 : 1).ThenBy(e => e.Label));

    /// <summary>Problems with an edition file: missing words, unknown games, too few avatars. Empty when it's fine.</summary>
    public IReadOnlyList<string> Validate(GameCatalog games)
    {
        var problems = new List<string>();
        var reference = Default;
        foreach (var e in All)
        {
            foreach (var key in reference.Words.Keys.Where(k => !e.Words.ContainsKey(k))) problems.Add($"{e.Id}: missing word '{key}'");
            foreach (var key in reference.Awards.Keys.Where(k => !e.Awards.ContainsKey(k))) problems.Add($"{e.Id}: missing award '{key}'");
            foreach (var g in e.Games.Concat(e.Skins.Keys).Where(g => !games.Contains(g))) problems.Add($"{e.Id}: unknown game '{g}'");
            if (e.Avatars.Count < 10) problems.Add($"{e.Id}: needs at least 10 avatars (one per player)");
            if (e.Avatars.Distinct().Count() != e.Avatars.Count) problems.Add($"{e.Id}: duplicate avatars");
            if (e.Missions.Count == 0) problems.Add($"{e.Id}: no missions");
            if (e.Reactions.Count is < 4 or > 10 || e.Reactions.Distinct().Count() != e.Reactions.Count) problems.Add($"{e.Id}: needs 4–10 distinct reactions");
            if (e.Calendar is { } c)
                foreach (var r in new[] { c.Anchor, c.Start, c.End })
                    if (!DateRule.TryParse(r, out _, out var err)) problems.Add($"{e.Id}: {err}");
        }
        return problems;
    }

    private sealed record EditionFile(
        string Id, string Name, string Label, string Emoji, EditionCalendar? Calendar,
        string[] Avatars, string[] Games, Dictionary<string, GameSkin>? Skins,
        Dictionary<string, string> Words, Dictionary<string, AwardText> Awards,
        string[] Missions, string[] QuickNotes, string[] Reactions);
}
