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

/// <summary>
/// A number an admin can tune per game (rounds, timers). Timers are in seconds and the
/// room's Pace still scales them. Min 0 can mean "automatic" where the label says so.
/// </summary>
public sealed record GameSetting(string Key, string Label, int Default, int Min, int Max, string Unit = "");
