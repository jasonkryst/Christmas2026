using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Content;
using NorthPole.Core.Editions;
using NorthPole.Data.Entities;

namespace NorthPole.Data.Services;

/// <summary>
/// Copies built-in starter content into the database the first time each pack is seen.
/// A "seeded:&lt;game&gt;" setting (or "seeded:&lt;edition&gt;:&lt;game&gt;" for edition packs) records that,
/// so admins deleting content never get it back unasked.
/// </summary>
public static class DatabaseSeeder
{
    private const string EditionsUpgradeKey = "seed-editions:1";

    private static string SeededKey(SeedContent.SeedPack p) =>
        p.Pack == EditionCatalog.Christmas ? $"seeded:{p.GameType}" : $"seeded:{p.Pack}:{p.GameType}";

    private static ContentEntry Entry(ContentItem i) => new()
    {
        Id = i.Id,
        GameType = i.GameType,
        Prompt = i.Prompt,
        Answer = i.Answer,
        Alternates = i.Alternates.ToList(),
        Note = i.Note,
        Tags = i.Tags.ToList(),
        Editions = i.Editions.ToList(),
        Source = "seed",
    };

    public static async Task<int> SeedContentAsync(AppDbContext db, CancellationToken ct = default)
    {
        await UpgradeEditionsAsync(db, ct);
        var added = 0;
        foreach (var pack in SeedContent.Packs)
        {
            var key = SeededKey(pack);
            if (await db.Settings.AnyAsync(s => s.Key == key, ct)) continue;
            var existing = await db.Content.Where(c => c.GameType == pack.GameType).Select(c => c.Id).ToListAsync(ct);
            foreach (var i in pack.Items.Where(i => !existing.Contains(i.Id)))
            {
                db.Content.Add(Entry(i));
                added++;
            }
            db.Settings.Add(new AppSetting { Key = key, Value = DateTimeOffset.UtcNow.ToString("O") });
        }
        await db.SaveChangesAsync(ct);
        return added;
    }

    /// <summary>
    /// Once, after editions arrived: built-in Christmas items that suit every edition get their editions
    /// widened (the migration marked all existing content Christmas-only). Rows an admin changed are left alone.
    /// </summary>
    private static async Task UpgradeEditionsAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Settings.AnyAsync(s => s.Key == EditionsUpgradeKey, ct)) return;
        var wider = SeedContent.Packs.Where(p => p.Pack == EditionCatalog.Christmas)
            .SelectMany(p => p.Items)
            .Where(i => !(i.Editions.Count == 1 && i.Editions[0] == EditionCatalog.Christmas))
            .ToDictionary(i => i.Id);
        var ids = wider.Keys.ToList();
        var rows = await db.Content.Where(c => ids.Contains(c.Id) && c.Source == "seed").ToListAsync(ct);
        foreach (var row in rows.Where(r => r.Editions.Count == 1 && r.Editions[0] == EditionCatalog.Christmas && r.Prompt == wider[r.Id].Prompt))
        {
            row.Editions = wider[row.Id].Editions.ToList();
            row.UpdatedAt = DateTimeOffset.UtcNow;
        }
        db.Settings.Add(new AppSetting { Key = EditionsUpgradeKey, Value = DateTimeOffset.UtcNow.ToString("O") });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Re-adds any missing built-in items for a game, from every pack (admin "restore starter content").</summary>
    public static async Task<int> RestoreSeedAsync(AppDbContext db, string gameType, CancellationToken ct = default)
    {
        var seed = SeedContent.For(gameType);
        var existing = await db.Content.Where(c => c.GameType == gameType).Select(c => c.Id).ToListAsync(ct);
        var added = 0;
        foreach (var i in seed.Where(i => !existing.Contains(i.Id)))
        {
            db.Content.Add(Entry(i));
            added++;
        }
        await db.SaveChangesAsync(ct);
        return added;
    }
}
