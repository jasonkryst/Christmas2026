using System.Collections.Concurrent;

namespace NorthPole.Api.Realtime;

public enum ClientRole { Host, Player }

public sealed record ClientInfo(string RoomCode, ClientRole Role, Guid? PlayerId);

/// <summary>Who is behind each SignalR connection, and which connections belong to each player.</summary>
public sealed class ConnectionRegistry
{
    private readonly ConcurrentDictionary<string, ClientInfo> _byConnection = new();

    public void Set(string connectionId, ClientInfo info) => _byConnection[connectionId] = info;

    public ClientInfo? Get(string connectionId) => _byConnection.TryGetValue(connectionId, out var i) ? i : null;

    public ClientInfo? Remove(string connectionId) => _byConnection.TryRemove(connectionId, out var i) ? i : null;

    public IEnumerable<(string ConnectionId, ClientInfo Info)> InRoom(string roomCode) =>
        _byConnection.Where(kv => kv.Value.RoomCode == roomCode).Select(kv => (kv.Key, kv.Value));

    public bool PlayerHasOtherConnections(Guid playerId, string exceptConnection) =>
        _byConnection.Any(kv => kv.Key != exceptConnection && kv.Value.PlayerId == playerId);

    public int Count => _byConnection.Count;
}
