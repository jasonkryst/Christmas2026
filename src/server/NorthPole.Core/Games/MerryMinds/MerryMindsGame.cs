using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;
using NorthPole.Core.Text;

namespace NorthPole.Core.Games.MerryMinds;

/// <summary>
/// Think like the herd. "Name something you hang on a tree" — score by matching everyone else.
/// Content: Prompt = the category. Alternates/Answer unused.
/// Scoring: in the biggest group = 400; in any other group of 2+ = 150; alone = 0 ("lonely elf").
/// </summary>
public sealed class MerryMindsGame : GameModule
{
    public const string GameId = "merry-minds";
    public const int PromptCount = 4;
    public const double AnswerSeconds = 25;
    public const double RevealSeconds = 11;
    public const int HerdPoints = 400;
    public const int PackPoints = 150;

    public static readonly GameSetting[] Tunables =
    [
        new("prompts", "Prompts", (int)PromptCount, 2, 8),
        new("seconds", "Seconds to answer", (int)AnswerSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed class Group
    {
        public required string Label { get; set; }
        public List<Guid> Members { get; } = [];
    }

    private List<ContentItem> _prompts = [];
    private int _index = -1;
    private readonly Dictionary<Guid, string> _answers = [];
    private List<Group> _groups = [];

    public override GameInfo Info { get; } = new(
        GameId, "Merry Minds", "🧠", "Great elves think alike.",
        [
            "You'll get a category like \"Name a Christmas cookie\".",
            "Type what you think EVERYONE ELSE will say.",
            "Match the biggest crowd for big points. Lonely answers score nothing!",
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
        _answers.Clear();
        _groups = [];
        if (_index >= _prompts.Count) { Finish(); return; }
        SetPhase("answer", Setting("seconds"));
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "answer" || Phase != "answer") return;
        var text = GetString(data, "text", 30);
        if (string.IsNullOrWhiteSpace(text) || AnswerMatcher.Normalize(text).Length == 0) return;
        var first = !_answers.ContainsKey(player.Id);
        _answers[player.Id] = text;
        if (first) Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _answers.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "answer") Reveal();
        else Next();
    }

    internal static List<(string Label, List<Guid> Members)> GroupAnswers(IReadOnlyDictionary<Guid, string> answers)
    {
        var groups = new List<Group>();
        foreach (var (player, text) in answers)
        {
            var g = groups.FirstOrDefault(x => AnswerMatcher.AreSimilar(x.Label, text));
            if (g is null) groups.Add(g = new Group { Label = text });
            g.Members.Add(player);
        }
        return groups.OrderByDescending(g => g.Members.Count).Select(g => (Pretty(g.Label), g.Members)).ToList();
    }

    private static string Pretty(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    private void Reveal()
    {
        _groups = GroupAnswers(_answers).Select(t =>
        {
            var g = new Group { Label = t.Label };
            g.Members.AddRange(t.Members);
            return g;
        }).ToList();
        var biggest = _groups.Count == 0 ? 0 : _groups.Max(g => g.Members.Count);
        foreach (var g in _groups.Where(g => g.Members.Count >= 2))
        {
            var pts = g.Members.Count == biggest ? HerdPoints : PackPoints;
            foreach (var m in g.Members) Ctx.Award(Ctx.Players.First(p => p.Id == m), pts, pts == HerdPoints ? "herd" : "pack");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("drumroll");
    }

    public override object HostView()
    {
        if (_index < 0 || _index >= _prompts.Count) return new { };
        var revealing = Phase == "reveal";
        var biggest = _groups.Count == 0 ? 0 : _groups.Max(g => g.Members.Count);
        return new
        {
            index = _index,
            total = _prompts.Count,
            prompt = _prompts[_index].Prompt,
            answered = _answers.Keys,
            groups = revealing
                ? _groups.Select(g => new
                {
                    label = g.Label,
                    members = g.Members.Select(m => Who(Ctx.Players.First(p => p.Id == m))),
                    isHerd = g.Members.Count == biggest && biggest >= 2,
                })
                : null,
        };
    }

    public override object PlayerView(Player player)
    {
        if (_index < 0 || _index >= _prompts.Count) return new { };
        var revealing = Phase == "reveal";
        var mine = _groups.FirstOrDefault(g => g.Members.Contains(player.Id));
        var biggest = _groups.Count == 0 ? 0 : _groups.Max(g => g.Members.Count);
        return new
        {
            index = _index,
            total = _prompts.Count,
            prompt = _prompts[_index].Prompt,
            myAnswer = _answers.GetValueOrDefault(player.Id),
            matched = revealing && mine is not null ? mine.Members.Count - 1 : 0,
            inHerd = revealing && mine is not null && mine.Members.Count == biggest && biggest >= 2,
        };
    }
}
