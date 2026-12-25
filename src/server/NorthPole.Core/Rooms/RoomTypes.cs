using NorthPole.Core.Players;

namespace NorthPole.Core.Rooms;

public enum RoomStage { Lobby, RoundIntro, Playing, RoundResults, Finished }

public enum Pace { Normal, Relaxed }

public sealed record JoinResult(bool Ok, string? Error, Player? Player)
{
    public static JoinResult Fail(string error) => new(false, error, null);
}

public sealed record RoomEvent(string Name, object? Payload);

/// <summary>What gets pushed to clients after a change: one view for the TV, one per player.</summary>
public sealed record RoomSnapshot(
    long Version,
    object? HostView,
    IReadOnlyDictionary<Guid, object> PlayerViews,
    IReadOnlyList<RoomEvent> HostEvents);

/// <summary>Hook for persistence/analytics. Called under the room lock: implementations must not block.</summary>
public interface IRoomObserver
{
    void GameStarted(Room room, IReadOnlyList<Player> players, IReadOnlyList<string> playlist) { }
    void PlayerJoined(Room room, Player player) { }
    void ProfileLinked(Room room, Player player) { }
    void RoundStarted(Room room, int roundIndex, string gameId) { }
    void PointsAwarded(Room room, int roundIndex, string gameId, Player player, int points, string reason) { }
    void RoundEnded(Room room, int roundIndex, string gameId) { }
    void GameEnded(Room room, IReadOnlyList<Player> ranking) { }
}

public sealed class NullRoomObserver : IRoomObserver
{
    public static readonly NullRoomObserver Instance = new();
}
