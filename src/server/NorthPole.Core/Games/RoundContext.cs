using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games;

/// <summary>
/// Everything a game module may touch. Modules never reach into the room directly,
/// which keeps them small and unit-testable.
/// </summary>
public sealed class RoundContext
{
    private readonly IClock _clock;
    private readonly Action<Player, int, string> _award;
    private readonly Action<string, object?> _hostEvent;
    private readonly Action _markDirty;
    private readonly Func<string, int, IReadOnlyList<ContentItem>> _drawContent;
    private readonly IReadOnlyDictionary<string, int> _settings;
    private readonly Func<string, string> _word;

    /// <summary>A word from the party's edition, e.g. "player" ("elf" at Christmas).</summary>
    public string Word(string key) => _word(key);

    public RoundContext(
        IReadOnlyList<Player> players,
        IClock clock,
        Random random,
        double timeScale,
        Action<Player, int, string> award,
        Action<string, object?> hostEvent,
        Action markDirty,
        Func<string, int, IReadOnlyList<ContentItem>> drawContent,
        IReadOnlyDictionary<string, int>? settings = null,
        Func<string, string>? word = null)
    {
        _word = word ?? (k => Editions.EditionCatalog.Shared.Default.Word(k));
        _settings = settings ?? new Dictionary<string, int>();
        Players = players;
        _clock = clock;
        Random = random;
        TimeScale = timeScale;
        _award = award;
        _hostEvent = hostEvent;
        _markDirty = markDirty;
        _drawContent = drawContent;
    }

    /// <summary>Players taking part in this round (late joiners spectate until the next round).</summary>
    public IReadOnlyList<Player> Players { get; }

    public IEnumerable<Player> ConnectedPlayers => Players.Where(p => p.Connected);

    public DateTimeOffset Now => _clock.Now;

    public Random Random { get; }

    /// <summary>Multiplier on timers ("Relaxed" pace = 1.5).</summary>
    public double TimeScale { get; }

    /// <summary>An admin-set value for this game's setting, if any (modules use GameModule.Setting).</summary>
    public int? SettingOverride(string key) => _settings.TryGetValue(key, out var v) ? v : null;

    public bool IsParticipant(Player p) => Players.Contains(p);

    public void Award(Player player, int points, string reason)
    {
        if (points != 0) _award(player, points, reason);
    }

    /// <summary>Ask the TV to play a sound cue (see client sound engine for names).</summary>
    public void Cue(string sound) => _hostEvent("cue", sound);

    /// <summary>Send an ephemeral event to the TV (e.g. drawing strokes) outside the snapshot.</summary>
    public void HostEvent(string name, object? payload) => _hostEvent(name, payload);

    public void MarkDirty() => _markDirty();

    /// <summary>Random content for this game, avoiding repeats within the room where possible.</summary>
    public IReadOnlyList<ContentItem> DrawContent(string gameType, int count) => _drawContent(gameType, count);
}
