using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.CookieJar;

/// <summary>
/// Push-your-luck. Each jar's cookie count climbs faster and faster on the TV. Tap "stash" to bank
/// the current count. Mrs. Claus walks in at a hidden random moment: anyone who hasn't stashed
/// gets nothing for that jar. Footsteps sometimes warn she's coming, and sometimes they're a fake-out.
/// The biggest stash in a jar earns a bravery bonus. Needs no content.
///
/// The catch time is never sent to clients. They draw the climbing count from GrabStartedAt and Pot().
/// </summary>
public sealed class CookieJarGame : GameModule
{
    public const string GameId = "cookie-jar";
    public const double ReadySeconds = 3;
    public const double ResultSeconds = 6;
    public const double FootstepsSeconds = 1.2;
    public const double MinCatch = 2.5;
    public const double MaxCatch = 18;
    public const int BraveBonus = 200;

    public static readonly GameSetting[] Tunables = [new("rounds", "Jars", 5, 3, 8)];
    public override IReadOnlyList<GameSetting> Settings => Tunables;

    /// <summary>Cookies in the jar t seconds after grabbing starts (the client uses the same formula).</summary>
    public static int Pot(double t)
    {
        t = Math.Max(0, t);
        return (int)(Math.Floor((40 * t + 5 * t * t) / 10) * 10);
    }

    private int _jar = -1;
    private int _jars;
    private DateTimeOffset _grabStart;
    private double _catchAfter;          // seconds into the grab; secret
    private readonly List<double> _footsteps = [];  // start times (seconds into the grab)
    private bool _caught;
    private readonly Dictionary<Guid, int> _stash = [];
    private readonly Dictionary<Guid, int> _points = [];
    private bool _footstepsNow;

    public override GameInfo Info { get; } = new(
        GameId, "Cookie Jar Dare", "🍪", "Grab cookies… before Mrs. Claus walks in!",
        [
            "The cookie jar fills up faster and faster.",
            "Tap STASH to keep what's in it right now.",
            "Wait too long and Mrs. Claus catches you: zero cookies! Listen for footsteps… or are they fake?",
        ],
        MinPlayers: 1, ApproxMinutes: 3, UsesContent: false);

    internal double CatchAfterForTests => _catchAfter;

    public override void Start()
    {
        _jars = Setting("rounds");
        Next();
    }

    private void Next()
    {
        _jar++;
        _stash.Clear();
        _points.Clear();
        _footsteps.Clear();
        _caught = false;
        _footstepsNow = false;
        if (_jar >= _jars) { Finish(); return; }

        // Skewed towards earlier catches so waiting is a real gamble; the odd jar runs long.
        _catchAfter = MinCatch + Math.Pow(Ctx.Random.NextDouble(), 1.4) * (MaxCatch - MinCatch);
        // Real warning about half the time; a fake-out more often than not.
        if (Ctx.Random.NextDouble() < 0.5 && _catchAfter > FootstepsSeconds + 1)
            _footsteps.Add(_catchAfter - FootstepsSeconds);
        if (Ctx.Random.NextDouble() < 0.65 && _catchAfter > 5)
            _footsteps.Add(1.5 + Ctx.Random.NextDouble() * (_catchAfter - 4.5));
        SetPhaseExact("ready", ReadySeconds);
        Ctx.Cue("countdown");
    }

    // The grab phase ends when Mrs. Claus walks in: sending its end time would give the game away.
    protected override bool PhaseTimerIsSecret => Phase == "grab";

    private double Elapsed => (Ctx.Now - _grabStart).TotalSeconds;

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "stash" || Phase != "grab" || _stash.ContainsKey(player.Id)) return;
        _stash[player.Id] = Pot(Math.Min(Elapsed, _catchAfter));
        Ctx.Cue("pop");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _stash.ContainsKey(p.Id))) EndJar(caught: false);
    }

    protected override void OnTick()
    {
        if (Phase != "grab") return;
        var t = Elapsed;
        var on = _footsteps.Any(f => t >= f && t < f + FootstepsSeconds);
        if (on != _footstepsNow)
        {
            _footstepsNow = on;
            if (on) Ctx.Cue("drumroll");
            Ctx.MarkDirty();
        }
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "ready":
                _grabStart = Ctx.Now;
                SetPhaseExact("grab", _catchAfter);
                Ctx.Cue("go");
                break;
            case "grab":
                EndJar(caught: true);
                break;
            default:
                Next();
                break;
        }
    }

    private void EndJar(bool caught)
    {
        _caught = caught;
        _footstepsNow = false;
        var best = _stash.Count > 0 ? _stash.Values.Max() : 0;
        foreach (var p in Ctx.Players)
        {
            if (!_stash.TryGetValue(p.Id, out var s)) continue;
            var pts = s + (s == best && best > 0 && _stash.Count > 1 ? BraveBonus : 0);
            _points[p.Id] = pts;
            Ctx.Award(p, pts, "cookie-jar");
        }
        SetPhaseExact("result", ResultSeconds);
        Ctx.Cue(caught && Ctx.Players.Any(p => !_stash.ContainsKey(p.Id)) ? "wrong" : "reveal");
    }

    private object Status(Player p) => new
    {
        player = Who(p),
        stash = _stash.TryGetValue(p.Id, out var s) ? s : (int?)null,
        points = Phase == "result" && _points.TryGetValue(p.Id, out var pt) ? pt : 0,
        brave = Phase == "result" && _points.TryGetValue(p.Id, out var b) && _stash.TryGetValue(p.Id, out var st) && b > st,
    };

    public override object HostView()
    {
        if (_jar < 0 || _jar >= _jars) return new { };
        var result = Phase == "result";
        return new
        {
            index = _jar,
            total = _jars,
            grabStartedAt = Phase is "grab" or "result" ? Ms(_grabStart) : 0,
            footsteps = _footstepsNow,
            caught = result ? _caught : (bool?)null,
            // Revealed afterwards: where she'd have walked in (or did).
            finalPot = result ? Pot(_catchAfter) : (int?)null,
            players = Ctx.Players.Select(Status),
        };
    }

    public override object PlayerView(Player player)
    {
        if (_jar < 0 || _jar >= _jars) return new { };
        var result = Phase == "result";
        return new
        {
            index = _jar,
            total = _jars,
            grabStartedAt = Phase is "grab" or "result" ? Ms(_grabStart) : 0,
            footsteps = _footstepsNow,
            myStash = _stash.TryGetValue(player.Id, out var s) ? s : (int?)null,
            stashedCount = _stash.Count,
            caught = result ? _caught : (bool?)null,
            finalPot = result ? Pot(_catchAfter) : (int?)null,
            points = result && _points.TryGetValue(player.Id, out var p) ? p : 0,
            brave = result && _points.TryGetValue(player.Id, out var b) && b > (s),
        };
    }
}
