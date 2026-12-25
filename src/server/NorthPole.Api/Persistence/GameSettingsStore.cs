using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Games;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Persistence;

/// <summary>
/// Admin overrides for per-game settings (rounds, timers), kept as one JSON settings row and
/// cached in memory so rooms can read them synchronously when a round starts.
/// </summary>
public sealed class GameSettingsStore(IServiceScopeFactory scopes, GameCatalog catalog, ILogger<GameSettingsStore> log) : IGameSettingsSource
{
    public const string SettingKey = "game-settings";
    private static readonly IReadOnlyDictionary<string, int> Empty = new Dictionary<string, int>();

    private volatile Dictionary<string, Dictionary<string, int>> _values = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, int> For(string gameId) =>
        _values.TryGetValue(gameId, out var v) ? v : Empty;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
            _values = row is null ? new(StringComparer.OrdinalIgnoreCase) : Sanitize(JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, int>>>(row.Value) ?? []);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Could not load game settings; games will use their defaults");
        }
    }

    /// <summary>
    /// Replaces one game's overrides. Values equal to the default are dropped; out-of-range values
    /// are an error. Returns an error message, or null on success.
    /// </summary>
    public async Task<string?> SetAsync(string gameId, IReadOnlyDictionary<string, int?> values, CancellationToken ct = default)
    {
        if (!catalog.Contains(gameId)) return "Unknown game.";
        var declared = catalog.Settings(gameId);
        var clean = new Dictionary<string, int>();
        foreach (var (key, value) in values)
        {
            var s = declared.FirstOrDefault(d => d.Key == key);
            if (s is null) return $"Unknown setting '{key}'.";
            if (value is null || value == s.Default) continue;
            if (value < s.Min || value > s.Max) return $"{s.Label} must be between {s.Min} and {s.Max}.";
            clean[key] = value.Value;
        }

        var next = new Dictionary<string, Dictionary<string, int>>(_values, StringComparer.OrdinalIgnoreCase);
        if (clean.Count == 0) next.Remove(gameId); else next[gameId] = clean;

        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var json = JsonSerializer.Serialize(next);
        var row = await db.Settings.FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (row is null) db.Settings.Add(new AppSetting { Key = SettingKey, Value = json });
        else { row.Value = json; row.UpdatedAt = DateTimeOffset.UtcNow; }
        await db.SaveChangesAsync(ct);
        _values = next;
        return null;
    }

    /// <summary>Drops games and keys that no longer exist and clamps values, so stale JSON can't break a round.</summary>
    private Dictionary<string, Dictionary<string, int>> Sanitize(Dictionary<string, Dictionary<string, int>> raw)
    {
        var result = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (game, kv) in raw)
        {
            if (!catalog.Contains(game)) continue;
            var declared = catalog.Settings(game);
            var keep = kv.Where(x => declared.Any(d => d.Key == x.Key))
                .ToDictionary(x => x.Key, x => { var d = declared.First(s => s.Key == x.Key); return Math.Clamp(x.Value, d.Min, d.Max); });
            if (keep.Count > 0) result[game] = keep;
        }
        return result;
    }
}
