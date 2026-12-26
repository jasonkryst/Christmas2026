namespace NorthPole.Core.Games;

/// <summary>Registry of available mini-games. Add a game by adding a factory here (see docs/adding-a-game.md).</summary>
public sealed class GameCatalog
{
    private readonly Dictionary<string, (GameInfo Info, IReadOnlyList<GameSetting> Settings, Func<GameModule> Create)> _games = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _order = [];

    public GameCatalog Register<T>() where T : GameModule, new()
    {
        var proto = new T();
        var info = proto.Info;
        _games[info.Id] = (info, proto.Settings, () => new T());
        _order.Add(info.Id);
        return this;
    }

    public IReadOnlyList<GameInfo> All => _order.Select(id => _games[id].Info).ToList();

    public bool Contains(string id) => _games.ContainsKey(id);

    /// <summary>Extra admin-editable content that isn't a game: facts for the TV's news ticker.</summary>
    public static readonly GameInfo TickerFacts = new(
        "ticker-facts", "TV Ticker Facts", "📰", "Fun facts that scroll along the bottom of the TV between rounds.",
        ["Shown in the North Pole News ticker on the TV."]);

    /// <summary>"On the scene" interviews for the ticker: Prompt = the quote, Answer = who said it, Note = the film or song.</summary>
    public static readonly GameInfo TickerInterviews = new(
        "ticker-interviews", "TV Ticker Interviews", "🎤", "Christmas film and song characters \"interviewed\" on the North Pole News ticker.",
        ["Shown in the North Pole News ticker on the TV, with a LIVE tab."]);

    /// <summary>Every content type an admin can edit: games that use content, plus the ticker facts and interviews.</summary>
    public IReadOnlyList<GameInfo> ContentTypes => All.Where(g => g.UsesContent).Append(TickerFacts).Append(TickerInterviews).ToList();

    public GameInfo Info(string id) => _games[id].Info;

    /// <summary>The admin-tunable settings a game declares.</summary>
    public IReadOnlyList<GameSetting> Settings(string id) => _games[id].Settings;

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
        .Register<SecretSanta.SecretSantaGame>()
        .Register<OddElfOut.OddElfOutGame>()
        .Register<GiftAuction.GiftAuctionGame>()
        .Register<ElfTelephone.ElfTelephoneGame>()
        .Register<ShelfShuffle.ShelfShuffleGame>()
        .Register<CookieJar.CookieJarGame>();
}
