using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;
using NorthPole.Core.Text;

namespace NorthPole.Core.Games.SketchySanta;

/// <summary>
/// Draw-and-guess. The artist draws on their phone; the drawing appears live on the TV;
/// everyone else types guesses.
/// Content: Prompt = thing to draw, Alternates = other accepted guesses.
/// Scoring: guesser 200 + up to 400 for speed (+100 if first); artist +100 per correct guesser.
/// Strokes flow to the TV as ephemeral "draw" events; the full drawing is available via
/// <see cref="Query"/> for a TV that (re)connects mid-drawing.
/// </summary>
public sealed class SketchySantaGame : GameModule
{
    public const string GameId = "sketchy-santa";
    public const int MaxTurns = 4;
    public const double ChooseSeconds = 12;
    public const double DrawSeconds = 75;
    public const double RevealSeconds = 7;
    public const int GuessBase = 200;
    public const int GuessSpeed = 400;
    public const int FirstBonus = 100;
    public const int ArtistPerGuess = 100;
    public const int MaxPointsPerStroke = 400;
    public const int MaxStrokes = 600;
    public static readonly TimeSpan GuessCooldown = TimeSpan.FromMilliseconds(600);

    public static readonly IReadOnlyList<string> Palette =
        ["#1b1b1b", "#d62828", "#2a9d47", "#1d6fd6", "#f4c430", "#8b4513", "#ff8fb1", "#ffffff"];

    public static readonly GameSetting[] Tunables =
    [
        new("turns", "Artists (at most one per player)", (int)MaxTurns, 1, 10),
        new("seconds", "Seconds to draw", (int)DrawSeconds, 30, 150, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed class Stroke
    {
        public required int Id { get; init; }
        public required string Color { get; init; }
        public required int Width { get; init; }
        public List<int> Points { get; } = [];
    }

    private sealed record Guess(Guid PlayerId, string Text, bool Correct);

    private List<Player> _artists = [];
    private List<ContentItem> _pool = [];
    private int _turn = -1;
    private ContentItem[] _choices = [];
    private ContentItem? _word;
    private DateTimeOffset _drawStart;
    private readonly List<Stroke> _strokes = [];
    private readonly Dictionary<Guid, int> _solvedPoints = [];
    private readonly List<Guess> _feed = [];
    private readonly Dictionary<Guid, DateTimeOffset> _lastGuess = [];
    private readonly Dictionary<Guid, string> _feedback = [];

    public override GameInfo Info { get; } = new(
        GameId, "Sketchy Santa", "🎨", "Masterpieces, mostly.",
        [
            "One elf secretly picks something to draw — on their phone.",
            "The drawing appears live on the TV. Everyone else types guesses!",
            "Guess fast for more points. Artists score for every correct guess.",
        ],
        MinPlayers: 2, ApproxMinutes: 6);

    private Player? Artist => _turn >= 0 && _turn < _artists.Count ? _artists[_turn] : null;

    public override void Start()
    {
        _artists = Ctx.Players.OrderBy(_ => Ctx.Random.Next()).Take(Math.Min(Setting("turns"), Ctx.Players.Count)).ToList();
        _pool = Ctx.DrawContent(GameId, _artists.Count * 2).ToList();
        NextTurn();
    }

    private void NextTurn()
    {
        _turn++;
        _strokes.Clear();
        _solvedPoints.Clear();
        _feed.Clear();
        _feedback.Clear();
        _word = null;
        if (Artist is null || _pool.Count == 0) { Finish(); return; }
        _choices = _pool.Skip(_turn * 2).Take(2).ToArray();
        if (_choices.Length == 0) _choices = [_pool[Ctx.Random.Next(_pool.Count)]];
        SetPhase("choose", ChooseSeconds);
        Ctx.HostEvent("draw", new { t = "clear" });
        Ctx.Cue("question");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        var isArtist = player.Id == Artist?.Id;
        switch (action)
        {
            case "choose" when isArtist && Phase == "choose":
                var i = GetInt(data, "index") ?? 0;
                BeginDrawing(_choices[Math.Clamp(i, 0, _choices.Length - 1)]);
                break;
            case "stroke" when isArtist && Phase == "draw":
                AddStroke(data);
                break;
            case "undo" when isArtist && Phase == "draw" && _strokes.Count > 0:
                _strokes.RemoveAt(_strokes.Count - 1);
                Ctx.HostEvent("draw", new { t = "undo" });
                break;
            case "clear" when isArtist && Phase == "draw":
                _strokes.Clear();
                Ctx.HostEvent("draw", new { t = "clear" });
                break;
            case "guess" when !isArtist && Phase == "draw":
                SubmitGuess(player, GetString(data, "text", 40));
                break;
        }
    }

    private void BeginDrawing(ContentItem word)
    {
        _word = word;
        _drawStart = Ctx.Now;
        SetPhase("draw", Setting("seconds"));
        Ctx.Cue("go");
    }

    /// <summary>
    /// data: { id: int, c: "#hex", w: 2..40, p: [x,y,x,y,...] } in 0..1000 canvas units.
    /// Sending an existing id appends points to that stroke.
    /// </summary>
    private void AddStroke(JsonElement data)
    {
        var id = GetInt(data, "id");
        if (id is null || data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("p", out var p) || p.ValueKind != JsonValueKind.Array) return;
        var stroke = _strokes.FirstOrDefault(s => s.Id == id);
        if (stroke is null)
        {
            if (_strokes.Count >= MaxStrokes) return;
            var color = GetString(data, "c", 9) ?? Palette[0];
            if (!Palette.Contains(color)) color = Palette[0];
            stroke = new Stroke { Id = id.Value, Color = color, Width = Math.Clamp(GetInt(data, "w") ?? 8, 2, 40) };
            _strokes.Add(stroke);
        }
        var added = new List<int>();
        foreach (var v in p.EnumerateArray().Take(MaxPointsPerStroke))
        {
            if (!v.TryGetInt32(out var n)) return;
            added.Add(Math.Clamp(n, 0, 1000));
        }
        if (added.Count % 2 == 1) added.RemoveAt(added.Count - 1);
        if (stroke.Points.Count + added.Count > 4000) return;
        stroke.Points.AddRange(added);
        Ctx.HostEvent("draw", new { t = "seg", id = stroke.Id, c = stroke.Color, w = stroke.Width, p = added });
    }

    private void SubmitGuess(Player player, string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || _word is null || _solvedPoints.ContainsKey(player.Id)) return;
        if (_lastGuess.TryGetValue(player.Id, out var last) && Ctx.Now - last < GuessCooldown) return;
        _lastGuess[player.Id] = Ctx.Now;

        var accepted = _word.Alternates.Prepend(_word.Prompt).ToList();
        if (AnswerMatcher.IsMatch(text, accepted))
        {
            var window = Setting("seconds") * Ctx.TimeScale;
            var speed = Math.Clamp(1 - (Ctx.Now - _drawStart).TotalSeconds / window, 0, 1);
            var pts = GuessBase + (int)Math.Round(GuessSpeed * speed / 10) * 10 + (_solvedPoints.Count == 0 ? FirstBonus : 0);
            _solvedPoints[player.Id] = pts;
            Ctx.Award(player, pts, "guessed-drawing");
            Ctx.Award(Artist!, ArtistPerGuess, "drawing-guessed");
            _feed.Add(new Guess(player.Id, "", true));
            _feedback[player.Id] = "correct";
            Ctx.Cue("correct");
            Ctx.MarkDirty();
            var guessers = Ctx.ConnectedPlayers.Where(p => p.Id != Artist!.Id).ToList();
            if (guessers.Count > 0 && guessers.All(p => _solvedPoints.ContainsKey(p.Id))) EndPhaseEarly();
            return;
        }

        if (AnswerMatcher.IsClose(text, accepted))
        {
            _feedback[player.Id] = "close";
        }
        else
        {
            _feedback[player.Id] = "wrong";
            _feed.Add(new Guess(player.Id, text, false));
            if (_feed.Count > 30) _feed.RemoveAt(0);
        }
        Ctx.MarkDirty();
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "choose": BeginDrawing(_choices[Ctx.Random.Next(_choices.Length)]); break;
            case "draw": SetPhaseExact("reveal", RevealSeconds); Ctx.Cue("reveal"); break;
            default: NextTurn(); break;
        }
    }

