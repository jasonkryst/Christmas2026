using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Content;
using NorthPole.Data;

namespace NorthPole.Api.Persistence;

/// <summary>
/// In-memory copy of enabled content (rooms read it synchronously under their lock).
/// Reloaded at startup and whenever an admin changes content.
/// </summary>
public sealed class ContentCache(IServiceScopeFactory scopes, ILogger<ContentCache> log) : IContentSource
{
    private volatile IReadOnlyDictionary<string, IReadOnlyList<ContentItem>> _items =
        new Dictionary<string, IReadOnlyList<ContentItem>>();

    public IReadOnlyList<ContentItem> GetItems(string gameType) =>
        _items.TryGetValue(gameType, out var list) ? list : [];

    public async Task ReloadAsync(CancellationToken ct = default)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var rows = await db.Content.AsNoTracking().Where(c => c.Enabled).ToListAsync(ct);
            _items = rows
                .GroupBy(r => r.GameType, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<ContentItem>)g.Select(r => new ContentItem(r.Id, r.GameType, r.Prompt, r.Answer, r.Alternates, r.Note, r.Tags, r.Editions)).ToList(),
                    StringComparer.OrdinalIgnoreCase);
            log.LogInformation("Loaded {Count} content items", rows.Count);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Could not load content; games will use built-in content");
        }
    }
}
