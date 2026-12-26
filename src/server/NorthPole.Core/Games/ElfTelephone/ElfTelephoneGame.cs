using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;
using NorthPole.Core.Text;

namespace NorthPole.Core.Games.ElfTelephone;

/// <summary>
/// Draw → guess → draw → guess, passed around the room like a game of telephone. Every player
/// starts a chain with a secret Christmas word (borrowed from Sketchy Santa's word list), draws it,
/// and passes it on; the next elf guesses the drawing, the next draws that guess, and so on. The
/// reveal walks each chain on the TV, from the word to whatever it turned into.
/// Scoring: a guess that matches what the drawer was drawing earns both of them points
/// ("guessed-drawing" / "drawing-guessed"), and a chain that survives intact pays everyone in it.
/// </summary>
public sealed class ElfTelephoneGame : GameModule
{
    public const string GameId = "elf-telephone";
    public const string WordSource = "sketchy-santa";
    public const double DrawSeconds = 70;
    public const double GuessSeconds = 30;
    public const int MaxGuessLength = 40;
    public const int MaxStrokes = 300;
    public const int MaxPointsPerDrawing = 5000;   // numbers, i.e. 2,500 x/y pairs
    public const double RevealLead = 1.5;       // seconds before the first card
    public const double RevealStep = 2.6;       // seconds between cards (the TV animates on the same beat)
    public static double RevealSecondsFor(int entries) => RevealLead + RevealStep * entries + 2;
    public const int MatchPoints = 150;
    public const int PerfectPoints = 150;
    public static readonly string[] Palette = ["#1d1d1d", "#c8102e", "#1f7a3a", "#1e5bb8", "#f2b53a", "#8b4a2b", "#ffffff"];

