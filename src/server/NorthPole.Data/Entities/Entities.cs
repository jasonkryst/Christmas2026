namespace NorthPole.Data.Entities;

/// <summary>Someone who can log into /admin.</summary>
public sealed class AdminUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Stored lower-case; unique.</summary>
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAt { get; set; }
}

/// <summary>Key/value settings editable at runtime (e.g. the host PIN hash).</summary>
public sealed class AppSetting
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>A question / prompt for one game type. See NorthPole.Core.Content.ContentItem for field meanings.</summary>
public sealed class ContentEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string GameType { get; set; }
    public required string Prompt { get; set; }
    public string? Answer { get; set; }
    public List<string> Alternates { get; set; } = [];
    public string? Note { get; set; }
    public List<string> Tags { get; set; } = [];
    /// <summary>Editions that may use this item ("christmas", "party-night"…). Empty = every edition.</summary>
    public List<string> Editions { get; set; } = [];
    public bool Enabled { get; set; } = true;
    /// <summary>"seed" or "admin".</summary>
    public string Source { get; set; } = "admin";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>One play-through of a party (a room can host several via "play again").</summary>
public sealed class GameRecord
{
    public Guid Id { get; set; }
    public required string RoomCode { get; set; }
    /// <summary>"playing", "finished" or "abandoned".</summary>
    public string Status { get; set; } = "playing";
    public List<string> Playlist { get; set; } = [];
    public string Pace { get; set; } = "normal";
    /// <summary>The party's edition (theme), e.g. "christmas".</summary>
    public string Edition { get; set; } = "christmas";
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedAt { get; set; }
    public List<GamePlayerRecord> Players { get; set; } = [];
    public List<GameRoundRecord> Rounds { get; set; } = [];
}

public sealed class GamePlayerRecord
{
    public long Id { get; set; }
    public Guid GameId { get; set; }
    public Guid PlayerId { get; set; }
    public required string Name { get; set; }
    public required string Avatar { get; set; }
    public int Score { get; set; }
    /// <summary>The phone's long-lived profile id (same person across parties), if it sent one.</summary>
    public Guid? ProfileId { get; set; }
    /// <summary>Final placing (1 = winner); null until the game ends.</summary>
    public int? Rank { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class GameRoundRecord
{
    public long Id { get; set; }
    public Guid GameId { get; set; }
    public int RoundIndex { get; set; }
    public required string GameType { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedAt { get; set; }
}

/// <summary>Every individual award of points, for history and future stats.</summary>
public sealed class ScoreEventRecord
{
    public long Id { get; set; }
    public Guid GameId { get; set; }
    public Guid PlayerId { get; set; }
    public int RoundIndex { get; set; }
    public required string GameType { get; set; }
    public int Points { get; set; }
    public required string Reason { get; set; }
    public DateTimeOffset At { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>A live room's saved state (JSON of NorthPole.Core.Rooms.RoomState), so parties survive restarts.</summary>
public sealed class RoomSnapshotRecord
{
    public required string Code { get; set; }
    public required string State { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
