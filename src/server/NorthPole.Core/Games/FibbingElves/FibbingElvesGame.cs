using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;
using NorthPole.Core.Text;

namespace NorthPole.Core.Games.FibbingElves;

/// <summary>
/// Bluffing. A true-but-odd holiday fact with a blank; everyone writes a believable fake,
/// then everyone hunts for the truth.
/// Content: Prompt contains "___" (the blank), Answer = the truth, Alternates = "house fibs"
/// used to pad the options, Note = optional extra detail.
/// Scoring: find the truth = 500; each player fooled by your fib = 250.
/// </summary>
public sealed class FibbingElvesGame : GameModule
{
    public const string GameId = "fibbing-elves";
    public const int FactCount = 3;
    public const double WriteSeconds = 50;
    public const double PickSeconds = 25;
    public const double RevealSeconds = 14;
    public const int TruthPoints = 500;
    public const int FoolPoints = 250;
    public const int MinOptions = 4;

    public static readonly GameSetting[] Tunables =
    [
        new("facts", "Facts", (int)FactCount, 1, 6),
        new("write", "Seconds to write a fib", (int)WriteSeconds, 20, 120, "s"),
        new("pick", "Seconds to pick", (int)PickSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed class Option
    {
        public required int Id { get; init; }
        public required string Text { get; init; }
        public bool IsTruth { get; init; }
        public bool IsHouse { get; init; }
        public List<Guid> Authors { get; } = [];
    }

    private List<ContentItem> _facts = [];
    private int _index = -1;
    private readonly Dictionary<Guid, string> _fibs = [];
    private readonly Dictionary<Guid, string> _errors = [];
    private readonly Dictionary<Guid, int> _picks = [];
    private List<Option> _options = [];

    public override GameInfo Info { get; } = new(
        GameId, "Fibbing Elves", "🤥", "Truth is stranger than tinsel.",
        [
            "A strange-but-true holiday fact appears with a word missing.",
            "Write a fake answer sneaky enough to fool everyone.",
            "Then find the REAL answer. Points for the truth — and for every elf you fool!",
        ],
        MinPlayers: 2, ApproxMinutes: 5);

    public override void Start()
    {
        _facts = Ctx.DrawContent(GameId, Setting("facts")).Where(f => f.Answer is not null).ToList();
        Next();
    }

    private ContentItem Fact => _facts[_index];

    private void Next()
    {
        _index++;
        _fibs.Clear();
        _errors.Clear();
        _picks.Clear();
        _options = [];
        if (_index >= _facts.Count) { Finish(); return; }
        SetPhase("write", Setting("write"));
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        switch (action)
        {
            case "fib" when Phase == "write":
                SubmitFib(player, GetString(data, "text", 40));
                break;
            case "pick" when Phase == "pick":
                Pick(player, GetInt(data, "option"));
                break;
        }
    }

    private void SubmitFib(Player player, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (AnswerMatcher.AreSimilar(text, Fact.Answer!) || AnswerMatcher.IsMatch(text, [Fact.Answer]))
        {
            _errors[player.Id] = "Ho ho ho! That's actually the truth. Try a sneakier fib!";
            Ctx.MarkDirty();
            return;
        }
        if (_fibs.Any(kv => kv.Key != player.Id && AnswerMatcher.AreSimilar(kv.Value, text)))
        {
            _errors[player.Id] = "Another elf already wrote that one. Get creative!";
            Ctx.MarkDirty();
            return;
        }
        _errors.Remove(player.Id);
        var first = !_fibs.ContainsKey(player.Id);
        _fibs[player.Id] = text;
        if (first) Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _fibs.ContainsKey(p.Id))) EndPhaseEarly();
    }

    private void Pick(Player player, int? optionId)
    {
        var option = _options.FirstOrDefault(o => o.Id == optionId);
        if (option is null || option.Authors.Contains(player.Id) || _picks.ContainsKey(player.Id)) return;
        _picks[player.Id] = option.Id;
        Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _picks.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "write": BuildOptions(); SetPhase("pick", Setting("pick")); Ctx.Cue("whoosh"); break;
            case "pick": Reveal(); break;
            default: Next(); break;
        }
    }

    private void BuildOptions()
    {
        var options = new List<Option>();
        var nextId = 1;
        options.Add(new Option { Id = nextId++, Text = Fact.Answer!, IsTruth = true });
        foreach (var (author, text) in _fibs)
        {
            var existing = options.FirstOrDefault(o => !o.IsTruth && AnswerMatcher.AreSimilar(o.Text, text));
            if (existing is not null) { existing.Authors.Add(author); continue; }
            var o = new Option { Id = nextId++, Text = text };
            o.Authors.Add(author);
            options.Add(o);
        }
        foreach (var house in Fact.Alternates.OrderBy(_ => Ctx.Random.Next()))
        {
            if (options.Count >= MinOptions) break;
            if (options.Any(o => AnswerMatcher.AreSimilar(o.Text, house))) continue;
            options.Add(new Option { Id = nextId++, Text = house, IsHouse = true });
        }
        _options = options.OrderBy(_ => Ctx.Random.Next()).ToList();
    }

    private void Reveal()
    {
        foreach (var (pickerId, optionId) in _picks)
        {
            var picker = Ctx.Players.First(p => p.Id == pickerId);
            var option = _options.First(o => o.Id == optionId);
            if (option.IsTruth) Ctx.Award(picker, TruthPoints, "found-truth");
            foreach (var author in option.Authors)
                Ctx.Award(Ctx.Players.First(p => p.Id == author), FoolPoints, "fooled-someone");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("drumroll");
    }

    private string PromptText => Fact.Prompt;

    public override object HostView()
    {
        if (_index < 0 || _index >= _facts.Count) return new { };
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _facts.Count,
            prompt = PromptText,
            written = _fibs.Keys,
            picked = _picks.Keys,
            options = Phase is "pick" or "reveal"
                ? _options.Select(o => new
                {
                    id = o.Id,
                    text = o.Text,
                    isTruth = revealing && o.IsTruth,
                    isHouse = revealing && o.IsHouse,
                    authors = revealing ? o.Authors.Select(a => Who(Ctx.Players.First(p => p.Id == a))) : null,
                    pickers = revealing ? _picks.Where(kv => kv.Value == o.Id).Select(kv => Who(Ctx.Players.First(p => p.Id == kv.Key))) : null,
                })
                : null,
            truth = revealing ? Fact.Answer : null,
            note = revealing ? Fact.Note : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _facts.Count) return new { };
        var revealing = Phase == "reveal";
        _picks.TryGetValue(player.Id, out var myPick);
        return new
        {
            index = _index,
            total = _facts.Count,
            prompt = PromptText,
            myFib = _fibs.GetValueOrDefault(player.Id),
            error = _errors.GetValueOrDefault(player.Id),
            options = Phase == "pick"
                ? _options.Where(o => !o.Authors.Contains(player.Id)).Select(o => new { id = o.Id, text = o.Text })
                : null,
            myPick = _picks.ContainsKey(player.Id) ? myPick : (int?)null,
            foundTruth = revealing && _picks.ContainsKey(player.Id) && _options.First(o => o.Id == myPick).IsTruth,
            fooled = revealing ? _options.Where(o => o.Authors.Contains(player.Id)).SelectMany(o => _picks.Where(kv => kv.Value == o.Id)).Count() : 0,
            truth = revealing ? Fact.Answer : null,
        };
    }
}
