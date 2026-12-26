using System.Text.Json;
using NorthPole.Core.Editions;

namespace NorthPole.Core.Content;

/// <summary>
/// Loads the built-in starter content embedded in this assembly.
/// <list type="bullet">
/// <item><c>Content/Seed/&lt;game&gt;.json</c>: the original Christmas pack. Items are Christmas-only unless they
/// say <c>"editions": []</c> (any edition) or list editions.</item>
/// <item><c>Content/Seed/&lt;edition&gt;/&lt;game&gt;.json</c>: a pack written for one edition.</item>
/// </list>
/// </summary>
public static class SeedContent
{
    /// <summary>One file of starter content. <see cref="Pack"/> is "christmas" for the original files.</summary>
    public sealed record SeedPack(string Pack, string GameType, IReadOnlyList<ContentItem> Items);

    private static readonly Lazy<IReadOnlyList<SeedPack>> AllPacks = new(Load);

    public static IReadOnlyList<SeedPack> Packs => AllPacks.Value;

    public static IReadOnlyDictionary<string, IReadOnlyList<ContentItem>> ByGameType =>
        Packs.GroupBy(p => p.GameType, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ContentItem>)g.SelectMany(p => p.Items).ToList(), StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<ContentItem> For(string gameType) =>
        Packs.Where(p => p.GameType.Equals(gameType, StringComparison.OrdinalIgnoreCase)).SelectMany(p => p.Items).ToList();

    private sealed record SeedItem(string Prompt, string? Answer, string[]? Alternates, string? Note, string[]? Tags, string[]? Editions);

    private static IReadOnlyList<SeedPack> Load()
    {
        var asm = typeof(SeedContent).Assembly;
        var result = new List<SeedPack>();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        foreach (var name in asm.GetManifestResourceNames().Order(StringComparer.Ordinal))
        {
            string pack, gameType;
            if (name.StartsWith("seed.", StringComparison.Ordinal)) { pack = EditionCatalog.Christmas; gameType = name["seed.".Length..^".json".Length]; }
            else if (name.StartsWith("seedpack.", StringComparison.Ordinal))
            {
                var rest = name["seedpack.".Length..^".json".Length];
                var dot = rest.IndexOf('.');
                pack = rest[..dot];
                gameType = rest[(dot + 1)..];
            }
            else continue;

            using var stream = asm.GetManifestResourceStream(name)!;
            var items = JsonSerializer.Deserialize<SeedItem[]>(stream, options) ?? [];
            var original = pack == EditionCatalog.Christmas;
            result.Add(new SeedPack(pack, gameType, items
                .Select((s, i) => new ContentItem(
                    // The original pack keeps its old ids so databases seeded before editions still match.
                    DeterministicId(original ? $"{gameType}|{i}|{s.Prompt}" : $"{pack}|{gameType}|{i}|{s.Prompt}"),
                    gameType,
                    s.Prompt,
                    s.Answer,
                    s.Alternates ?? [],
                    s.Note,
                    s.Tags ?? [],
                    s.Editions ?? [pack]))
                .ToList()));
        }
        return result;
    }

    private static Guid DeterministicId(string key) =>
        new(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(key)));
}