    /// <summary>The whole drawing, for a TV joining mid-turn.</summary>
    public override object? Query(string what) => what == "strokes"
        ? _strokes.Select(s => new { id = s.Id, c = s.Color, w = s.Width, p = s.Points }).ToList()
        : null;

    public override object HostView()
    {
        var artist = Artist;
        return new
        {
            turn = _turn,
            turns = _artists.Count,
            artist = artist is null ? null : Who(artist),
            strokeCount = _strokes.Count,
            wordLength = Phase == "draw" ? _word?.Prompt.Length : null,
            hint = Phase == "draw" && _word is not null ? Hint(_word.Prompt) : null,
            word = Phase == "reveal" ? _word?.Prompt : null,
            solved = _solvedPoints.Select(kv => new { player = Who(Ctx.Players.First(p => p.Id == kv.Key)), points = kv.Value }),
            feed = _feed.TakeLast(8).Select(g => new { player = Who(Ctx.Players.First(p => p.Id == g.PlayerId)), text = g.Text, correct = g.Correct }),
            palette = Palette,
        };
    }

    /// <summary>"_ _ _ _ _ _ _" with spaces preserved: tells guessers the word shape.</summary>
    private static string Hint(string word) =>
        string.Join(' ', word.Select(c => char.IsLetterOrDigit(c) ? '_' : c == ' ' ? ' ' : c)).Replace("   ", "  ");

    public override object PlayerView(Player player)
    {
        var isArtist = player.Id == Artist?.Id;
        return new
        {
            turn = _turn,
            turns = _artists.Count,
            role = isArtist ? "artist" : "guesser",
            artist = Artist is null ? null : Who(Artist),
            choices = isArtist && Phase == "choose" ? _choices.Select(c => c.Prompt) : null,
            word = (isArtist && Phase == "draw") || Phase == "reveal" ? _word?.Prompt : null,
            hint = !isArtist && Phase == "draw" && _word is not null ? Hint(_word.Prompt) : null,
            solved = _solvedPoints.ContainsKey(player.Id),
            points = _solvedPoints.GetValueOrDefault(player.Id),
            feedback = _feedback.GetValueOrDefault(player.Id),
            solvedCount = _solvedPoints.Count,
            palette = isArtist ? Palette : null,
        };
    }
}
