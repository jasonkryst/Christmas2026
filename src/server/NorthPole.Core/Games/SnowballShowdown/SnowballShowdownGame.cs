using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.SnowballShowdown;

/// <summary>
/// Button-mash race to roll the biggest snowman — but when the sun comes out, STOP!
/// Taps while the sun is shining melt your snowball. No content needed.
/// Scoring per heat by size rank: 400/300/200/150/100, +50 for anyone who rolled at all.
/// </summary>
public sealed class SnowballShowdownGame : GameModule
{
    public const string GameId = "snowball-showdown";
    public const int Heats = 3;
    public const double CountdownSeconds = 3.5;
    public const double RollSeconds = 13;
    public const double HeatResultSeconds = 6;
    public const double TapsPerSecond = 15;   // humanly-possible ceiling; stops auto-clickers
    public const double BurstCapacity = 20;
    public const int MeltPerTap = 3;
    public static readonly TimeSpan SunGrace = TimeSpan.FromMilliseconds(350);
    public static readonly int[] RankPoints = [400, 300, 200, 150, 100];
    public const int ParticipationPoints = 50;

    public static readonly GameSetting[] Tunables =
    [
        new("heats", "Heats", (int)Heats, 1, 5),
        new("seconds", "Seconds per heat", (int)RollSeconds, 6, 30, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed class Roller
    {
        public int Size;
        public int Melted;
        public double Tokens = BurstCapacity;
        public DateTimeOffset LastRefill;
    }

    private sealed record Sun(DateTimeOffset Start, DateTimeOffset End);

    private int _heat;
    private DateTimeOffset _rollStart;
    private readonly Dictionary<Guid, Roller> _rollers = [];
    private readonly List<Sun> _suns = [];
    private bool _sunWasOut;
    private List<(Guid Id, int Size, int Points)> _heatResults = [];

    public override GameInfo Info { get; } = new(
        GameId, "Snowball Showdown", "⛄", "Roll fast. Freeze faster.",
        [
            "Tap your phone as fast as you can to roll a giant snowball.",
            "But when the SUN comes out — hands off! Tapping in the sun melts your snow.",
            "Biggest snowman each heat wins.",
        ],
        MinPlayers: 1, ApproxMinutes: 2, UsesContent: false);

    public override void Start()
    {
        _heat = 0;
        BeginCountdown();
    }

    private void BeginCountdown()
    {
        _heat++;
        _rollers.Clear();
        _suns.Clear();
        _heatResults = [];
        foreach (var p in Ctx.Players) _rollers[p.Id] = new Roller();
        SetPhaseExact("countdown", CountdownSeconds);
        Ctx.Cue("countdown");
    }

    private void BeginRoll()
    {
        _rollStart = Ctx.Now;
        foreach (var r in _rollers.Values) r.LastRefill = _rollStart;
        PlanSuns();
        _sunWasOut = false;
        SetPhaseExact("roll", Setting("seconds"));
        Ctx.Cue("go");
    }

    /// <summary>Heat 1 has no sun (learn the controls); later heats get 1–3 surprise suns.</summary>
    private void PlanSuns()
    {
        if (_heat == 1) return;
        var count = _heat == 2 ? 1 + Ctx.Random.Next(2) : 2 + Ctx.Random.Next(2);
        var t = 2.0 + Ctx.Random.NextDouble() * 2;
        for (var i = 0; i < count && t < Setting("seconds") - 1.5; i++)
        {
            var len = 1.2 + Ctx.Random.NextDouble() * 1.3;
            _suns.Add(new Sun(_rollStart.AddSeconds(t), _rollStart.AddSeconds(t + len)));
            t += len + 2 + Ctx.Random.NextDouble() * 2.5;
        }
    }

    private Sun? SunAt(DateTimeOffset t) => _suns.FirstOrDefault(s => t >= s.Start && t < s.End);

    public bool SunIsOut => Phase == "roll" && SunAt(Ctx.Now) is not null;

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "tap" || Phase != "roll" || !_rollers.TryGetValue(player.Id, out var r)) return;
        var n = Math.Clamp(GetInt(data, "n") ?? 1, 1, 30);

        // Token bucket: refill, then spend.
        var now = Ctx.Now;
        r.Tokens = Math.Min(BurstCapacity, r.Tokens + (now - r.LastRefill).TotalSeconds * TapsPerSecond);
        r.LastRefill = now;
        var allowed = (int)Math.Min(n, Math.Floor(r.Tokens));
        if (allowed <= 0) return;
        r.Tokens -= allowed;

        var sun = SunAt(now);
        if (sun is not null && now - sun.Start > SunGrace)
        {
            var melt = Math.Min(r.Size, allowed * MeltPerTap);
            r.Size -= melt;
            r.Melted += melt;
            if (melt > 0) Ctx.Cue("melt");
        }
        else
        {
            r.Size += allowed;
        }
        Ctx.MarkDirty();
    }

    protected override void OnTick()
    {
        var out_ = SunIsOut;
        if (out_ != _sunWasOut)
        {
            _sunWasOut = out_;
            Ctx.Cue(out_ ? "sun" : "unsun");
            Ctx.MarkDirty();
        }
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "countdown": BeginRoll(); break;
            case "roll": ScoreHeat(); break;
            default:
                if (_heat >= Setting("heats")) Finish();
                else BeginCountdown();
                break;
        }
    }

    private void ScoreHeat()
    {
        var ordered = _rollers.OrderByDescending(kv => kv.Value.Size).ToList();
        var results = new List<(Guid, int, int)>();
        var rank = 0;
        int? last = null;
        for (var i = 0; i < ordered.Count; i++)
        {
            var (id, r) = (ordered[i].Key, ordered[i].Value);
            if (last != r.Size) rank = i + 1;
            last = r.Size;
            var pts = r.Size > 0 ? (rank <= RankPoints.Length ? RankPoints[rank - 1] : 0) + ParticipationPoints : 0;
            results.Add((id, r.Size, pts));
            Ctx.Award(Ctx.Players.First(p => p.Id == id), pts, "snowball");
        }
        _heatResults = results;
        SetPhaseExact("heat-results", HeatResultSeconds);
        Ctx.Cue("fanfare");
    }

    public override object HostView() => new
    {
        heat = _heat,
        heats = Setting("heats"),
        sunOut = SunIsOut,
        lanes = Ctx.Players.Select(p => new
        {
            player = Who(p),
            size = _rollers.TryGetValue(p.Id, out var r) ? r.Size : 0,
            melted = r?.Melted ?? 0,
        }),
        results = Phase == "heat-results" ? _heatResults.Select(x => new { playerId = x.Id, size = x.Size, points = x.Points }) : null,
    };

    public override object PlayerView(Player player)
    {
        _rollers.TryGetValue(player.Id, out var r);
        var mine = _heatResults.FirstOrDefault(x => x.Id == player.Id);
        return new
        {
            heat = _heat,
            heats = Setting("heats"),
            sunOut = SunIsOut,
            size = r?.Size ?? 0,
            melted = r?.Melted ?? 0,
            points = Phase == "heat-results" ? mine.Points : 0,
            rank = Phase == "heat-results" ? _heatResults.FindIndex(x => x.Id == player.Id) + 1 : 0,
        };
    }
}
