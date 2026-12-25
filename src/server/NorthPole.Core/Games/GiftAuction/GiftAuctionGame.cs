using System.Globalization;
using System.Text.Json;
using NorthPole.Core.Content;
using NorthPole.Core.Players;

namespace NorthPole.Core.Games.GiftAuction;

/// <summary>
/// Sealed-bid auction of wrapped mystery gifts. Everyone starts with 1,000 North Pole bucks.
/// Each gift shows only a hint; the highest sealed bid wins it, pays, and unwraps it. Gifts are
/// worth points (some are duds worth nothing or less). Leftover bucks become points at the end.
/// Content: Prompt = the hint, Answer = what's inside, Note = its points value (integer, may be negative).
/// </summary>
public sealed class GiftAuctionGame : GameModule
{
    public const string GameId = "gift-auction";
    public const int LotCount = 5;
    public const int StartingBucks = 1000;
    public const double SavingsRate = 0.3;   // each leftover buck is worth 0.3 points
    public const double BidSeconds = 22;
    public const double RevealSeconds = 9;
    public const double SavingsSeconds = 8;

    public static readonly GameSetting[] Tunables =
    [
        new("lots", "Gifts up for auction", (int)LotCount, 3, 8),
        new("seconds", "Seconds to bid", (int)BidSeconds, 10, 60, "s"),
    ];

    public override IReadOnlyList<GameSetting> Settings => Tunables;

    private sealed record Lot(ContentItem Item, int Value);
    private sealed record Bid(int Amount, DateTimeOffset At);

    private List<Lot> _lots = [];
    private int _index = -1;
    private readonly Dictionary<Guid, int> _bucks = [];
    private readonly Dictionary<Guid, Bid> _bids = [];
    private readonly Dictionary<Guid, List<string>> _won = [];
    private (Guid Player, int Amount)? _winner;
    private Dictionary<Guid, int> _savings = [];

    public override GameInfo Info { get; } = new(
        GameId, "Gift Auction", "💸", "Bid big on the mystery gifts. Is it treasure or coal?",
        [
            "Everyone gets 1,000 North Pole bucks to spend.",
            "Each wrapped gift has a hint. Place a secret bid on your phone; the highest bid wins it.",
            "Gifts are worth points, but some are duds! Leftover bucks turn into points at the end.",
        ],
        MinPlayers: 2, ApproxMinutes: 4);

    public override void Start()
    {
        foreach (var p in Ctx.Players) { _bucks[p.Id] = StartingBucks; _won[p.Id] = []; }
        _lots = Ctx.DrawContent(GameId, Setting("lots"))
            .Select(i => int.TryParse(i.Note, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? new Lot(i, Math.Clamp(v, -1000, 2000)) : null)
            .Where(l => l is not null).Select(l => l!).ToList();
        Next();
    }

    private void Next()
    {
        _index++;
        _bids.Clear();
        _winner = null;
        if (_index >= _lots.Count) { CashOut(); return; }
        SetPhase("bid", Setting("seconds"));
        Ctx.Cue("question");
    }

    private void CashOut()
    {
        _savings = _bucks.ToDictionary(kv => kv.Key, kv => (int)Math.Round(kv.Value * SavingsRate / 10) * 10);
        foreach (var (id, pts) in _savings) Ctx.Award(Ctx.Players.First(p => p.Id == id), pts, "savings");
        SetPhaseExact("savings", SavingsSeconds);
        Ctx.Cue("fanfare");
    }

    public override void OnAction(Player player, string action, JsonElement data)
    {
        if (action != "bid" || Phase != "bid" || !_bucks.TryGetValue(player.Id, out var wallet)) return;
        if (GetInt(data, "amount") is not { } amount || amount < 0 || amount > wallet) return;
        var first = !_bids.ContainsKey(player.Id);
        // Changing your bid keeps your original time, so ties go to whoever committed first.
        _bids[player.Id] = new Bid(amount, first ? Ctx.Now : _bids[player.Id].At);
        if (first) Ctx.Cue("lock");
        Ctx.MarkDirty();
        if (Ctx.ConnectedPlayers.All(p => _bids.ContainsKey(p.Id))) EndPhaseEarly();
    }

    protected override void OnPhaseTimeout()
    {
        switch (Phase)
        {
            case "bid": Reveal(); break;
            case "reveal": Next(); break;
            default: Finish(); break;
        }
    }

    private void Reveal()
    {
        var lot = _lots[_index];
        var top = _bids.Where(kv => kv.Value.Amount > 0).OrderByDescending(kv => kv.Value.Amount).ThenBy(kv => kv.Value.At).FirstOrDefault();
        if (top.Key != Guid.Empty)
        {
            _winner = (top.Key, top.Value.Amount);
            _bucks[top.Key] -= top.Value.Amount;
            _won[top.Key].Add(lot.Item.Answer ?? "a mystery");
            Ctx.Award(Ctx.Players.First(p => p.Id == top.Key), lot.Value, lot.Value >= 0 ? "gift" : "coal");
        }
        SetPhaseExact("reveal", RevealSeconds);
        Ctx.Cue(lot.Value > 0 ? "reveal" : "wrong");
    }

    private Player P(Guid id) => Ctx.Players.First(p => p.Id == id);

    public override object HostView()
    {
        if (Phase == "savings")
            return new
            {
                savings = _savings.OrderByDescending(kv => kv.Value).Select(kv => new { player = Who(P(kv.Key)), bucks = _bucks[kv.Key], points = kv.Value, gifts = _won[kv.Key] }),
            };
        if (_index < 0 || _index >= _lots.Count) return new { };
        var lot = _lots[_index];
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _lots.Count,
            hint = lot.Item.Prompt,
            bid = _bids.Keys,
            wallets = _bucks.Select(kv => new { id = kv.Key, bucks = kv.Value }),
            winner = revealing && _winner is { } w ? new { player = Who(P(w.Player)), amount = w.Amount } : null,
            gift = revealing ? lot.Item.Answer : null,
            value = revealing ? lot.Value : (int?)null,
            bids = revealing ? _bids.OrderByDescending(kv => kv.Value.Amount).Select(kv => new { player = Who(P(kv.Key)), amount = kv.Value.Amount }) : null,
        };
    }

    public override object PlayerView(Player player)
    {
        var bucks = _bucks.GetValueOrDefault(player.Id);
        if (Phase == "savings")
            return new { savings = _savings.GetValueOrDefault(player.Id), bucks, gifts = _won.GetValueOrDefault(player.Id) ?? [] };
        if (_index < 0 || _index >= _lots.Count) return new { };
        var lot = _lots[_index];
        var revealing = Phase == "reveal";
        return new
        {
            index = _index,
            total = _lots.Count,
            hint = lot.Item.Prompt,
            bucks,
            myBid = _bids.TryGetValue(player.Id, out var b) ? b.Amount : (int?)null,
            won = revealing && _winner?.Player == player.Id,
            winner = revealing && _winner is { } w ? new { player = Who(P(w.Player)), amount = w.Amount } : null,
            gift = revealing ? lot.Item.Answer : null,
            value = revealing ? lot.Value : (int?)null,
        };
    }
}
