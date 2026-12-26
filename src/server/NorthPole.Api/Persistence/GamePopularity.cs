using Microsoft.EntityFrameworkCore;
using NorthPole.Data;

namespace NorthPole.Api.Persistence;

/// <summary>How often each game has been played to the end on this server (for "most popular" sorting). Cached for 10 minutes.</summary>
public sealed class GamePopularity(IServiceScopeFactory scopes, TimeProvider time)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    private Dictionary<string, int> _counts = [];
    private DateTimeOffset _loadedAt = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyDictionary<string, int>> GetAsync(CancellationToken ct = default)
    {
        if (time.GetUtcNow() - _loadedAt < Ttl) return _counts;
        await _gate.WaitAsync(ct);
        try
        {
            if (time.GetUtcNow() - _loadedAt < Ttl) return _counts;
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            _counts = await db.GameRounds.AsNoTracking().Where(r => r.EndedAt != null)
                .GroupBy(r => r.GameType).Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            _loadedAt = time.GetUtcNow();
            return _counts;
        }
        finally { _gate.Release(); }
    }
}
