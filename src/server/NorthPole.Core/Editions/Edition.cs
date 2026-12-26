using NorthPole.Core.Games;

namespace NorthPole.Core.Editions;

/// <summary>When an edition is "in season": a window around an anchor date (the holiday itself).</summary>
public sealed record EditionCalendar(string Anchor, string Start, string End);

/// <summary>An edition's own name, icon and how-to for a game it re-skins (any field left null keeps the game's own).</summary>
public sealed record GameSkin(string? Name, string? Icon, string? Tagline, IReadOnlyList<string>? HowTo);

public sealed record AwardText(string Icon, string Title, string Why);

/// <summary>
/// One themed version of the party (Christmas, Party Night…): its words, avatars, look, calendar
/// window and default games. Loaded from <c>Editions/Data/&lt;id&gt;.json</c>; adding an edition
/// means adding a file there (plus its art and styles in the client), not engine changes.
/// </summary>
public sealed class Edition
{
    public required string Id { get; init; }
    /// <summary>Full title, e.g. "North Pole Party Night".</summary>
    public required string Name { get; init; }
    /// <summary>Short label for pickers, e.g. "Christmas".</summary>
    public required string Label { get; init; }
    public required string Emoji { get; init; }
    /// <summary>Null for editions that are never picked by date (the year-round fallback).</summary>
    public EditionCalendar? Calendar { get; init; }
    public required IReadOnlyList<string> Avatars { get; init; }
    /// <summary>The games a new party starts with, in order. Hosts can still add any other game.</summary>
    public required IReadOnlyList<string> Games { get; init; }
    public IReadOnlyDictionary<string, GameSkin> Skins { get; init; } = new Dictionary<string, GameSkin>();
    /// <summary>Every word and phrase the engine and the client use. Each edition must define every key Christmas does.</summary>
    public required IReadOnlyDictionary<string, string> Words { get; init; }
    /// <summary>Party awards by id (see Room.AwardRules).</summary>
    public required IReadOnlyDictionary<string, AwardText> Awards { get; init; }
    /// <summary>Secret-mission dares.</summary>
    public required IReadOnlyList<string> Missions { get; init; }
    /// <summary>Quick-reply notes offered on phones.</summary>
    public required IReadOnlyList<string> QuickNotes { get; init; }
    /// <summary>Emoji players can float up the TV.</summary>
    public required IReadOnlyList<string> Reactions { get; init; }

    public string Word(string key) => Words.TryGetValue(key, out var w) ? w : key;

    /// <summary>A phrase with {placeholders} filled in, e.g. Say("news.join", ("name", "Bo")).</summary>
    public string Say(string key, params (string Key, object? Value)[] values)
    {
        var s = Word(key);
        foreach (var (k, v) in values) s = s.Replace("{" + k + "}", Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture));
        return s;
    }

    public bool IsAvatar(string? id) => id is not null && Avatars.Contains(id);

    /// <summary>A game's info as this edition presents it.</summary>
    public GameInfo Skin(GameInfo info)
    {
        if (!Skins.TryGetValue(info.Id, out var s)) return info;
        return info with { Name = s.Name ?? info.Name, Icon = s.Icon ?? info.Icon, Tagline = s.Tagline ?? info.Tagline, HowTo = s.HowTo ?? info.HowTo };
    }

    /// <summary>What phones and the TV need: theme id, words and avatars (no calendar or game logic).</summary>
    public object ClientView() => new
    {
        id = Id,
        name = Name,
        label = Label,
        emoji = Emoji,
        avatars = Avatars,
        words = Words,
        quickNotes = QuickNotes,
        reactions = Reactions,
    };
}
