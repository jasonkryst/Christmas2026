using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using NorthPole.Api.Persistence;
using NorthPole.Api.Security;
using NorthPole.Core.Editions;
using NorthPole.Core.Rooms;
using NorthPole.Data;
using NorthPole.Data.Entities;
using NorthPole.Data.Services;

namespace NorthPole.Api.Endpoints;

/// <summary>Everything under /api/admin. All routes except login require an admin cookie.</summary>
public static class AdminEndpoints
{
    public sealed record LoginRequest(string? Username, string? Password);
    public sealed record ContentRequest(string? GameType, string? Prompt, string? Answer, List<string>? Alternates, string? Note, List<string>? Tags, bool? Enabled, List<string>? Editions = null);
    public sealed record ImportRequest(string? GameType, List<ContentRequest>? Items, bool ReplaceExisting = false);
    public sealed record CreateAdminRequest(string? Username, string? Password);
    public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);
    public sealed record HostPinRequest(string? Pin);
    public sealed record GameSettingsRequest(Dictionary<string, int?>? Values);

    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var open = app.MapGroup("/api/admin");
        open.MapPost("/login", Login).RequireRateLimiting("strict");
        open.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        var admin = app.MapGroup("/api/admin").RequireAuthorization();
        admin.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new { username = user.Identity!.Name }));

        // ---- content
        admin.MapGet("/content", async (string? gameType, string? q, bool? enabled, string? edition, AppDbContext db, CancellationToken ct) =>
        {
            var query = db.Content.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(gameType)) query = query.Where(c => c.GameType == gameType);
            if (!string.IsNullOrWhiteSpace(edition)) query = query.Where(c => c.Editions.Count == 0 || c.Editions.Contains(edition));
            if (enabled is not null) query = query.Where(c => c.Enabled == enabled);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var like = $"%{q.Trim()}%";
                query = query.Where(c => EF.Functions.ILike(c.Prompt, like) || (c.Answer != null && EF.Functions.ILike(c.Answer, like)));
            }
            var items = await query.OrderBy(c => c.GameType).ThenByDescending(c => c.UpdatedAt).Take(1000).ToListAsync(ct);
            return Results.Ok(items);
        });

        admin.MapGet("/content/summary", async (AppDbContext db, RoomManager rooms, CancellationToken ct) =>
        {
            var rows = await db.Content.AsNoTracking().Select(c => new { c.GameType, c.Enabled, c.Editions }).ToListAsync(ct);
            return Results.Ok(rooms.Catalog.ContentTypes.Select(info =>
            {
                var mine = rows.Where(r => r.GameType == info.Id).ToList();
                return new
                {
                    game = info,
                    total = mine.Count,
                    enabled = mine.Count(r => r.Enabled),
                    // Enabled items each edition can use (items for every edition count everywhere).
                    byEdition = EditionCatalog.Shared.All.ToDictionary(e => e.Id, e => mine.Count(r => r.Enabled && (r.Editions.Count == 0 || r.Editions.Contains(e.Id)))),
                };
            }));
        });

        admin.MapPost("/content", async (ContentRequest req, AppDbContext db, ContentCache cache, RoomManager rooms, CancellationToken ct) =>
        {
            if (Validate(req, rooms, out var error) is not { } entry) return Results.BadRequest(new { error });
            db.Content.Add(entry);
            await db.SaveChangesAsync(ct);
            await cache.ReloadAsync(ct);
            return Results.Ok(entry);
        });

        admin.MapPut("/content/{id:guid}", async (Guid id, ContentRequest req, AppDbContext db, ContentCache cache, RoomManager rooms, CancellationToken ct) =>
        {
            var entry = await db.Content.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (entry is null) return Results.NotFound();
            if (Validate(req with { GameType = req.GameType ?? entry.GameType }, rooms, out var error) is not { } v) return Results.BadRequest(new { error });
            entry.GameType = v.GameType;
            entry.Prompt = v.Prompt;
            entry.Answer = v.Answer;
            entry.Alternates = v.Alternates;
            entry.Note = v.Note;
            entry.Tags = v.Tags;
            if (req.Editions is not null) entry.Editions = v.Editions;
            entry.Enabled = req.Enabled ?? entry.Enabled;
            entry.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await cache.ReloadAsync(ct);
            return Results.Ok(entry);
        });

        admin.MapDelete("/content/{id:guid}", async (Guid id, AppDbContext db, ContentCache cache, CancellationToken ct) =>
        {
            var n = await db.Content.Where(c => c.Id == id).ExecuteDeleteAsync(ct);
            await cache.ReloadAsync(ct);
            return n == 0 ? Results.NotFound() : Results.NoContent();
        });

        admin.MapGet("/content/export", async (string? gameType, AppDbContext db, CancellationToken ct) =>
        {
            var q = db.Content.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(gameType)) q = q.Where(c => c.GameType == gameType);
            var items = await q.OrderBy(c => c.GameType).ThenBy(c => c.CreatedAt)
                .Select(c => new ContentRequest(c.GameType, c.Prompt, c.Answer, c.Alternates, c.Note, c.Tags, c.Enabled, c.Editions))
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        admin.MapPost("/content/import", async (ImportRequest req, AppDbContext db, ContentCache cache, RoomManager rooms, CancellationToken ct) =>
        {
            if (req.Items is null || req.Items.Count == 0) return Results.BadRequest(new { error = "Nothing to import." });
            if (req.Items.Count > 2000) return Results.BadRequest(new { error = "Import at most 2000 items at a time." });
            var entries = new List<ContentEntry>();
            for (var i = 0; i < req.Items.Count; i++)
            {
                var item = req.Items[i] with { GameType = req.Items[i].GameType ?? req.GameType };
                if (Validate(item, rooms, out var error) is not { } entry) return Results.BadRequest(new { error = $"Item {i + 1}: {error}" });
                entries.Add(entry);
            }
            if (req.ReplaceExisting)
            {
                var types = entries.Select(e => e.GameType).Distinct().ToList();
                await db.Content.Where(c => types.Contains(c.GameType)).ExecuteDeleteAsync(ct);
            }
            db.Content.AddRange(entries);
            await db.SaveChangesAsync(ct);
            await cache.ReloadAsync(ct);
            return Results.Ok(new { imported = entries.Count });
        });

        admin.MapPost("/content/restore/{gameType}", async (string gameType, AppDbContext db, ContentCache cache, CancellationToken ct) =>
        {
            var added = await DatabaseSeeder.RestoreSeedAsync(db, gameType, ct);
            await cache.ReloadAsync(ct);
            return Results.Ok(new { added });
        });

        // ---- editions (themes): calendar windows, fallback, forcing, host choice, default games
        admin.MapGet("/editions", (EditionService editions, RoomManager rooms) => Results.Ok(EditionsView(editions, rooms)));

        admin.MapPut("/editions", async (HttpRequest http, EditionService editions, RoomManager rooms, CancellationToken ct) =>
        {
            EditionSettings? next;
            try { next = await System.Text.Json.JsonSerializer.DeserializeAsync<EditionSettings>(http.Body, EditionService.Json, ct); }
            catch (System.Text.Json.JsonException) { return Results.BadRequest(new { error = "Those settings couldn't be read." }); }
            if (next is null) return Results.BadRequest(new { error = "No settings sent." });
            if (await editions.SaveAsync(next, ct) is { } error) return Results.BadRequest(new { error });
            return Results.Ok(EditionsView(editions, rooms));
        });

        // "Preview as date": which edition a party created on that date would get, and why. Changes nothing.
        admin.MapGet("/editions/preview", (string? date, EditionService editions) =>
        {
            if (!DateOnly.TryParse(date, System.Globalization.CultureInfo.InvariantCulture, out var d)) return Results.BadRequest(new { error = "Pick a date." });
            return Results.Ok(DecisionView(editions.Decide(d)));
        });

        // ---- game history
        admin.MapGet("/games", async (int? page, AppDbContext db, CancellationToken ct) =>
        {
            const int size = 25;
            var p = Math.Max(1, page ?? 1);
            var total = await db.Games.CountAsync(ct);
            var games = await db.Games.AsNoTracking().OrderByDescending(g => g.StartedAt)
                .Skip((p - 1) * size).Take(size)
                .Select(g => new
                {
                    g.Id, g.RoomCode, g.Status, g.StartedAt, g.EndedAt, g.Playlist, g.Pace,
                    players = g.Players.OrderByDescending(x => x.Score).Select(x => new { x.PlayerId, x.Name, x.Avatar, x.Score, x.Rank }),
                })
                .ToListAsync(ct);
            return Results.Ok(new { total, page = p, pageSize = size, games });
        });

        admin.MapGet("/games/{id:guid}", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var game = await db.Games.AsNoTracking().Include(g => g.Players).Include(g => g.Rounds).FirstOrDefaultAsync(g => g.Id == id, ct);
            if (game is null) return Results.NotFound();
            var events = await db.ScoreEvents.AsNoTracking().Where(e => e.GameId == id).OrderBy(e => e.At).ToListAsync(ct);
            return Results.Ok(new { game, events });
        });

        admin.MapDelete("/games/{id:guid}", async (Guid id, AppDbContext db, CancellationToken ct) =>
            await db.Games.Where(g => g.Id == id).ExecuteDeleteAsync(ct) == 0 ? Results.NotFound() : Results.NoContent());

        // ---- live rooms
        admin.MapGet("/rooms", (RoomManager rooms) => Results.Ok(rooms.Rooms.Select(r => new
        {
            r.Code, stage = r.Stage.ToString().ToLowerInvariant(), r.CreatedAt, r.LastActivity, r.RoundIndex,
            hostConnected = r.HostConnections > 0,
            players = r.Players.Select(p => new { p.Name, p.Avatar, p.Score, p.Connected }),
        })));

        // ---- admins
        admin.MapGet("/users", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.AdminUsers.AsNoTracking().OrderBy(u => u.Username).Select(u => new { u.Id, u.Username, u.CreatedAt, u.LastLoginAt }).ToListAsync(ct)));

        admin.MapPost("/users", async (CreateAdminRequest req, AppDbContext db, PasswordService passwords, CancellationToken ct) =>
        {
            var username = PasswordService.NormalizeUsername(req.Username);
            if (!PasswordService.IsValidUsername(username)) return Results.BadRequest(new { error = "Username must be 3–64 letters, digits, or . - _ @" });
            if (PasswordService.ValidatePassword(req.Password) is { } pwError) return Results.BadRequest(new { error = pwError });
            if (await db.AdminUsers.AnyAsync(u => u.Username == username, ct)) return Results.Conflict(new { error = "That username is taken." });
            var user = new AdminUser { Username = username, PasswordHash = passwords.Hash(req.Password!) };
            db.AdminUsers.Add(user);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { user.Id, user.Username, user.CreatedAt });
        });

        admin.MapDelete("/users/{id:guid}", async (Guid id, ClaimsPrincipal me, AppDbContext db, CancellationToken ct) =>
        {
            if (me.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString()) return Results.BadRequest(new { error = "You can't delete yourself." });
            if (await db.AdminUsers.CountAsync(ct) <= 1) return Results.BadRequest(new { error = "Keep at least one admin." });
            return await db.AdminUsers.Where(u => u.Id == id).ExecuteDeleteAsync(ct) == 0 ? Results.NotFound() : Results.NoContent();
        });

        admin.MapPost("/users/me/password", async (ChangePasswordRequest req, ClaimsPrincipal me, AppDbContext db, PasswordService passwords, CancellationToken ct) =>
        {
            var id = Guid.Parse(me.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null || !passwords.Verify(user.PasswordHash, req.CurrentPassword ?? "")) return Results.BadRequest(new { error = "Current password is wrong." });
            if (PasswordService.ValidatePassword(req.NewPassword) is { } pwError) return Results.BadRequest(new { error = pwError });
            user.PasswordHash = passwords.Hash(req.NewPassword!);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // ---- settings
        admin.MapGet("/settings", (HostPinService pin) => Results.Ok(new { hostPinRequired = pin.IsRequired }));
        admin.MapPut("/settings/host-pin", async (HostPinRequest req, HostPinService pin, CancellationToken ct) =>
        {
            if (!string.IsNullOrWhiteSpace(req.Pin) && req.Pin.Trim().Length is < 3 or > 32)
                return Results.BadRequest(new { error = "PIN must be 3–32 characters (or empty to remove it)." });
            await pin.SetAsync(req.Pin, ct);
            return Results.Ok(new { hostPinRequired = pin.IsRequired });
        });

        // ---- per-game settings (rounds, timers)
        admin.MapGet("/game-settings", (RoomManager rooms, GameSettingsStore store) =>
            Results.Ok(rooms.Catalog.All.Select(g => GameSettingsView(g.Id, rooms, store))));
        admin.MapPut("/game-settings/{gameId}", async (string gameId, GameSettingsRequest req, RoomManager rooms, GameSettingsStore store, CancellationToken ct) =>
        {
            if (await store.SetAsync(gameId, req.Values ?? [], ct) is { } error) return Results.BadRequest(new { error });
            return Results.Ok(GameSettingsView(gameId, rooms, store));
        });
    }

    private static object GameSettingsView(string gameId, RoomManager rooms, GameSettingsStore store)
    {
        var info = rooms.Catalog.Info(gameId);
        var current = store.For(gameId);
        return new
        {
            id = info.Id,
            name = info.Name,
            icon = info.Icon,
            settings = rooms.Catalog.Settings(gameId).Select(s => new
            {
                key = s.Key, label = s.Label, unit = s.Unit, min = s.Min, max = s.Max,
                @default = s.Default,
                value = current.TryGetValue(s.Key, out var v) ? v : s.Default,
            }),
        };
    }

    private static async Task<IResult> Login(LoginRequest req, HttpContext http, AppDbContext db, PasswordService passwords, CancellationToken ct)
    {
        var username = PasswordService.NormalizeUsername(req.Username);
        var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.Username == username, ct);
        if (user is null || !passwords.Verify(user.PasswordHash, req.Password ?? ""))
            return Results.Json(new { error = "Wrong username or password." }, statusCode: 401);

        user.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Username), new Claim(ClaimTypes.Role, "admin")],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14) });
        return Results.Ok(new { username = user.Username });
    }

    private static object DecisionView(EditionDecision d) => new
    {
        edition = d.Edition.Id,
        label = d.Edition.Label,
        emoji = d.Edition.Emoji,
        source = d.Source,
        reason = d.Reason,
        inSeason = d.InSeason.Select(c => new { edition = c.Edition.Id, label = c.Edition.Label, anchor = c.Anchor, start = c.Start, end = c.End, daysFromAnchor = c.DaysFromAnchor }),
    };

    private static object EditionsView(EditionService svc, RoomManager rooms)
    {
        var s = svc.Settings;
        var r = svc.Resolver;
        var today = svc.Today;
        var next = r.NextChange(s, today, DateTimeOffset.UtcNow);
        object? Dates(EditionCalendar? c, int year)
        {
            if (c is null || !DateRule.TryParse(c.Anchor, out var a, out _) || !DateRule.TryParse(c.Start, out var st, out _) || !DateRule.TryParse(c.End, out var en, out _)) return null;
            var start = st.In(year);
            var end = en.In(year);
            if (end < start) end = en.In(year + 1);
            return new { start, anchor = a.In(year), end };
        }
        return new
        {
            settings = s,
            envPin = svc.EnvPin,
            today,
            now = DecisionView(svc.Decide()),
            next = next is { } n ? new { date = n.Date, edition = n.Edition.Id, label = n.Edition.Label, emoji = n.Edition.Emoji } : null,
            games = rooms.Catalog.All.Select(g => new { g.Id, g.Name, g.Icon }),
            editions = svc.Catalog.All.Select(e =>
            {
                var cal = r.CalendarOf(s, e);
                return new
                {
                    id = e.Id,
                    name = e.Name,
                    label = e.Label,
                    emoji = e.Emoji,
                    enabled = r.IsEnabled(s, e),
                    calendar = cal,
                    defaultCalendar = e.Calendar,
                    thisYear = Dates(cal, today.Year),
                    nextYear = Dates(cal, today.Year + 1),
                    games = r.GamesOf(s, e),
                    defaultGames = e.Games,
                    gameNames = rooms.Catalog.All.ToDictionary(g => g.Id, g => e.Skin(g).Name),
                };
            }),
        };
    }

    private static ContentEntry? Validate(ContentRequest req, RoomManager rooms, out string? error)
    {
        error = null;
        static List<string> Clean(List<string>? xs) => (xs ?? []).Select(x => x?.Trim() ?? "").Where(x => x.Length > 0).Distinct().Take(20).ToList();
        if (string.IsNullOrWhiteSpace(req.GameType) || !rooms.Catalog.ContentTypes.Any(t => t.Id == req.GameType)) { error = "Unknown game type."; return null; }
        if (string.IsNullOrWhiteSpace(req.Prompt)) { error = "Prompt is required."; return null; }
        // No editions given (e.g. an export from before editions): Christmas, like all content back then.
        var editions = req.Editions is null ? [EditionCatalog.Christmas] : Clean(req.Editions).Select(e => e.ToLowerInvariant()).ToList();
        if (editions.FirstOrDefault(e => EditionCatalog.Shared.Find(e) is null) is { } bad) { error = $"Unknown edition '{bad}'."; return null; }
        var entry = new ContentEntry
        {
            GameType = req.GameType.Trim(),
            Prompt = req.Prompt.Trim()[..Math.Min(500, req.Prompt.Trim().Length)],
            Answer = string.IsNullOrWhiteSpace(req.Answer) ? null : req.Answer.Trim(),
            Alternates = Clean(req.Alternates),
            Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim(),
            Tags = Clean(req.Tags).Select(t => t.ToLowerInvariant()).ToList(),
            Editions = editions,
            Enabled = req.Enabled ?? true,
            Source = "admin",
        };
        // Per-game rules (keep in sync with each game's class docs).
        switch (entry.GameType)
        {
            case "reindeer-quiz":
                if (entry.Answer is null) error = "Quiz questions need a correct answer.";
                else if (entry.Alternates.Count < 3) error = "Quiz questions need at least 3 wrong answers.";
                break;
            case "fibbing-elves":
                if (!entry.Prompt.Contains("___")) error = "Facts need a blank written as ___ (three underscores).";
                else if (entry.Answer is null) error = "Facts need the true answer.";
                break;
            case "sleigh-sort":
                if (entry.Alternates.Count is < 3 or > 6) error = "Sorting puzzles need 3 to 6 items, listed in the correct order.";
                else if (entry.Answer is not null && entry.Answer.Split('|').Length != entry.Alternates.Count) error = "Labels must have one value per item, separated by |.";
                break;
            case "odd-elf-out":
                if (entry.Answer is null) error = "Odd Elf Out needs a second, similar word.";
                else if (string.Equals(entry.Answer, entry.Prompt, StringComparison.OrdinalIgnoreCase)) error = "The two words must be different.";
                break;
            case "gift-auction":
                if (entry.Answer is null) error = "Say what's inside the gift.";
                else if (!int.TryParse(entry.Note, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v) || v is < -1000 or > 2000)
                    error = "The points value must be a whole number from -1000 to 2000.";
                break;
            case "ticker-interviews":
                if (entry.Answer is null) error = "Say who is being interviewed.";
                break;
            case "cocoa-estimates":
                if (!double.TryParse(entry.Answer, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                    error = "Estimates need a numeric answer (e.g. 364 or 12.5).";
                break;
        }
        return error is null ? entry : null;
    }
}
