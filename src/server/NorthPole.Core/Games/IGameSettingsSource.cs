namespace NorthPole.Core.Games;

/// <summary>Admin overrides for game settings, read synchronously when a round starts.</summary>
public interface IGameSettingsSource
{
    /// <summary>Key → value overrides for one game; empty when the admin hasn't changed anything.</summary>
    IReadOnlyDictionary<string, int> For(string gameId);
}

public sealed class DefaultGameSettings : IGameSettingsSource
{
    public static readonly DefaultGameSettings Instance = new();
    private static readonly IReadOnlyDictionary<string, int> Empty = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> For(string gameId) => Empty;
}
