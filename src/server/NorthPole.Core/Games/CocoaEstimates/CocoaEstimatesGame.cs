using System.Globalization;
using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.CocoaEstimates;

/// <summary>
/// Closest guess wins. "How many marshmallows fit in this mug?"-style number questions.
/// Content: Prompt = question, Answer = the number (invariant culture), Note = explanation/units.
/// Scoring by closeness rank: 500 / 300 / 150; within 10% = +100; bullseye = +250.
/// </summary>
public sealed class CocoaEstimatesGame : GameModule
{
    public const string GameId = "cocoa-estimates";
    public const int QuestionCount = 4;
    public const double GuessSeconds = 25;
    public const double RevealSeconds = 11;
    public static readonly int[] RankPoints = [500, 300, 150];
    public const int NearPoints = 100;
    public const int BullseyePoints = 250;

    public static readonly GameSetting[] Tunables =
    [
        new("questions", "Questions", (int)QuestionCount, 2, 8),
        new("seconds", "Seconds to guess", (int)GuessSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Q(ContentItem Item, double Answer);
    private sealed record Result(Guid PlayerId, double Guess, double Error, int Rank, int Points);

    private List<Q> _questions = [];
    private int _index = -1;
    private readonly Dictionary<Guid, double> _guesses = [];
    private List<Result> _results = [];

    public override GameInfo Info { get; } = new(
        GameId, "Cocoa Estimates", "☕", "Close only counts in cocoa and estimates.",
        [
            "Each question has a number for an answer.",
            "Nobody knows exactly — just make your best guess!",
            "The closest guesses win. Hit it exactly for a bullseye bonus.",
        ],
        MinPlayers: 1, ApproxMinutes: 3);

    public override void Start()
    {
        _questions = Ctx.DrawContent(GameId, Setting("questions"))
            .Select(i => double.TryParse(i.Answer, NumberStyles.Float, CultureInfo.InvariantCulture, out var a) ? new Q(i, a) : null)
            .Where(q => q is not null)
            .Select(q => q!)
            .ToList();
        Next();
    }

    private void Next()
    {
        _index++;
        _guesses.Clear();
        _results = [];
        if (_index >= _questions.Count) { Finish(); return; }
        SetPhase("guess", Setting("seconds"));
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "guess" || Phase != "guess") return;
        var g = GetDouble(data, "value");
        if (g is null || double.IsNaN(g.Value) || double.IsInfinity(g.Value) || Math.Abs(g.Value) > 1e12) return;
        var first = !_guesses.ContainsKey(player.Id);
        _guesses[player.Id] = g.Value;
        if (first) Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _guesses.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "guess") Reveal();
        else Next();
    }

    private void Reveal()
    {
        var answer = _questions[_index].Answer;
        var ordered = _guesses.Select(kv => (kv.Key, kv.Value, Error: Math.Abs(kv.Value - answer))).OrderBy(x => x.Error).ToList();
        var results = new List<Result>();
        var rank = 0;
        double? lastError = null;
        for (var i = 0; i < ordered.Count; i++)
        {
            var (id, guess, error) = ordered[i];
            if (lastError is null || error > lastError) rank = i + 1; // ties share a rank
            lastError = error;
            var points = rank <= RankPoints.Length ? RankPoints[rank - 1] : 0;
            if (answer != 0 && error / Math.Abs(answer) <= 0.10) points += NearPoints;
            if (error < 1e-9) points += BullseyePoints;
            results.Add(new Result(id, guess, error, rank, points));
            Ctx.Award(Ctx.Players.First(p => p.Id == id), points, "estimate");
        }
        _results = results;
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("drumroll");
    }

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
            guessed = _guesses.Keys,
            answer = revealing ? q.Answer : (double?)null,
            note = revealing ? q.Item.Note : null,
            results = revealing
                ? _results.Select(r => new { player = Who(Ctx.Players.First(p => p.Id == r.PlayerId)), guess = r.Guess, rank = r.Rank, points = r.Points })
                : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _questions.Count) return new { };
        var revealing = Phase == "reveal";
        var mine = _results.FirstOrDefault(r => r.PlayerId == player.Id);
        return new
        {
            index = _index,
            total = _questions.Count,
            prompt = _questions[_index].Item.Prompt,
            myGuess = _guesses.TryGetValue(player.Id, out var g) ? g : (double?)null,
            answer = revealing ? _questions[_index].Answer : (double?)null,
            rank = mine?.Rank,
            points = mine?.Points ?? 0,
        };
    }
}
