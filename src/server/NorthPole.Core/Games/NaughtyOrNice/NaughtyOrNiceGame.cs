using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.NaughtyOrNice;

/// <summary>
/// "Who's most likely to...?" votes about the people in the room.
/// Content: Prompt = the "most likely to" phrase; Tags "naughty" or "nice" choose the list theme.
/// Scoring: vote with the majority = 300; whoever gets the most votes = 100 (for being so memorable).
/// </summary>
public sealed class NaughtyOrNiceGame : GameModule
{
    public const string GameId = "naughty-or-nice";
    public const int PromptCount = 5;
    public const double VoteSeconds = 20;
    public const double RevealSeconds = 9;
    public const int MajorityPoints = 300;
    public const int StarPoints = 100;

    public static readonly GameSetting[] Tunables =
    [
        new("prompts", "Prompts", (int)PromptCount, 3, 10),
        new("seconds", "Seconds to vote", (int)VoteSeconds, 8, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private List<Content.ContentItem> _prompts = [];
    private int _index = -1;
    private readonly Dictionary<Guid, Guid> _votes = [];
    private List<Guid> _winners = [];

    public override GameInfo Info { get; } = new(
        GameId, "Naughty or Nice", "📜", "Santa's list, written by you.",
        [
            "Santa needs help with his list!",
            "Vote for the person in the room who best fits each description.",
            "Score by voting with the crowd. Top pick earns a little bonus too.",
        ],
        MinPlayers: 3, ApproxMinutes: 3);

    public override void Start()
    {
        _prompts = Ctx.DrawContent(GameId, Setting("prompts")).ToList();
        Next();
    }

    private void Next()
    {
        _index++;
        _votes.Clear();
        _winners = [];
        if (_index >= _prompts.Count) { Finish(); return; }
        SetPhase("vote", Setting("seconds"));
        Ctx.Cue("question");
    }

    private bool CanVoteForSelf => Ctx.Players.Count < 3;

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "vote" || Phase != "vote") return;
        var target = GetGuid(data, "playerId");
        if (target is null || Ctx.Players.All(p => p.Id != target)) return;
        if (target == player.Id && !CanVoteForSelf) return;
        var first = !_votes.ContainsKey(player.Id);
        _votes[player.Id] = target.Value; // changing your vote is allowed until time runs out
        if (first) Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _votes.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "vote") Reveal();
        else Next();
    }

    private void Reveal()
    {
        var tally = _votes.Values.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
        if (tally.Count > 0)
        {
            var max = tally.Values.Max();
            _winners = tally.Where(kv => kv.Value == max).Select(kv => kv.Key).ToList();
            foreach (var (voter, target) in _votes)
            {
                var p = Ctx.Players.First(x => x.Id == voter);
                if (_winners.Contains(target)) Ctx.Award(p, MajorityPoints, "with-the-crowd");
            }
            foreach (var w in _winners) Ctx.Award(Ctx.Players.First(x => x.Id == w), StarPoints, "top-of-the-list");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("drumroll");
    }

    private string Theme => _prompts[_index].Tags.Contains("naughty") ? "naughty" : "nice";

    public override object HostView()
    {
        if (_index < 0 || _index >= _prompts.Count) return new { };
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _prompts.Count,
            prompt = _prompts[_index].Prompt,
            theme = Theme,
            voted = _votes.Keys,
            tally = revealing
                ? Ctx.Players.Select(p => new
                {
                    player = Who(p),
                    votes = _votes.Values.Count(v => v == p.Id),
                    voters = _votes.Where(kv => kv.Value == p.Id).Select(kv => kv.Key),
                }).OrderByDescending(x => x.votes)
                : null,
            winners = revealing ? _winners : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _prompts.Count) return new { };
        var revealing = Phase == "reveal";
        _votes.TryGetValue(player.Id, out var mine);
        return new
        {
            index = _index,
            total = _prompts.Count,
            prompt = _prompts[_index].Prompt,
            theme = Theme,
            candidates = Ctx.Players.Where(p => CanVoteForSelf || p.Id != player.Id).Select(Who),
            myVote = _votes.ContainsKey(player.Id) ? mine : (Guid?)null,
            withCrowd = revealing && _votes.ContainsKey(player.Id) && _winners.Contains(mine),
            iAmTop = revealing && _winners.Contains(player.Id),
        };
    }
}
