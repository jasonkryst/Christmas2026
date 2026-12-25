using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.ShelfShuffle;

/// <summary>
/// Memory game. The TV shows a shelf of holiday things, the lights go out, and one thing is gone.
/// Players pick the missing thing from four on their phones. The shelf grows each round, and
/// from round 4 the elves also rearrange what's left, so position alone won't give it away.
/// Needs no content: the items are a built-in emoji set.
/// Scoring: correct = 500 + up to 500 for speed (same as Reindeer Quiz).
/// </summary>
public sealed class ShelfShuffleGame : GameModule
{
    public const string GameId = "shelf-shuffle";
    public const double DarkSeconds = 1.8;
    public const double RevealSeconds = 6;
    public const int BasePoints = 500;
    public const int SpeedPoints = 500;
    /// <summary>Round number (0-based) from which the remaining items are rearranged too.</summary>
    public const int ShuffleFrom = 3;

    /// <summary>Distinct, single-codepoint-ish emoji that render on Windows, Android and iOS.</summary>
    public static readonly string[] Pool =
    [
        "🎁", "🕯️", "🦌", "⛄", "🎄", "🔔", "⭐", "🧦", "🍪", "🥛", "🎅", "🤶", "🧝", "🛷", "❄️",
        "🧣", "🧤", "🎀", "🍬", "🍭", "☕", "🦉", "🐧", "🎺", "🥁", "🎻", "🧸", "🚂", "🎈", "🕰️",
        "📯", "🍊", "🌰", "🥧", "🧁", "🎂", "🦊", "🐻", "🪵", "🎶", "🌟", "🍫", "🥨", "🧲", "🪁",
    ];

    /// <summary>Shelf size per round; rounds past the end keep the last size.</summary>
    public static readonly int[] Sizes = [6, 8, 10, 12, 14, 16];

    public static readonly GameSetting[] Tunables =
    [
        new("rounds", "Rounds", 5, 3, 8),
        new("look", "Seconds to memorise (round 1; +0.5s per extra item)", 6, 3, 15, "s"),
        new("seconds", "Seconds to answer", 12, 6, 30, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Shelf(string[] Before, string?[] After, string Missing, int MissingSlot, bool Shuffled, string[] Choices, int Correct);
    private sealed record Answer(int Choice, DateTimeOffset At, int Points);

    private readonly List<Shelf> _shelves = [];
    private int _index = -1;
    private DateTimeOffset _askedAt;
    private readonly Dictionary<Guid, Answer> _answers = [];

    public override GameInfo Info { get; } = new(
        GameId, "Shelf Shuffle", "🧸", "The elves moved something. What's gone?",
        [
            "Study the shelf on the TV.",
            "The lights go out… and something disappears!",
            "Tap what's missing on your phone. Fast and right scores most.",
        ],
        MinPlayers: 1, ApproxMinutes: 3, UsesContent: false);

    public override void Start()
    {
        var rounds = Setting("rounds");
        for (var r = 0; r < rounds; r++) _shelves.Add(BuildShelf(r));
        Next();
    }

    private Shelf BuildShelf(int round)
    {
        var size = Sizes[Math.Min(round, Sizes.Length - 1)];
        var shuffledPool = Pool.OrderBy(_ => Ctx.Random.Next()).ToArray();
        var before = shuffledPool.Take(size).ToArray();
        var slot = Ctx.Random.Next(size);
        var missing = before[slot];
        var shuffled = round >= ShuffleFrom;
        string?[] after;
        if (shuffled)
        {
            // Rearrange what's left; the gap moves to a random spot so it gives nothing away.
            var rest = before.Where((_, i) => i != slot).OrderBy(_ => Ctx.Random.Next()).Cast<string?>().ToList();
            rest.Insert(Ctx.Random.Next(size), null);
            after = rest.ToArray();
        }
        else
        {
            after = before.Select((e, i) => i == slot ? null : e).ToArray();
        }
        // Decoys were never on the shelf, so the answer is never visible on the TV during the guess.
        var decoys = shuffledPool.Skip(size).Take(3);
        var choices = decoys.Append(missing).OrderBy(_ => Ctx.Random.Next()).ToArray();
        return new Shelf(before, after, missing, slot, shuffled, choices, Array.IndexOf(choices, missing));
    }

    private void Next()
    {
        _index++;
        _answers.Clear();
        if (_index >= _shelves.Count) { Finish(); return; }
        var extra = Math.Max(0, _shelves[_index].Before.Length - Sizes[0]);
        SetPhase("look", Setting("look") + extra * 0.5);
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "answer" || Phase != "guess" || _answers.ContainsKey(player.Id)) return;
        var choice = GetInt(data, "choice");
        var s = _shelves[_index];
        if (choice is null || choice < 0 || choice >= s.Choices.Length) return;
        _answers[player.Id] = new Answer(choice.Value, Ctx.Now, 0);
        Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _answers.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "look":
                SetPhaseExact("dark", DarkSeconds);
                Ctx.Cue("whoosh");
                break;
            case "dark":
                _askedAt = Ctx.Now;
                SetPhase("guess", Setting("seconds"));
                Ctx.Cue("go");
                break;
            case "guess":
                Reveal();
                break;
            default:
                Next();
                break;
        }
    }

    private void Reveal()
    {
        var s = _shelves[_index];
        var window = Math.Max(1, Setting("seconds") * Ctx.TimeScale);
        foreach (var p in Ctx.Players)
        {
            if (!_answers.TryGetValue(p.Id, out var a) || a.Choice != s.Correct) continue;
            var speed = Math.Clamp(1 - (a.At - _askedAt).TotalSeconds / window, 0, 1);
            var points = BasePoints + (int)Math.Round(SpeedPoints * speed / 10) * 10;
            _answers[p.Id] = a with { Points = points };
            Ctx.Award(p, points, "shelf-correct");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("reveal");
    }

    public override object HostView()
    {
        if (_index < 0 || _index >= _shelves.Count) return new { };
        var s = _shelves[_index];
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _shelves.Count,
            shuffled = s.Shuffled,
            size = s.Before.Length,
            // Only what the room should see right now: the full shelf, nothing (lights out), or the shelf with a gap.
            items = Phase switch
            {
                "look" => s.Before.Cast<string?>().ToArray(),
                "dark" => null,
                _ => s.After,
            },
            missing = revealing ? s.Missing : null,
            choices = revealing ? s.Choices : null,
            correct = revealing ? s.Correct : (int?)null,
            answered = _answers.Keys,
            results = revealing
                ? Ctx.Players.Select(p => new
                {
                    player = Who(p),
                    choice = _answers.TryGetValue(p.Id, out var a) ? a.Choice : (int?)null,
                    points = _answers.TryGetValue(p.Id, out var b) ? b.Points : 0,
                })
                : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _shelves.Count) return new { };
        var s = _shelves[_index];
        _answers.TryGetValue(player.Id, out var mine);
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _shelves.Count,
            size = s.Before.Length,
            shuffled = s.Shuffled,
            // Choices only once the lights are back: no peeking at the phone while memorising.
            choices = Phase is "guess" or "reveal" ? s.Choices : null,
            myChoice = mine?.Choice,
            correct = revealing ? s.Correct : (int?)null,
            points = revealing ? mine?.Points ?? 0 : 0,
        };
    }
}
