using System.Text.Json;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.ChimneyDrop;

/// <summary>
/// A timing game. A present slides back and forth along the rooftop; tap to drop it down the chimney.
/// Everyone sees the same motion (it is a pure function of server time), so the phone sends the
/// server-clock time it was tapped and the server works out where the present was at that moment.
/// That keeps Wi-Fi lag from punishing anyone; the claimed time is clamped to a short window.
/// Scoring: a bullseye (within 15 of 1000) = 600; otherwise up to 450, falling off with distance.
/// </summary>
public sealed class ChimneyDropGame : GameModule
{
    public const string GameId = "chimney-drop";
    public static readonly double[] Periods = [2.6, 1.9, 1.35];   // seconds for one full sweep there-and-back
    public const double ReadySeconds = 3.5;
    public const double DropSeconds = 9;
    public const double ResultSeconds = 7;
    public const int Track = 1000;
    public const int BullseyeDistance = 15;
    public const int BullseyePoints = 600;
    public const int MaxPoints = 450;
    public const int FalloffDistance = 300;
    public static readonly TimeSpan MaxLag = TimeSpan.FromMilliseconds(1500);

    private sealed record Drop(Guid PlayerId, double Pos, double Distance, int Points);

    private int _round = -1;
    private int _target;
    private DateTimeOffset _dropStart;
    private readonly Dictionary<Guid, Drop> _drops = [];

    public override GameInfo Info { get; } = new(
        GameId, "Chimney Drop", "🎁", "Timing is everything on Santa's route.",
        [
            "A present slides back and forth over the rooftop.",
            "Tap DROP when it's right over the chimney. You get one drop per house!",
            "Dead centre is a bullseye. Each house is faster than the last.",
        ],
        MinPlayers: 1, ApproxMinutes: 2, UsesContent: false);

    public override void Start() => Next();

    private void Next()
    {
        _round++;
        _drops.Clear();
        if (_round >= Periods.Length) { Finish(); return; }
        _target = 180 + Ctx.Random.Next(Track - 360);
        SetPhaseExact("ready", ReadySeconds);
        Ctx.Cue("countdown");
    }

    /// <summary>Position along the roof (0..1000) at a moment, as a triangle wave starting at 0.</summary>
    public static double PositionAt(double secondsSinceStart, double period)
    {
        var t = ((secondsSinceStart / period) % 1 + 1) % 1;   // 0..1 through one there-and-back
        return (t < 0.5 ? t * 2 : 2 - t * 2) * Track;
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "drop" || Phase != "drop" || _drops.ContainsKey(player.Id)) return;
        var now = Ctx.Now;
        var at = now;
        if (GetDouble(data, "at") is { } ms && double.IsFinite(ms))
        {
            var claimed = DateTimeOffset.FromUnixTimeMilliseconds((long)ms);
            at = claimed > now ? now : claimed < now - MaxLag ? now - MaxLag : claimed;
        }
        if (at < _dropStart) at = _dropStart;
        var pos = PositionAt((at - _dropStart).TotalSeconds, Periods[_round]);
        var distance = Math.Abs(pos - _target);
        var points = distance <= BullseyeDistance
            ? BullseyePoints
            : (int)Math.Round(Math.Pow(Math.Max(0, 1 - distance / FalloffDistance), 1.5) * MaxPoints / 10) * 10;
        _drops[player.Id] = new Drop(player.Id, pos, distance, points);
        Ctx.Award(player, points, "drop");
        Ctx.Cue(distance <= BullseyeDistance ? "correct" : points > 0 ? "pop" : "wrong");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _drops.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "ready":
                SetPhaseExact("drop", DropSeconds);
                _dropStart = Ctx.Now;
                Ctx.Cue("go");
                break;
            case "drop":
                SetPhaseExact("result", ResultSeconds);
                Ctx.Cue("reveal");
                break;
            default:
                Next();
                break;
        }
    }

    private object Drops() => _drops.Values
        .OrderBy(d => d.Distance)
        .Select(d => new { player = Who(Ctx.Players.First(p => p.Id == d.PlayerId)), pos = Math.Round(d.Pos), distance = Math.Round(d.Distance), points = d.Points, bullseye = d.Distance <= BullseyeDistance });

    public override object HostView() => _round < 0 || _round >= Periods.Length ? new { } : new
    {
        index = _round,
        total = Periods.Length,
        target = _target,
        period = Periods[_round],
        dropStart = Phase == "ready" ? 0 : Ms(_dropStart),
        drops = Drops(),
    };

    public override object PlayerView(Player player)
    {
        if (_round < 0 || _round >= Periods.Length) return new { };
        _drops.TryGetValue(player.Id, out var mine);
        return new
        {
            index = _round,
            total = Periods.Length,
            target = _target,
            period = Periods[_round],
            dropStart = Phase == "ready" ? 0 : Ms(_dropStart),
            mine = mine is null ? null : new { pos = Math.Round(mine.Pos), distance = Math.Round(mine.Distance), points = mine.Points, bullseye = mine.Distance <= BullseyeDistance },
        };
    }
}
