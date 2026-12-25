using System.Reflection;
using System.Text.Json;

namespace NorthPole.Core.Content;

/// <summary>Loads the built-in starter content embedded in this assembly (Content/Seed/*.json).</summary>
public static class SeedContent
{
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<ContentItem>>> All = new(Load);

    public static IReadOnlyDictionary<string, IReadOnlyList<ContentItem>> ByGameType => All.Value;

    public static IReadOnlyList<ContentItem> For(string gameType) =>
        All.Value.TryGetValue(gameType, out var items) ? items : [];

    private sealed record SeedItem(string Prompt, string? Answer, string[]? Alternates, string? Note, string[]? Tags);

    private static IReadOnlyDictionary<string, IReadOnlyList<ContentItem>> Load()
    {
        var asm = typeof(SeedContent).Assembly;
        var result = new Dictionary<string, IReadOnlyList<ContentItem>>(StringComparer.OrdinalIgnoreCase);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("seed.", StringComparison.Ordinal)))
        {
            var gameType = name["seed.".Length..^".json".Length];
            using var stream = asm.GetManifestResourceStream(name)!;
            var items = JsonSerializer.Deserialize<SeedItem[]>(stream, options) ?? [];
            result[gameType] = items
                .Select((s, i) => new ContentItem(
                    DeterministicId(gameType, i, s.Prompt),
                    gameType,
                    s.Prompt,
                    s.Answer,
                    s.Alternates ?? [],
                    s.Note,
                    s.Tags ?? []))
                .ToList();
        }
        return result;
    }

    private static Guid DeterministicId(string gameType, int index, string prompt)
    {
        var bytes = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes($"{gameType}|{index}|{prompt}"));
        return new Guid(bytes);
    }
}
