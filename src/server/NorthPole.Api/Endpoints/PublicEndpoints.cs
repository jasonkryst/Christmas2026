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

    /// <summary>The running version: the release number, or 1.2.3-ci.N+sha for CI builds (build metadata trimmed to a short sha).</summary>
    public static readonly string AppVersion = ReadVersion();

    private static string ReadVersion()
    {
        var v = typeof(PublicEndpoints).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "0.0.0";
        var plus = v.IndexOf('+');
        return plus >= 0 && v.Length > plus + 8 ? v[..(plus + 8)] : v;
    }

    public static void MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok", version = AppVersion }));

        // Google Analytics measurement ID (from the GA_MEASUREMENT_ID env var), or null when it's off.
        api.MapGet("/analytics", (Microsoft.Extensions.Options.IOptions<NorthPole.Api.Startup.AnalyticsOptions> o) =>
            Results.Ok(new { googleMeasurementId = o.Value.ValidMeasurementId }));

        api.MapGet("/config", (RoomManager rooms, HostPinService pin, NorthPole.Api.Persistence.EditionService editions) =>
        {
            // Today's edition, for the home page's look and words (each party then has its own).
            var edition = editions.Decide().Edition;
            return Results.Ok(new
            {
                hostPinRequired = pin.IsRequired,
                version = AppVersion,
                maxPlayers = Room.MaxPlayers,
                maxNameLength = Room.MaxNameLength,
                avatars = edition.Avatars,
                games = rooms.Catalog.All.Select(edition.Skin),
                edition = edition.ClientView(),
            });
        });

        // An edition's words, avatars and quick notes (phones and the TV fetch their party's edition once).
        api.MapGet("/editions/{id}", (string id, HttpContext http) =>
        {
            if (NorthPole.Core.Editions.EditionCatalog.Shared.Find(id) is not { } e) return Results.NotFound();
            http.Response.Headers.CacheControl = "public, max-age=300";
            return Results.Ok(e.ClientView());
        }).RequireRateLimiting("lookup");

        // How often each game has been played here, for the host's "most popular" sort. Counts only.
        api.MapGet("/game-popularity", async (NorthPole.Api.Persistence.GamePopularity popularity, CancellationToken ct) =>
            Results.Ok(await popularity.GetAsync(ct))).RequireRateLimiting("lookup");

        // Facts for the TV's news ticker (admin-editable, falls back to the built-in set), for the party's edition.
        api.MapGet("/ticker-facts", (string? edition, NorthPole.Api.Persistence.ContentCache cache) =>
        {
            var ed = NorthPole.Core.Editions.EditionCatalog.Shared.Get(edition).Id;
            var items = cache.GetItems(GameCatalog.TickerFacts.Id).Where(i => i.In(ed)).ToList();
            if (items.Count == 0) items = NorthPole.Core.Content.SeedContent.For(GameCatalog.TickerFacts.Id).Where(i => i.In(ed)).ToList();
            return Results.Ok(items.Select(i => i.Prompt).OrderBy(_ => Random.Shared.Next()).Take(40));
        }).RequireRateLimiting("lookup");

        // "On the scene" interviews for the ticker: quote, who said it, and where they're from.
        api.MapGet("/ticker-interviews", (string? edition, NorthPole.Api.Persistence.ContentCache cache) =>
        {
            var ed = NorthPole.Core.Editions.EditionCatalog.Shared.Get(edition).Id;
            var items = cache.GetItems(GameCatalog.TickerInterviews.Id).Where(i => i.In(ed)).ToList();
            if (items.Count == 0) items = NorthPole.Core.Content.SeedContent.For(GameCatalog.TickerInterviews.Id).Where(i => i.In(ed)).ToList();
            return Results.Ok(items
                .Where(i => !string.IsNullOrWhiteSpace(i.Answer))
                .Select(i => new { quote = i.Prompt, who = i.Answer, from = i.Note })
                .OrderBy(_ => Random.Shared.Next()).Take(40));
        }).RequireRateLimiting("lookup");

        api.MapPost("/rooms", (CreateRoomRequest req, RoomManager rooms, HostPinService pin, NorthPole.Api.Persistence.EditionService editions) =>
        {
            if (!pin.Check(req.Pin)) return Results.Json(new { error = "That's not the right host PIN." }, statusCode: 403);
            var room = editions.CreateRoom(rooms);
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
                edition = room.Edition.ClientView(),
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
            // Legends: the same phone across parties (players who opted into a device profile).
            var profiled = await db.GamePlayers.AsNoTracking()
                .Where(p => p.ProfileId != null)
                .Join(db.Games.Where(g => g.Status == "finished"), p => p.GameId, g => g.Id, (p, g) => new { p.ProfileId, p.Name, p.Avatar, p.Score, p.Rank, g.EndedAt })
                .ToListAsync(ct);
            var legends = profiled
                .GroupBy(x => x.ProfileId)
                .Select(g =>
                {
                    var latest = g.OrderByDescending(x => x.EndedAt).First();
                    return new { name = latest.Name, avatar = latest.Avatar, parties = g.Count(), wins = g.Count(x => x.Rank == 1), points = g.Sum(x => x.Score) };
                })
                .Where(x => x.parties >= 1)
                .OrderByDescending(x => x.wins).ThenByDescending(x => x.points)
                .Take(10)
                .ToList();
            return Results.Ok(new { recent, best, champions, legends });
        });

        // One phone's record across every finished party. The id is a random value only that phone knows.
        api.MapGet("/stats/profile/{profileId:guid}", async (Guid profileId, AppDbContext db, GameCatalog catalog, CancellationToken ct) =>
        {
            var rows = await db.GamePlayers.AsNoTracking()
                .Where(p => p.ProfileId == profileId)
                .Join(db.Games.Where(g => g.Status == "finished"), p => p.GameId, g => g.Id, (p, g) => new { p.GameId, p.PlayerId, p.Score, p.Rank, g.EndedAt })
                .ToListAsync(ct);
            if (rows.Count == 0) return Results.Ok(new { parties = 0 });
            var seats = rows.Select(r => r.PlayerId).ToList();
            var byGame = await db.ScoreEvents.AsNoTracking()
                .Where(e => seats.Contains(e.PlayerId))
                .GroupBy(e => e.GameType)
                .Select(g => new { gameType = g.Key, points = g.Sum(e => e.Points), plays = g.Select(e => e.GameId).Distinct().Count() })
                .ToListAsync(ct);
            var best = byGame.Where(g => g.plays > 0 && catalog.Contains(g.gameType)).OrderByDescending(g => (double)g.points / g.plays).FirstOrDefault();
            return Results.Ok(new
            {
                parties = rows.Count,
                wins = rows.Count(r => r.Rank == 1),
                podiums = rows.Count(r => r.Rank is >= 1 and <= 3),
                points = rows.Sum(r => r.Score),
                bestScore = rows.Max(r => r.Score),
                bestGame = best is null ? null : new { id = best.gameType, name = catalog.Info(best.gameType).Name, icon = catalog.Info(best.gameType).Icon, average = (int)Math.Round((double)best.points / best.plays) },
            });
        }).RequireRateLimiting("lookup");
    }
}
