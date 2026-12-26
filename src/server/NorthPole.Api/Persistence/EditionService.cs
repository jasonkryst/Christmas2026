using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Editions;
using NorthPole.Core.Games;
using NorthPole.Core.Rooms;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Persistence;

/// <summary>
/// Decides each new party's edition: admin settings (one JSON settings row, cached), the
/// SEASON env pin (<c>Party:Season</c>) and today's date in the server's time zone (TZ).
/// </summary>
public sealed class EditionService(IServiceScopeFactory scopes, IClock clock, GameCatalog games, IConfiguration config, ILogger<EditionService> log)
{
    public const string SettingKey = "edition-settings";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    public EditionResolver Resolver { get; } = new(EditionCatalog.Shared);

    public EditionCatalog Catalog => Resolver.Catalog;

    private volatile EditionSettings _settings = EditionSettings.Default;

    public EditionSettings Settings => _settings;

    /// <summary>The SEASON env var, if it names a real edition ("auto" or empty means the calendar decides).</summary>
    public string? EnvPin => Catalog.Find(config["Party:Season"])?.Id;

    /// <summary>Today in the server's local time zone (set TZ in the container).</summary>
    public DateOnly Today => DateOnly.FromDateTime(clock.Now.ToLocalTime().DateTime);

    public EditionDecision Decide(DateOnly? date = null) => Resolver.Resolve(_settings, date ?? Today, clock.Now, EnvPin);

    public IReadOnlyList<string> GamesFor(Edition e) => Resolver.GamesOf(_settings, e);

    /// <summary>A new room with today's edition and the lobby choices the admin allows.</summary>
    public Room CreateRoom(RoomManager rooms)
    {
        var d = Decide();
        var room = rooms.Create(d.Edition);
        Offer(room, d);
        return room;
    }

    /// <summary>Tells a room what its host may switch to (also for rooms restored after a restart).</summary>
    public void Offer(Room room, EditionDecision? decision = null, bool resetPlaylist = true)
    {
        var d = decision ?? Decide();
        var options = Resolver.HostOptions(_settings, d);
        if (options.Count > 0 && !options.Any(o => o.Id == room.Edition.Id)) options = options.Prepend(room.Edition).ToList();
        var suggested = d.InSeason.Select(c => c.Edition.Id).FirstOrDefault(id => id != room.Edition.Id && options.Any(o => o.Id == id));
        room.OfferEditions(options, suggested, d.Edition.Id == room.Edition.Id ? d.Reason : $"Restored {room.Edition.Label} party.", GamesFor, resetPlaylist);
    }

    public async Task LoadAsync(CancellationToken ct = default)
    {
        try
        {
            foreach (var problem in Catalog.Validate(games)) log.LogWarning("Edition problem: {Problem}", problem);
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
            _settings = row is null ? EditionSettings.Default : JsonSerializer.Deserialize<EditionSettings>(row.Value, Json) ?? EditionSettings.Default;
            if (config["Party:Season"] is { Length: > 0 } pin && pin != "auto" && EnvPin is null)
                log.LogWarning("SEASON={Season} isn't an edition ({Known}); using the calendar", pin, string.Join(", ", Catalog.All.Select(e => e.Id)));
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Could not load edition settings; using the defaults");
        }
    }

    /// <summary>Checks and saves new settings. Returns an error message, or null.</summary>
    public async Task<string?> SaveAsync(EditionSettings next, CancellationToken ct = default)
    {
        if (Validate(next) is { } error) return error;
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var json = JsonSerializer.Serialize(next, Json);
        var row = await db.Settings.FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (row is null) db.Settings.Add(new AppSetting { Key = SettingKey, Value = json });
        else { row.Value = json; row.UpdatedAt = DateTimeOffset.UtcNow; }
        await db.SaveChangesAsync(ct);
        _settings = next;
        return null;
    }

    private string? Validate(EditionSettings s)
    {
        foreach (var id in s.Enabled.Keys.Concat(s.Calendars.Keys).Concat(s.Games.Keys))
            if (Catalog.Find(id) is null) return $"Unknown edition '{id}'.";
        if (!Resolver.Enabled(s).Any()) return "Keep at least one edition switched on.";
        foreach (var (id, cal) in s.Calendars)
            foreach (var (label, rule) in new[] { ("holiday", cal.Anchor), ("start", cal.Start), ("end", cal.End) })
                if (!DateRule.TryParse(rule, out _, out var err)) return $"{Catalog.Get(id).Label} {label}: {err}";
        foreach (var (id, list) in s.Games)
        {
            if (list.FirstOrDefault(g => !games.Contains(g)) is { } bad) return $"Unknown game '{bad}'.";
            if (list.Count > Room.MaxRounds) return $"At most {Room.MaxRounds} games per edition.";
        }
        if (s.Fallback is not null && Catalog.Find(s.Fallback) is null) return $"Unknown edition '{s.Fallback}'.";
        if (s.Forced is not null && Catalog.Find(s.Forced) is null) return $"Unknown edition '{s.Forced}'.";
        return null;
    }
}
