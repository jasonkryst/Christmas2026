using System.Text.Json;
using NorthPole.Core.Text;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.OddElfOut;

/// <summary>
/// Social deduction. Everyone gets the same secret word except one "odd elf", who gets a similar
/// word and doesn't know they're odd. Each player gives a one-word clue, then everyone votes for
/// who they think had a different word.
/// Content: Prompt = the common word, Answer = the odd elf's word (similar but different).
/// Scoring: spotting the odd elf = 250; the odd elf gets 100 for every player who didn't vote for
/// them, plus 300 if they escape (someone else gets more votes, or it's a tie).
/// </summary>
public sealed class OddElfOutGame : GameModule
{
    public const string GameId = "odd-elf-out";
    public const double ClueSeconds = 40;
    public const double VoteSeconds = 30;
    public const double RevealSeconds = 11;
    public const int MaxClueLength = 24;
    public const int SpotPoints = 250;
    public const int DodgePoints = 100;
    public const int EscapePoints = 300;

    public static readonly GameSetting[] Tunables =
    [
        new("rounds", "Rounds (0 = automatic: 3 for small parties, else 2)", 0, 0, 6),
        new("clue", "Seconds for a clue", (int)ClueSeconds, 15, 90, "s"),
        new("vote", "Seconds to vote", (int)VoteSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Pair(string Common, string Odd);

    private List<Pair> _pairs = [];
    private int _index = -1;
    private Guid _oddId;
    private readonly Dictionary<Guid, string> _clues = [];
    private readonly Dictionary<Guid, Guid> _votes = [];
    private bool _escaped;

    public override GameInfo Info { get; } = new(
        GameId, "Odd Elf Out", "🕵️", "One of these elves is not like the others.",
        [
            "Everyone gets the same secret word, except one odd elf who gets a slightly different one.",
            "The odd elf doesn't know it's them! Type a one-word clue for your word.",
            "Read the clues and vote for the odd elf. If you're odd, blend in!",
        ],
        MinPlayers: 3, ApproxMinutes: 4);

    public override void Start()
    {
        var rounds = Setting("rounds") is > 0 and var n ? n : Ctx.Players.Count <= 5 ? 3 : 2;
        _pairs = Ctx.DrawContent(GameId, rounds)
            .Where(i => !string.IsNullOrWhiteSpace(i.Answer))
            .Select(i => Ctx.Random.Next(2) == 0 ? new Pair(i.Prompt, i.Answer!) : new Pair(i.Answer!, i.Prompt)) // either side can be odd
            .ToList();
        Next();
    }

    private void Next()
    {
        _index++;
        _clues.Clear();
        _votes.Clear();
        _escaped = false;
        var pool = Ctx.ConnectedPlayers.ToList();
        if (_index >= _pairs.Count || pool.Count < 3) { Finish(); return; }
        _oddId = pool[Ctx.Random.Next(pool.Count)].Id;
        SetPhase("clue", Setting("clue"));
        Ctx.Cue("question");
    }

    private Pair Current => _pairs[_index];

    private string WordFor(Guid playerId) => playerId == _oddId ? Current.Odd : Current.Common;

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action == "clue" && Phase == "clue")
        {
            var clue = GetString(data, "text", MaxClueLength);
            if (string.IsNullOrWhiteSpace(clue)) return;
            clue = clue.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0]; // one word
            // No saying your own word (or something too close to it).
            var own = WordFor(player.Id);
            if (AnswerMatcher.IsMatch(clue, [own]) || (clue.Length >= 3 && AnswerMatcher.Normalize(own).Contains(AnswerMatcher.Normalize(clue))))
                return;
            _clues[player.Id] = clue;
            Ctx.Cue("lock");
            Ctx.MarkDirty();
            if (Ctx.ConnectedPlayers.All(p => _clues.ContainsKey(p.Id))) EndPhaseEarly();
        }
        else if (action == "vote" && Phase == "vote")
        {
            if (GetGuid(data, "playerId") is not { } who || who == player.Id || !_clues.ContainsKey(who)) return;
            _votes[player.Id] = who;
            Ctx.MarkDirty();
            if (Ctx.ConnectedPlayers.All(p => _votes.ContainsKey(p.Id))) EndPhaseEarly();
        }
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "clue":
                if (_clues.Count < 3) { Next(); return; }   // too few clues to make a fair vote
                SetPhase("vote", Setting("vote"));
                Ctx.Cue("whoosh");
                break;
            case "vote":
                Reveal();
                break;
            default:
                Next();
                break;
        }
    }

    private void Reveal()
    {
        var odd = Ctx.Players.FirstOrDefault(p => p.Id == _oddId);
        foreach (var (voter, target) in _votes)
            if (target == _oddId) Ctx.Award(Ctx.Players.First(p => p.Id == voter), SpotPoints, "spotted");

        var tally = _votes.Values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
        var oddVotes = tally.GetValueOrDefault(_oddId);
        var maxOther = tally.Where(kv => kv.Key != _oddId).Select(kv => kv.Value).DefaultIfEmpty(0).Max();
        _escaped = oddVotes <= maxOther;
        if (odd is not null)
        {
            var dodgers = _votes.Count(kv => kv.Key != _oddId && kv.Value != _oddId);
            Ctx.Award(odd, dodgers * DodgePoints + (_escaped ? EscapePoints : 0), _escaped ? "escaped" : "dodged");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue(_escaped ? "wrong" : "correct");
    }

    private object Clues() => Ctx.Players
        .Where(p => _clues.ContainsKey(p.Id))
        .OrderBy(p => p.JoinOrder)
        .Select(p => new { player = Who(p), clue = _clues[p.Id], votes = _votes.Count(v => v.Value == p.Id) });

    public override object HostView()
    {
        if (_index < 0 || _index >= _pairs.Count) return new { };
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _pairs.Count,
            clued = _clues.Keys,
            voted = _votes.Keys,
            clues = Phase == "clue" ? null : Clues(),
            odd = revealing ? Who(Ctx.Players.First(p => p.Id == _oddId)) : null,
            commonWord = revealing ? Current.Common : null,
            oddWord = revealing ? Current.Odd : null,
            escaped = revealing && _escaped,
            votes = revealing ? _votes.Select(kv => new { voter = kv.Key, target = kv.Value }) : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _pairs.Count) return new { };
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _pairs.Count,
            word = WordFor(player.Id),
            myClue = _clues.GetValueOrDefault(player.Id),
            myVote = _votes.TryGetValue(player.Id, out var v) ? v : (Guid?)null,
            clues = Phase == "clue" ? null : Clues(),
            wasOdd = revealing && player.Id == _oddId,
            odd = revealing ? Who(Ctx.Players.First(p => p.Id == _oddId)) : null,
            commonWord = revealing ? Current.Common : null,
            oddWord = revealing ? Current.Odd : null,
            escaped = revealing && _escaped,
            spotted = revealing && _votes.TryGetValue(player.Id, out var mv) && mv == _oddId,
        };
    }
}
