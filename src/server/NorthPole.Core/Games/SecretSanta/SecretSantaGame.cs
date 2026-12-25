using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.SecretSanta;

/// <summary>
/// Everyone answers a personal prompt in secret; then each answer is shown anonymously
/// and the room guesses who wrote it. Content: Prompt = the personal question.
/// Scoring: a correct guess = 200; the author earns 100 for each person they fooled.
/// </summary>
public sealed class SecretSantaGame : GameModule
{
    public const string GameId = "secret-santa";
    public const double WriteSeconds = 60;
    public const double GuessSeconds = 18;
    public const double UnmaskSeconds = 7;
    public const int MaxLength = 90;
    public const int CorrectPoints = 200;
    public const int FoolPoints = 100;

    public static readonly GameSetting[] Tunables =
    [
        new("rounds", "Questions (0 = automatic: 2 for small parties, else 1)", 0, 0, 4),
        new("write", "Seconds to write", (int)WriteSeconds, 20, 150, "s"),
        new("guess", "Seconds to guess", (int)GuessSeconds, 8, 45, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Entry(Guid Author, string Text);

    private List<string> _prompts = [];
    private int _promptIndex = -1;
    private readonly Dictionary<Guid, string> _written = [];
    private List<Entry> _entries = [];
    private int _entryIndex = -1;
    private readonly Dictionary<Guid, Guid> _guesses = [];

    public override GameInfo Info { get; } = new(
        GameId, "Secret Santa", "🤫", "Who wrote that?!",
        [
            "Everyone secretly answers a question about themselves.",
            "Each answer pops up on the TV with no name. Guess who wrote it!",
            "Points for guessing right, and for fooling everyone with your own answer.",
        ],
        MinPlayers: 3, ApproxMinutes: 5);

    public override void Start()
    {
        var rounds = Setting("rounds") is > 0 and var n ? n : Ctx.Players.Count <= 5 ? 2 : 1;
        _prompts = Ctx.DrawContent(GameId, rounds).Select(i => i.Prompt).ToList();
        NextPrompt();
    }

    private void NextPrompt()
    {
        _promptIndex++;
        _written.Clear();
        _entries = [];
        _entryIndex = -1;
        if (_promptIndex >= _prompts.Count) { Finish(); return; }
        SetPhase("write", Setting("write"));
        Ctx.Cue("question");
    }

    private void NextEntry()
    {
        _entryIndex++;
        _guesses.Clear();
        if (_entryIndex >= _entries.Count) { NextPrompt(); return; }
        SetPhase("guess", Setting("guess"));
        Ctx.Cue("whoosh");
    }

    private Entry? Current => _entryIndex >= 0 && _entryIndex < _entries.Count ? _entries[_entryIndex] : null;

    /// <summary>Who may guess the current answer: connected participants other than its author.</summary>
    private IEnumerable<Player> Guessers => Ctx.ConnectedPlayers.Where(p => Current is { } e && p.Id != e.Author);

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action == "write" && Phase == "write")
        {
            var text = GetString(data, "text", MaxLength);
            if (string.IsNullOrWhiteSpace(text)) return;
            _written[player.Id] = text;
            Ctx.Cue("lock");
            Ctx.MarkDirty();
            if (Ctx.ConnectedPlayers.All(p => _written.ContainsKey(p.Id))) EndPhaseEarly();
        }
        else if (action == "guess" && Phase == "guess" && Current is { } e && player.Id != e.Author)
        {
            if (GetGuid(data, "playerId") is not { } who || who == player.Id || _entries.All(x => x.Author != who)) return;
            _guesses[player.Id] = who;
            Ctx.MarkDirty();
            if (Guessers.All(p => _guesses.ContainsKey(p.Id))) EndPhaseEarly();
        }
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "write":
                _entries = _written.Select(kv => new Entry(kv.Key, kv.Value)).OrderBy(_ => Ctx.Random.Next()).ToList();
                if (_entries.Count < 2) { NextPrompt(); return; }   // nothing to guess between
                NextEntry();
                break;
            case "guess":
                Unmask();
                break;
            default:
                NextEntry();
                break;
        }
    }

    private void Unmask()
    {
        var e = Current!;
        var author = Ctx.Players.First(p => p.Id == e.Author);
        var fooled = 0;
        foreach (var (guesser, guess) in _guesses)
        {
            if (guess == e.Author) Ctx.Award(Ctx.Players.First(p => p.Id == guesser), CorrectPoints, "spotted");
            else fooled++;
        }
        Ctx.Award(author, fooled * FoolPoints, "fooled");
        SetPhaseExact("unmask", UnmaskSeconds);
        Ctx.Cue("drumroll");
    }

    private Player P(Guid id) => Ctx.Players.First(p => p.Id == id);

    private object Suspects() => _entries.Select(x => P(x.Author)).OrderBy(p => p.JoinOrder).Select(Who);

    public override object HostView()
    {
        if (_promptIndex < 0 || _promptIndex >= _prompts.Count) return new { };
        var e = Current;
        var unmasked = Phase == "unmask";
        return new
        {
            prompt = _prompts[_promptIndex],
            promptIndex = _promptIndex,
            promptTotal = _prompts.Count,
            written = _written.Keys,
            index = _entryIndex,
            total = _entries.Count,
            text = e?.Text,
            guessed = _guesses.Keys,
            guessers = e is null ? 0 : Guessers.Count(),
            author = unmasked && e is not null ? Who(P(e.Author)) : null,
            guesses = unmasked
                ? _guesses.Select(kv => new { player = Who(P(kv.Key)), guess = kv.Value, correct = e is not null && kv.Value == e.Author })
                : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_promptIndex < 0 || _promptIndex >= _prompts.Count) return new { };
        var e = Current;
        var unmasked = Phase == "unmask";
        var hasGuess = _guesses.TryGetValue(player.Id, out var myGuess);
        return new
        {
            prompt = _prompts[_promptIndex],
            myAnswer = _written.GetValueOrDefault(player.Id),
            index = _entryIndex,
            total = _entries.Count,
            text = e?.Text,
            isMine = e?.Author == player.Id,
            suspects = e is null ? null : Suspects(),
            myGuess = hasGuess ? myGuess : (Guid?)null,
            author = unmasked && e is not null ? Who(P(e.Author)) : null,
            correct = unmasked && hasGuess && e is not null && myGuess == e.Author,
            fooled = unmasked && e?.Author == player.Id ? _guesses.Count(kv => kv.Value != player.Id) : 0,
        };
    }
}
