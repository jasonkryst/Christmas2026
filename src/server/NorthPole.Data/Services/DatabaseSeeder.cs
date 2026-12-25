using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Content;
using NorthPole.Data.Entities;

namespace NorthPole.Data.Services;

/// <summary>
/// Copies built-in starter content into the database the first time each game type is seen.
/// A "seeded:&lt;game&gt;" setting records that, so admins deleting content never get it back unasked.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task<int> SeedContentAsync(AppDbContext db, CancellationToken ct = default)
    {
        var added = 0;
        foreach (var (gameType, items) in SeedContent.ByGameType)
        {
            var key = $"seeded:{gameType}";
            if (await db.Settings.AnyAsync(s => s.Key == key, ct)) continue;
            foreach (var i in items)
            {
                db.Content.Add(new ContentEntry
                {
                    Id = i.Id,
                    GameType = gameType,
                    Prompt = i.Prompt,
                    Answer = i.Answer,
                    Alternates = i.Alternates.ToList(),
                    Note = i.Note,
                    Tags = i.Tags.ToList(),
                    Source = "seed",
                });
                added++;
            }
            db.Settings.Add(new AppSetting { Key = key, Value = DateTimeOffset.UtcNow.ToString("O") });
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    /// <summary>Re-adds any missing built-in items for a game (admin "restore starter content").</summary>
    public static async Task<int> RestoreSeedAsync(AppDbContext db, string gameType, CancellationToken ct = default)
    {
        var seed = SeedContent.For(gameType);
        var existing = await db.Content.Where(c => c.GameType == gameType).Select(c => c.Id).ToListAsync(ct);
        var added = 0;
        foreach (var i in seed.Where(i => !existing.Contains(i.Id)))
        {
            db.Content.Add(new ContentEntry
            {
                Id = i.Id, GameType = gameType, Prompt = i.Prompt, Answer = i.Answer,
                Alternates = i.Alternates.ToList(), Note = i.Note, Tags = i.Tags.ToList(), Source = "seed",
            });
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }
}
