using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Rooms;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Persistence;

/// <summary>
/// Saves each room's durable state (see RoomState) when it changes, and brings rooms back after
/// a restart, so an update or crash mid-party doesn't lose players or scores.
/// </summary>
public sealed class RoomSaver(DbWriteQueue queue, ILogger<RoomSaver> log)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly ConcurrentDictionary<string, long> _saved = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Called by the ticker: queues a save if the room changed since the last one.</summary>
    public void SaveIfChanged(Room room)
    {
        var version = room.StateVersion;
        if (_saved.TryGetValue(room.Code, out var last) && last == version) return;
        _saved[room.Code] = version;
        var code = room.Code;
        var json = JsonSerializer.Serialize(room.ExportState(), Json);
        var now = DateTimeOffset.UtcNow;
        queue.Enqueue(async db =>
        {
            var row = await db.RoomSnapshots.FirstOrDefaultAsync(r => r.Code == code);
            if (row is null) db.RoomSnapshots.Add(new RoomSnapshotRecord { Code = code, State = json, UpdatedAt = now });
            else { row.State = json; row.UpdatedAt = now; }
        });
    }

    public void Forget(string code)
    {
        _saved.TryRemove(code, out _);
        queue.Enqueue(db => db.RoomSnapshots.Where(r => r.Code == code).ExecuteDeleteAsync());
    }

    /// <summary>
    /// At startup: restore recent rooms, drop stale ones, and tidy history for rounds that were cut
    /// off mid-game (they will be replayed). Returns the game ids that are still live.
    /// </summary>
    public async Task<HashSet<Guid>> RestoreAsync(AppDbContext db, RoomManager rooms)
    {
        var live = new HashSet<Guid>();
        var cutoff = DateTimeOffset.UtcNow - RoomManager.IdleTimeout;
        await db.RoomSnapshots.Where(r => r.UpdatedAt < cutoff).ExecuteDeleteAsync();
        foreach (var row in await db.RoomSnapshots.AsNoTracking().ToListAsync())
        {
            try
            {
                var state = JsonSerializer.Deserialize<RoomState>(row.State, Json);
                if (state is null || rooms.Restore(state) is not { } room) continue;
                _saved[room.Code] = room.StateVersion;
                if (state.Stage is RoomStage.Lobby) continue;
                live.Add(state.GameId);
                if (state.Stage is RoomStage.RoundIntro or RoomStage.Playing)
                {
                    // The round that was running will start again: forget its partial history.
                    await db.ScoreEvents.Where(e => e.GameId == state.GameId && e.RoundIndex >= state.RoundIndex).ExecuteDeleteAsync();
                    await db.GameRounds.Where(r => r.GameId == state.GameId && r.RoundIndex >= state.RoundIndex).ExecuteDeleteAsync();
                }
                log.LogInformation("Restored party {Room} ({Stage}, {Players} players)", room.Code, state.Stage, state.Players.Count);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Could not restore party {Room}", row.Code);
            }
        }
        return live;
    }
}
