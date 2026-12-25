namespace NorthPole.Core.Games;

/// <summary>Registry of available mini-games. Add a game by adding a factory here (see docs/adding-a-game.md).</summary>
public sealed class GameCatalog
{
    private readonly Dictionary<string, (GameInfo Info, Func<GameModule> Create)> _games = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _order = [];

    public GameCatalog Register<T>() where T : GameModule, new()
    {
        var info = new T().Info;
        _games[info.Id] = (info, () => new T());
        _order.Add(info.Id);
        return this;
    }

    public IReadOnlyList<GameInfo> All => _order.Select(id => _games[id].Info).ToList();

    public bool Contains(string id) => _games.ContainsKey(id);

    public GameInfo Info(string id) => _games[id].Info;

    public GameModule Create(string id) => _games[id].Create();

    /// <summary>The default party: every registered game, in registration order.</summary>
    public static GameCatalog CreateDefault() => new GameCatalog()
        .Register<ReindeerQuiz.ReindeerQuizGame>()
        .Register<NaughtyOrNice.NaughtyOrNiceGame>()
        .Register<FibbingElves.FibbingElvesGame>()
        .Register<SnowballShowdown.SnowballShowdownGame>()
        .Register<MerryMinds.MerryMindsGame>()
        .Register<SketchySanta.SketchySantaGame>()
        .Register<CocoaEstimates.CocoaEstimatesGame>()
        .Register<SleighSort.SleighSortGame>()
        .Register<ChimneyDrop.ChimneyDropGame>()
        .Register<SecretSanta.SecretSantaGame>();
}