    public static readonly GameSetting[] Tunables =
    [
        new("draw", "Seconds to draw", (int)DrawSeconds, 30, 150, "s"),
        new("guess", "Seconds to guess", (int)GuessSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record DrawStroke(string C, int W, int[] P);

    private sealed class Entry
    {
        public required string Kind { get; init; }          // prompt | drawing | guess
        public Guid? By { get; init; }
        public string? Text { get; set; }
        public List<DrawStroke> Strokes { get; } = [];
        public bool Done { get; set; }
        public int PointCount { get; set; }
    }

    private sealed class Chain
    {
        public required ContentItem Word { get; init; }
        public List<Entry> Entries { get; } = [];
    }

    private List<Player> _order = [];
    private List<Chain> _chains = [];
    private int _steps;
    private int _step = -1;
    private int _revealIndex = -1;

    public override GameInfo Info { get; } = new(
        GameId, "Elf Telephone", "📞", "Draw it, guess it, pass it on. What could go wrong?",
        [
            "You get a secret Christmas word. Draw it on your phone!",
            "Your drawing goes to the next elf, who guesses what it is. Their guess gets drawn by the next elf…",
            "Then watch on the TV as every chain goes gloriously wrong.",
        ],
        MinPlayers: 3, ApproxMinutes: 7, UsesContent: false);

    public override void Start()
    {
        _order = Ctx.ConnectedPlayers.OrderBy(p => p.JoinOrder).ToList();
        var n = _order.Count;
        _steps = n >= 4 ? 4 : 2;   // always end on a guess; never loop back to the chain's owner
        var words = Ctx.DrawContent(WordSource, n).ToList();
        if (words.Count == 0 || n < 3) { Finish(); return; }
        _chains = Enumerable.Range(0, n).Select(i =>
        {
            var c = new Chain { Word = words[i % words.Count] };
            c.Entries.Add(new Entry { Kind = "prompt", Text = c.Word.Prompt, Done = true });
            return c;
        }).ToList();
        NextStep();
    }

    private static bool IsDrawStep(int step) => step % 2 == 0;

    /// <summary>In step k, the player at seat i works on chain (i - k) mod n.</summary>
    private int ChainFor(int seat, int step) => ((seat - step) % _order.Count + _order.Count) % _order.Count;

    private Entry? MyEntry(Player player)
    {
        var seat = _order.FindIndex(p => p.Id == player.Id);
        if (seat < 0 || _step < 0 || _step >= _steps) return null;
        return _chains[ChainFor(seat, _step)].Entries[_step + 1];
    }

    /// <summary>What a player has to work from this step: a word/guess to draw, or a drawing to guess.</summary>
    private Entry? SourceFor(Player player)
    {
        var seat = _order.FindIndex(p => p.Id == player.Id);
        if (seat < 0 || _step < 0 || _step >= _steps) return null;
        return _chains[ChainFor(seat, _step)].Entries[_step];
    }

    private void NextStep()
    {
        _step++;
        if (_step >= _steps) { _revealIndex = -1; NextReveal(); return; }
        var draw = IsDrawStep(_step);
        for (var seat = 0; seat < _order.Count; seat++)
            _chains[ChainFor(seat, _step)].Entries.Add(new Entry { Kind = draw ? "drawing" : "guess", By = _order[seat].Id });
        SetPhase(draw ? "draw" : "guess", draw ? Setting("draw") : Setting("guess"));
        Ctx.Cue(draw ? "go" : "question");
    }

    private void NextReveal()
    {
        _revealIndex++;
        if (_revealIndex >= _chains.Count) { Finish(); return; }
        var chain = _chains[_revealIndex];
        ScoreChain(chain);
        SetPhaseExact("reveal", RevealSecondsFor(chain.Entries.Count));
        Ctx.Cue("reveal");
    }

    private void ScoreChain(Chain chain)
    {
        var e = chain.Entries;
        for (var k = 2; k < e.Count; k += 2)   // each guess vs the text its drawing was drawn from
        {
            var source = e[k - 2];
            var accepted = k == 2 ? chain.Word.Alternates.Prepend(chain.Word.Prompt) : [source.Text];
            if (e[k].Text is null || !AnswerMatcher.IsMatch(e[k].Text, accepted)) continue;
            if (Find(e[k].By) is { } guesser) Ctx.Award(guesser, MatchPoints, "guessed-drawing");
            if (Find(e[k - 1].By) is { } drawer && e[k - 1].Strokes.Count > 0) Ctx.Award(drawer, MatchPoints, "drawing-guessed");
        }
        if (e[^1].Text is { } last && AnswerMatcher.IsMatch(last, chain.Word.Alternates.Prepend(chain.Word.Prompt)))
            foreach (var who in e.Skip(1).Select(x => Find(x.By)).OfType<Player>())
                Ctx.Award(who, PerfectPoints, "telephone-perfect");
    }

    private Player? Find(Guid? id) => id is null ? null : Ctx.Players.FirstOrDefault(p => p.Id == id);

    public override void OnAction(Player player, string action, JsonElement data)
    {
        var entry = MyEntry(player);
        if (entry is null || entry.Done) return;
        switch (action)
        {
            case "stroke" when Phase == "draw":
                AddStroke(entry, data);
                break;
            case "undo" when Phase == "draw" && entry.Strokes.Count > 0:
                entry.PointCount -= entry.Strokes[^1].P.Length;
                entry.Strokes.RemoveAt(entry.Strokes.Count - 1);
                break;
            case "clear" when Phase == "draw":
                entry.Strokes.Clear();
                entry.PointCount = 0;
                break;
            case "done" when Phase == "draw":
                entry.Done = true;
                Ctx.Cue("lock");
                Ctx.MarkDirty();
                break;
            case "guess" when Phase == "guess":
                var text = GetString(data, "text", MaxGuessLength)?.Trim();
                if (string.IsNullOrWhiteSpace(text)) return;
                entry.Text = text;
                entry.Done = true;
                Ctx.Cue("lock");
                Ctx.MarkDirty();
                break;
            default:
                return;
        }
        if (Ctx.ConnectedPlayers.All(p => MyEntry(p) is not { Done: false })) EndPhaseEarly();
    }

    /// <summary>data: { c: "#hex", w: 2..40, p: [x,y,x,y,…] } in 0..1000 canvas units. One whole stroke per call.</summary>
    private static void AddStroke(Entry entry, JsonElement data)
    {
        if (entry.Strokes.Count >= MaxStrokes || data.ValueKind != JsonValueKind.Object) return;
        if (!data.TryGetProperty("p", out var p) || p.ValueKind != JsonValueKind.Array) return;
        var points = new List<int>();
        foreach (var v in p.EnumerateArray())
        {
            if (!v.TryGetInt32(out var n)) return;
            points.Add(Math.Clamp(n, 0, 1000));
        }
        if (points.Count % 2 == 1) points.RemoveAt(points.Count - 1);
        if (points.Count < 2 || entry.PointCount + points.Count > MaxPointsPerDrawing) return;
        var color = GetString(data, "c", 9);
        if (color is null || !Palette.Contains(color)) color = Palette[0];
        var width = Math.Clamp(GetInt(data, "w") ?? 8, 2, 40);
        entry.Strokes.Add(new DrawStroke(color, width, points.ToArray()));
        entry.PointCount += points.Count;
    }

    protected override void OnPhaseTimeout()
    {
        if (Phase == "reveal") { NextReveal(); return; }
        // Time's up: whatever's on the page is final. Missing guesses become a shrug.
        foreach (var c in _chains)
        {
            var e = c.Entries[^1];
            if (e.Kind == "guess" && string.IsNullOrWhiteSpace(e.Text)) e.Text = "🤷";
            e.Done = true;
        }
        NextStep();
    }

    private object Who(Guid? id) => Find(id) is { } p ? Who(p) : new { id = Guid.Empty, name = Ctx.Word("someone"), avatar = "elf" };

    private static object Strokes(Entry e) => e.Strokes.Select(s => new { c = s.C, w = s.W, p = s.P });

    public override object HostView()
    {
        if (Phase == "reveal" && _revealIndex >= 0 && _revealIndex < _chains.Count)
        {
            var chain = _chains[_revealIndex];
            return new
            {
                chain = _revealIndex,
                chains = _chains.Count,
                lead = RevealLead,
                beat = RevealStep,
                owner = Who(chain.Entries.Count > 1 ? chain.Entries[1].By : null),
                perfect = chain.Entries[^1].Text is { } last && AnswerMatcher.IsMatch(last, chain.Word.Alternates.Prepend(chain.Word.Prompt)),
                entries = chain.Entries.Select(e => new
                {
                    kind = e.Kind,
                    by = e.By is null ? null : Who(e.By),
                    text = e.Text,
                    strokes = e.Kind == "drawing" ? Strokes(e) : null,
                }),
            };
        }
        if (_step < 0 || _step >= _steps) return new { };
        return new
        {
            step = _step,
            steps = _steps,
            done = _chains.Select(c => c.Entries[^1]).Where(e => e.Done && e.By is not null).Select(e => e.By),
        };
    }

    public override object PlayerView(Player player)
    {
        if (Phase == "reveal")
        {
            var chain = _revealIndex >= 0 && _revealIndex < _chains.Count ? _chains[_revealIndex] : null;
            return new { reveal = true, mine = chain is not null && chain.Entries.Count > 1 && chain.Entries[1].By == player.Id };
        }
        var mine = MyEntry(player);
        var source = SourceFor(player);
        if (mine is null || source is null) return new { spectating = true, step = _step, steps = _steps };
        return new
        {
            step = _step,
            steps = _steps,
            palette = Palette,
            done = mine.Done,
            // Drawers see the word (or the previous guess); guessers see the previous drawing.
            text = source.Kind == "drawing" ? null : source.Text,
            sourceBy = source.By is null ? null : Who(source.By),
            strokes = source.Kind == "drawing" ? Strokes(source) : null,
            myStrokes = mine.Kind == "drawing" ? Strokes(mine) : null,   // so a reloaded phone gets its drawing back
            myGuess = mine.Kind == "guess" ? mine.Text : null,
        };
    }
}
