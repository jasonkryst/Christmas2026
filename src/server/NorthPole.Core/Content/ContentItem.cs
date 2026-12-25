namespace NorthPole.Core.Content;

/// <summary>
/// One piece of game content (a question, prompt, fact...). The meaning of each field
/// depends on the game type; see docs/adding-a-game.md and each game's class docs.
/// </summary>
public sealed record ContentItem(
    Guid Id,
    string GameType,
    string Prompt,
    string? Answer,
    IReadOnlyList<string> Alternates,
    string? Note,
    IReadOnlyList<string> Tags);

/// <summary>Supplies enabled content for a game type. Must be fast and synchronous (called inside the room lock).</summary>
public interface IContentSource
{
    IReadOnlyList<ContentItem> GetItems(string gameType);
}
