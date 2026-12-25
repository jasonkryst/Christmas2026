using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.ReindeerQuiz;

/// <summary>
/// Speed multiple choice. Content: Prompt = question (or emoji puzzle when tagged "emoji"),
/// Answer = correct choice, Alternates = wrong choices (3+), Note = fun fact shown at reveal.
/// Scoring: correct = 500 + up to 500 for speed.
/// </summary>
public sealed class ReindeerQuizGame : GameModule
{
    public const string GameId = "reindeer-quiz";
    public const int QuestionCount = 7;
    public const double QuestionSeconds = 15;
    public const double RevealSeconds = 6;
    public const int BasePoints = 500;
    public const int SpeedPoints = 500;

    public static readonly GameSetting[] Tunables =
    [
        new("questions", "Questions", (int)QuestionCount, 3, 15),
        new("seconds", "Seconds per question", (int)QuestionSeconds, 8, 40, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Question(ContentItem Item, string[] Choices, int Correct);
    private sealed record Answer(int Choice, DateTimeOffset At, int Points);

    private List<Question> _questions = [];
    private int _index = -1;
    private DateTimeOffset _askedAt;
    private readonly Dictionary<Guid, Answer> _answers = [];

    public override GameInfo Info { get; } = new(
        GameId, "Reindeer Quiz", "🦌", "Fast fingers, festive facts.",
        [
            "A question pops up on the TV.",
            "Tap the matching answer on your phone — fast!",
            "Right answers score more the quicker you are.",
        ],
        MinPlayers: 1, ApproxMinutes: 3);

    public override void Start()
    {
        _questions = Ctx.DrawContent(GameId, Setting("questions"))
            .Where(i => i.Answer is not null && i.Alternates.Count >= 1)
            .Select(BuildQuestion)
            .ToList();
        Next();
    }

    private Question BuildQuestion(ContentItem item)
    {
        var wrong = item.Alternates.OrderBy(_ => Ctx.Random.Next()).Take(3);
        var choices = wrong.Append(item.Answer!).OrderBy(_ => Ctx.Random.Next()).ToArray();
        return new Question(item, choices, Array.IndexOf(choices, item.Answer));
    }

    private void Next()
    {
        _index++;
        _answers.Clear();
        if (_index >= _questions.Count) { Finish(); return; }
        _askedAt = Ctx.Now;
        SetPhase("question", Setting("seconds"));
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "answer" || Phase != "question" || _answers.ContainsKey(player.Id)) return;
        var choice = GetInt(data, "choice");
        var q = _questions[_index];
        if (choice is null || choice < 0 || choice >= q.Choices.Length) return;
        _answers[player.Id] = new Answer(choice.Value, Ctx.Now, 0);
        Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _answers.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "question") Reveal();
        else Next();
    }

    private void Reveal()
    {
        var q = _questions[_index];
        var window = Math.Max(1, (Setting("seconds") * Ctx.TimeScale));
        foreach (var p in Ctx.Players)
        {
            if (!_answers.TryGetValue(p.Id, out var a) || a.Choice != q.Correct) continue;
            var elapsed = (a.At - _askedAt).TotalSeconds;
            var speed = Math.Clamp(1 - elapsed / window, 0, 1);
            var points = BasePoints + (int)Math.Round(SpeedPoints * speed / 10) * 10;
            _answers[p.Id] = a with { Points = points };
            Ctx.Award(p, points, "quiz-correct");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue("reveal");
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
            isEmoji = q.Item.Tags.Contains("emoji"),
            category = q.Item.Tags.FirstOrDefault(),
            choices = q.Choices,
            answered = _answers.Keys,
            correct = revealing ? q.Correct : (int?)null,
            note = revealing ? q.Item.Note : null,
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
        if (_index < 0 || _index >= _questions.Count) return new { };
        var q = _questions[_index];
        _answers.TryGetValue(player.Id, out var mine);
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _questions.Count,
            choices = q.Choices,
            isEmoji = q.Item.Tags.Contains("emoji"),
            myChoice = mine?.Choice,
            correct = revealing ? q.Correct : (int?)null,
            points = revealing ? mine?.Points ?? 0 : 0,
        };
    }
}
