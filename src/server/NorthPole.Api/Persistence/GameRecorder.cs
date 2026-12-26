using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Players;
using NorthPole.Core.Rooms;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Persistence;

/// <summary>Turns room lifecycle events into game history rows.</summary>
public sealed class GameRecorder(DbWriteQueue queue) : IRoomObserver
{
    public void GameStarted(Room room, IReadOnlyList<Player> players, IReadOnlyList<string> playlist)
    {
        var record = new GameRecord
        {
            Id = room.GameId,
            RoomCode = room.Code,
            Playlist = playlist.ToList(),
            Pace = room.Pace.ToString().ToLowerInvariant(),
            Edition = room.Edition.Id,
            Players = players.Select(p => new GamePlayerRecord { GameId = room.GameId, PlayerId = p.Id, Name = p.Name, Avatar = p.Avatar, JoinedAt = p.JoinedAt, ProfileId = p.ProfileId }).ToList(),
        };
        queue.Enqueue(db => { db.Games.Add(record); return Task.CompletedTask; });
    }

    public void PlayerJoined(Room room, Player player)
    {
        if (room.Stage == RoomStage.Lobby) return; // recorded when the game starts
        var gameId = room.GameId;
        var rec = new GamePlayerRecord { GameId = gameId, PlayerId = player.Id, Name = player.Name, Avatar = player.Avatar, JoinedAt = player.JoinedAt, ProfileId = player.ProfileId };
        queue.Enqueue(async db =>
        {
            if (!await db.GamePlayers.AnyAsync(x => x.GameId == gameId && x.PlayerId == rec.PlayerId)) db.GamePlayers.Add(rec);
        });
    }

    public void ProfileLinked(Room room, Player player)
    {
        // The phone sends its profile just after joining; patch the history row if the game already started.
        if (room.Stage == RoomStage.Lobby) return;
        var (gameId, playerId, profileId) = (room.GameId, player.Id, player.ProfileId);
        queue.Enqueue(db => db.GamePlayers.Where(x => x.GameId == gameId && x.PlayerId == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ProfileId, profileId)));
    }

    public void RoundStarted(Room room, int roundIndex, string gameId)
    {
        var rec = new GameRoundRecord { GameId = room.GameId, RoundIndex = roundIndex, GameType = gameId };
        queue.Enqueue(db => { db.GameRounds.Add(rec); return Task.CompletedTask; });
    }

    public void PointsAwarded(Room room, int roundIndex, string gameId, Player player, int points, string reason)
    {
        var ev = new ScoreEventRecord { GameId = room.GameId, PlayerId = player.Id, RoundIndex = roundIndex, GameType = gameId, Points = points, Reason = reason };
        queue.Enqueue(db => { db.ScoreEvents.Add(ev); return Task.CompletedTask; });
    }

    public void RoundEnded(Room room, int roundIndex, string gameId)
    {
        var game = room.GameId;
        var scores = room.Players.Select(p => (p.Id, p.Score)).ToList();
        var now = DateTimeOffset.UtcNow;
        queue.Enqueue(async db =>
        {
            await db.GameRounds.Where(r => r.GameId == game && r.RoundIndex == roundIndex)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.EndedAt, now));
            await UpdateScores(db, game, scores, null);
        });
    }

    public void GameEnded(Room room, IReadOnlyList<Player> ranking)
    {
        var game = room.GameId;
        var scores = ranking.Select(p => (p.Id, p.Score)).ToList();
        var now = DateTimeOffset.UtcNow;
        queue.Enqueue(async db =>
        {
            await UpdateScores(db, game, scores, ranks: true);
            await db.Games.Where(g => g.Id == game)
                .ExecuteUpdateAsync(s => s.SetProperty(g => g.Status, "finished").SetProperty(g => g.EndedAt, now));
        });
    }

    private static async Task UpdateScores(Data.AppDbContext db, Guid game, List<(Guid Id, int Score)> scores, bool? ranks)
    {
        var rows = await db.GamePlayers.Where(p => p.GameId == game).ToListAsync();
        // Standard competition ranking: ties share a place.
        var ordered = scores.OrderByDescending(s => s.Score).ToList();
        foreach (var row in rows)
        {
            var s = scores.FirstOrDefault(x => x.Id == row.PlayerId);
            if (s.Id == Guid.Empty) continue;
            row.Score = s.Score;
            if (ranks == true) row.Rank = ordered.FindIndex(x => x.Score == s.Score) + 1;
        }
    }
}
