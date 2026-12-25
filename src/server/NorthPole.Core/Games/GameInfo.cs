namespace NorthPole.Core.Games;

/// <summary>Static description of a mini-game, shown in the lobby and on the round intro screen.</summary>
public sealed record GameInfo(
    string Id,
    string Name,
    string Icon,
    string Tagline,
    IReadOnlyList<string> HowTo,
    int MinPlayers = 1,
    int ApproxMinutes = 4,
    bool UsesContent = true);
