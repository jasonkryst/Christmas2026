using Microsoft.EntityFrameworkCore;
using NorthPole.Api.Security;
using NorthPole.Core.Games;
using NorthPole.Core.Players;
using NorthPole.Core.Rooms;
using NorthPole.Data;

namespace NorthPole.Api.Endpoints;

public static class PublicEndpoints
{
    public sealed record CreateRoomRequest(string? Pin);

    public static void MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        api.MapGet("/config", (RoomManager rooms, HostPinService pin) => Results.Ok(new
        {
            hostPinRequired = pin.IsRequired,
            maxPlayers = Room.MaxPlayers,
            maxNameLength = Room.MaxNameLength,
            avatars = Avatars.All,
            games = rooms.Catalog.All,
        }));

        // Facts for the TV's North Pole News ticker (admin-editable, falls back to the built-in set).
        api.MapGet("/ticker-facts", (NorthPole.Api.Persistence.ContentCache cache) =>
        {
            var items = cache.GetItems(GameCatalog.TickerFacts.Id);
            if (items.Count == 0) items = NorthPole.Core.Content.SeedContent.For(GameCatalog.TickerFacts.Id);
            return Results.Ok(items.Select(i => i.Prompt).OrderBy(_ => Random.Shared.Next()).Take(40));
        }).RequireRateLimiting("lookup");

        api.MapPost("/rooms", (CreateRoomRequest req, RoomManager rooms, HostPinService pin) =>
        {
            if (!pin.Check(req.Pin)) return Results.Json(new { error = "That's not the right host PIN." }, statusCode: 403);
            var room = rooms.Create();
            return Results.Ok(new { code = room.Code, hostToken = room.HostToken });
        }).RequireRateLimiting("strict");

        api.MapGet("/rooms/{code}", (string code, RoomManager rooms) =>
        {
            var room = rooms.Find(code);
            if (room is null) return Results.NotFound(new { error = "No party with that code. Check the TV!" });
            var players = room.Players;
            return Results.Ok(new
            {
                code = room.Code,
                stage = room.Stage.ToString().ToLowerInvariant(),
                playerCount = players.Count,
                maxPlayers = Room.MaxPlayers,
                full = players.Count >= Room.MaxPlayers,
                takenAvatars = room.TakenAvatars(),
            });
        }).RequireRateLimiting("lookup");

        // Public "Hall of Fame": recent finished games and best single-game scores. Names only.
        api.MapGet("/hall-of-fame", async (AppDbContext db, CancellationToken ct) =>
        {
            var recent = await db.Games.AsNoTracking()
                .Where(g => g.Status == "finished")
                .OrderByDescending(g => g.EndedAt)
                .Take(12)
                .Select(g => new
                {
                    id = g.Id,
                    roomCode = g.RoomCode,
                    endedAt = g.EndedAt,
                    playlist = g.Playlist,
                    players = g.Players.OrderBy(p => p.Rank).ThenByDescending(p => p.Score).Select(p => new { p.Name, p.Avatar, p.Score, p.Rank }),
                })
                .ToListAsync(ct);
            var best = await db.GamePlayers.AsNoTracking()
                .Join(db.Games.Where(g => g.Status == "finished"), p => p.GameId, g => g.Id, (p, g) => new { p.Name, p.Avatar, p.Score, g.EndedAt })
                .OrderByDescending(x => x.Score)
                .Take(10)
                .ToListAsync(ct);
            var champions = await db.GamePlayers.AsNoTracking()
                .Where(p => p.Rank == 1)
                .GroupBy(p => p.Name)
                .Select(g => new { name = g.Key, wins = g.Count() })
                .OrderByDescending(x => x.wins)
                .Take(10)
                .ToListAsync(ct);
            return Results.Ok(new { recent, best, champions });
        });
    }
}
