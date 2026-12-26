namespace NorthPole.Core.Rooms;

/// <summary>
/// A room's durable state, saved so a party survives a server restart. A round that was
/// mid-game is saved as its intro with the scores from before it started, so on restore
/// that game simply starts over and nobody is double-counted.
/// </summary>
public sealed record RoomState
{
    public required string Code { get; init; }
    public required string HostToken { get; init; }
    public required Guid GameId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required RoomStage Stage { get; init; }
    public required Pace Pace { get; init; }
    public required bool DoubleFinale { get; init; }
    /// <summary>Mystery gifts, side bets and secret missions. Older saves lack it: default on.</summary>
    public bool Surprises { get; init; } = true;
    /// <summary>The party's edition. Saves from before editions existed are Christmas.</summary>
    public string Edition { get; init; } = Editions.EditionCatalog.Christmas;
    /// <summary>Whether the edition is fixed (the first game has started).</summary>
    public bool EditionLocked { get; init; }
    public required List<string> Playlist { get; init; }
    public required int RoundIndex { get; init; }
    public required int JoinCounter { get; init; }
    public required List<PlayerState> Players { get; init; }
    public List<NewsState> News { get; init; } = [];
    public long NewsSeq { get; init; }
    public List<TallyState> Tally { get; init; } = [];
    public List<Guid> UsedContent { get; init; } = [];
}

public sealed record PlayerState(Guid Id, string Token, string Name, string Avatar, int JoinOrder, int Score, DateTimeOffset JoinedAt, Guid? ProfileId = null);

public sealed record NewsState(long Id, string Kind, string Text, string? Avatar);

public sealed record TallyState(Guid PlayerId, string Reason, int Count, int Points);
