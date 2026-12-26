using System.Collections.Concurrent;
using System.Security.Cryptography;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Editions;
using NorthPole.Core.Games;

namespace NorthPole.Core.Rooms;

/// <summary>Creates, finds and retires rooms.</summary>
public sealed class RoomManager(GameCatalog catalog, IClock clock, IContentSource content, IRoomObserver observer, IGameSettingsSource? settings = null)
{
    /// <summary>No I or O so codes can't be misread as 1 or 0.</summary>
    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    public const int CodeLength = 4;
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(8);

    // A handful of letter combos we'd rather not put on Grandma's TV.
    private static readonly HashSet<string> Blocked = new(StringComparer.Ordinal)
    {
        "POOP", "FART", "BUTT", "DAMN", "HELL", "CRAP", "SUCK", "DUMB", "UGLY", "FUKK", "SHAT", "TWAT", "DICK", "COCK", "PUSS", "SEXY", "NAZI", "KILL", "DEAD", "PISS"
    };

    private readonly ConcurrentDictionary<string, Room> _rooms = new(StringComparer.OrdinalIgnoreCase);

    public GameCatalog Catalog => catalog;

    public IEnumerable<Room> Rooms => _rooms.Values;

    public Room Create(Edition? edition = null)
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            var code = NewCode();
            if (Blocked.Contains(code)) continue;
            var room = new Room(code, catalog, clock, content, observer, settings: settings, edition: edition);
            if (_rooms.TryAdd(code, room)) return room;
        }
        throw new InvalidOperationException("Could not allocate a room code.");
    }

    /// <summary>Brings back a saved room after a restart. Returns null if the code is already in use.</summary>
    public Room? Restore(RoomState state)
    {
        var room = Room.Restore(state, catalog, clock, content, observer, settings);
        return _rooms.TryAdd(room.Code, room) ? room : null;
    }

    public Room? Find(string? code) =>
        code is not null && _rooms.TryGetValue(code.Trim().ToUpperInvariant(), out var room) ? room : null;

    /// <summary>Removes rooms nobody has touched in a long while. Returns removed codes.</summary>
    public IReadOnlyList<string> Sweep()
    {
        var cutoff = clock.Now - IdleTimeout;
        var stale = _rooms.Values.Where(r => r.LastActivity < cutoff && r.Players.All(p => !p.Connected)).Select(r => r.Code).ToList();
        foreach (var code in stale) _rooms.TryRemove(code, out _);
        return stale;
    }

    private static string NewCode() =>
        string.Create(CodeLength, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++) span[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        });
}
