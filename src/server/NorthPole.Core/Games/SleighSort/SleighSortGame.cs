using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.SleighSort;

/// <summary>
/// Put things in order ("oldest film first", "smallest to biggest").
/// Content: Prompt = the ordering rule, Alternates = the items IN THE CORRECT ORDER (3–6),
/// Answer = optional "|"-separated labels shown at the reveal (e.g. "1946|1990|2003|2019"), Note = fun fact.
/// Scoring: 100 per item in the right slot; a perfect sleigh adds 200 + up to 200 for speed.
/// One lock-in per player (speed matters).
/// </summary>
public sealed class SleighSortGame : GameModule
{
    public const string GameId = "sleigh-sort";
    public const int QuestionCount = 4;
    public const double SortSeconds = 35;
    public const double RevealSeconds = 11;
    public const int SlotPoints = 100;
    public const int PerfectBonus = 200;
    public const int MaxSpeedBonus = 200;

    public static readonly GameSetting[] Tunables =
    [
        new("questions", "Questions", (int)QuestionCount, 2, 8),
        new("seconds", "Seconds to sort", (int)SortSeconds, 15, 90, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Q(ContentItem Item, IReadOnlyList<string> Items, IReadOnlyList<string?> Labels, int[] Shuffle);
    private sealed record Lock(int[] Order, DateTimeOffset At);
    private sealed record Result(Guid PlayerId, int Correct, bool Perfect, int Points);

    private List<Q> _questions = [];
    private int _index = -1;
    private DateTimeOffset _startedAt;
    private readonly Dictionary<Guid, Lock> _locks = [];
    private List<Result> _results = [];

    public override GameInfo Info { get; } = new(
        GameId, "Sleigh Sort", "🛷", "Load the sleigh in the right order.",
        [
            "The TV shows a jumble of things and a rule, like \"oldest first\".",
            "Tap them on your phone in the right order, then lock it in.",
            "Points for every one in the right spot. A perfect sleigh earns a speed bonus!",
        ],
        MinPlayers: 1, ApproxMinutes: 3);

    public override void Start()
    {
        _questions = Ctx.DrawContent(GameId, Setting("questions"))
            .Where(i => i.Alternates.Count is >= 3 and <= 6)
            .Select(i =>
            {
                var labels = (i.Answer ?? "").Split('|');
                var shuffle = Enumerable.Range(0, i.Alternates.Count).ToArray();
                // Shuffle until it isn't already sorted.
                do { Ctx.Random.Shuffle(shuffle); } while (shuffle.Select((v, k) => v == k).All(x => x));
                return new Q(i, i.Alternates, i.Alternates.Select((_, k) => k < labels.Length && labels[k].Trim().Length > 0 ? labels[k].Trim() : null).ToList(), shuffle);
            })
            .ToList();
        Next();
    }

    private void Next()
    {
        _index++;
        _locks.Clear();
        _results = [];
        if (_index >= _questions.Count) { Finish(); return; }
        _startedAt = Ctx.Now;
        SetPhase("sort", Setting("seconds"));
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "lock" || Phase != "sort" || _locks.ContainsKey(player.Id)) return;
        var q = _questions[_index];
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("order", out var arr) || arr.ValueKind != JsonValueKind.Array) return;
        var order = new List<int>();
        foreach (var e in arr.EnumerateArray())
        {
            if (e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out var v)) return;
            order.Add(v);
        }
        // Must be a permutation of the displayed card ids 0..n-1.
        if (order.Count != q.Items.Count || order.Distinct().Count() != order.Count || order.Any(v => v < 0 || v >= q.Items.Count)) return;
        _locks[player.Id] = new Lock(order.ToArray(), Ctx.Now);
        Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _locks.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "sort") Reveal();
        else Next();
    }

    /// <summary>Card id (position on screen) → true index in the correct order.</summary>
    private static int TrueIndex(Q q, int cardId) => q.Shuffle[cardId];

    private void Reveal()
    {
        var q = _questions[_index];
        var window = Math.Max(1, Setting("seconds") * Ctx.TimeScale);
        var results = new List<Result>();
        foreach (var (id, l) in _locks)
        {
            var correct = l.Order.Select((card, slot) => TrueIndex(q, card) == slot).Count(x => x);
            var perfect = correct == q.Items.Count;
            var points = correct * SlotPoints;
            if (perfect)
            {
                var frac = Math.Clamp(1 - (l.At - _startedAt).TotalSeconds / window, 0, 1);
                points += PerfectBonus + (int)Math.Round(MaxSpeedBonus * frac / 10) * 10;
            }
            results.Add(new Result(id, correct, perfect, points));
            Ctx.Award(Ctx.Players.First(p => p.Id == id), points, "sort");
        }
        _results = results.OrderByDescending(r => r.Points).ToList();
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue(results.Any(r => r.Perfect) ? "correct" : "reveal");
    }

    private object Cards(Q q) => q.Shuffle.Select((trueIdx, cardId) => new { id = cardId, text = q.Items[trueIdx] });

    public override object HostView()
    {
        if (_index < 0 || _index >= _questions.Count) return new { };
        var q = _questions[_index];
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _questions.Count,
            prompt = q.Item.Prompt,
            cards = Cards(q),
            locked = _locks.Keys,
            solution = revealing ? q.Items.Select((t, k) => new { text = t, label = q.Labels[k] }) : null,
            note = revealing ? q.Item.Note : null,
            results = revealing
                ? _results.Select(r => new { player = Who(Ctx.Players.First(p => p.Id == r.PlayerId)), correct = r.Correct, perfect = r.Perfect, points = r.Points })
                : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _questions.Count) return new { };
        var q = _questions[_index];
        var revealing = Phase == "reveal";
        var mine = _results.FirstOrDefault(r => r.PlayerId == player.Id);
        _locks.TryGetValue(player.Id, out var l);
        return new
        {
            index = _index,
            total = _questions.Count,
            prompt = q.Item.Prompt,
            cards = Cards(q),
            size = q.Items.Count,
            myOrder = l?.Order,
            solution = revealing ? q.Items.Select((t, k) => new { text = t, label = q.Labels[k] }) : null,
            correct = mine?.Correct,
            perfect = mine?.Perfect ?? false,
            points = mine?.Points ?? 0,
        };
    }
}
