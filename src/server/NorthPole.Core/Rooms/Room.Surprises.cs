using NorthPole.Core.Players;

namespace NorthPole.Core.Rooms;

/// <summary>
/// Things the server sends players at random between games, to keep phones lively:
/// <list type="bullet">
/// <item><b>Elf whispers</b>: a personal message after each game (rank changes, the gap to the next player).</item>
/// <item><b>"You're on the news!"</b>: when a headline about you hits the TV ticker.</item>
/// <item><b>Surprises</b> (Head Elf toggle, on by default; these change scores):
///   Santa's Mystery Gift (random bonus for someone in the bottom half), side bets on who wins
///   the next game, and secret missions (a dare the Head Elf judges).</item>
/// </list>
/// Whispers reuse the Holiday Notes inbox, so phones show them with the existing pop-up.
/// </summary>
public sealed partial class Room
{
    public const int BetPoints = 150;
    public const int MissionPoints = 300;
    internal double GiftChance { get; set; } = 0.4;
    internal double MissionChance { get; set; } = 0.35;

    /// <summary>When on: mystery gifts, side bets and secret missions.</summary>
    public bool Surprises { get; private set; } = true;

    private static readonly object NewsSender = new { id = Guid.Empty, name = "North Pole News", avatar = "elf" };

    private static readonly string[] MissionList =
    [
        "Get someone to say the word \"reindeer\".",
        "Get three different people to high-five you.",
        "Make someone laugh out loud.",
        "Get someone to hum or sing a Christmas song.",
        "Sneak the word \"tinsel\" into conversation three times.",
        "Find out everyone's favourite Christmas cookie.",
        "Do a reindeer impression and get someone to guess what it is.",
        "Get someone to say \"ho ho ho\".",
        "Start a slow clap for whoever is in the lead.",
        "Get someone to tell you their favourite Christmas movie.",
        "Convince someone that you once met a real elf.",
        "Get two people to swap seats.",
        "Get the Head Elf to say the word \"jingle\".",
        "Give a dramatic speech about how much you love snow.",
        "Get someone to show you a dance move.",
    ];

    private sealed record Mission(Guid PlayerId, string Text, int LastRound);

    private readonly Dictionary<Guid, Guid> _bets = [];
    private int _betRound = -1;
    private Mission? _mission;

    /// <summary>While set, whispers are collected and sent as one message per player (see <see cref="FlushWhispers"/>).</summary>
    private Dictionary<Guid, List<string>>? _whisperBatch;

    private void Whisper(Player p, string text)
    {
        if (_whisperBatch is not null)
        {
            if (!_whisperBatch.TryGetValue(p.Id, out var l)) _whisperBatch[p.Id] = l = [];
            l.Add(text);
            return;
        }
        Deliver(p.Id, new Note(++_newsSeq, NewsSender, text, false));
        MarkDirty();
    }

    private void BatchWhispers() => _whisperBatch = [];

    private void FlushWhispers()
    {
        var batch = _whisperBatch;
        _whisperBatch = null;
        if (batch is null) return;
        foreach (var (id, lines) in batch)
            if (_players.FirstOrDefault(p => p.Id == id) is { } p) Whisper(p, string.Join(" ", lines.Distinct()));
    }

    /// <summary>A headline about a player (found by their avatar, unique per room) pings their phone.</summary>
    private void PingOnNews(string kind, string text, string? avatar)
    {
        if (avatar is null || kind is "join" or "note") return;
        var who = _players.FirstOrDefault(p => p.Avatar == avatar);
        if (who is not null) Whisper(who, $"📺 You're on the North Pole News: \"{text}\"");
    }

    private void ResetSurprises()
    {
        _bets.Clear();
        _betRound = -1;
        _mission = null;
    }

    /// <summary>Round over: settle bets, maybe hand out a gift, expire missions, then whisper to everyone.</summary>
    private void SurprisesAfterRound(Dictionary<Guid, int> ranksBefore)
    {
        var gameName = _module?.Info.Name ?? "that game";

        // Side bets on this round: whoever scored most this round (ties all count).
        if (_betRound == _roundIndex && _bets.Count > 0)
        {
            var best = _players.Max(p => _roundPoints.GetValueOrDefault(p.Id));
            var winners = best > 0 ? _players.Where(p => _roundPoints.GetValueOrDefault(p.Id) == best).ToList() : [];
            var right = 0;
            foreach (var (voter, pick) in _bets)
            {
                var v = _players.FirstOrDefault(p => p.Id == voter);
                var picked = _players.FirstOrDefault(p => p.Id == pick);
                if (v is null || picked is null) continue;
                if (winners.Any(w => w.Id == pick))
                {
                    Award(v, BetPoints, "side-bet");
                    right++;
                    Whisper(v, $"🎯 Your bet on {(pick == v.Id ? "yourself" : picked.Name)} paid off! +{BetPoints}");
                }
                else Whisper(v, $"🎯 Your bet on {(pick == v.Id ? "yourself" : picked.Name)} didn't come in this time.");
            }
            if (right > 0 && winners.Count > 0)
                AddNews("bet", $"🎯 {right} {(right == 1 ? "elf" : "elves")} called it: {string.Join(" & ", winners.Select(w => w.Name))} won {gameName}!", null);
        }
        _bets.Clear();
        _betRound = -1;

        // Santa's Mystery Gift: someone in the bottom half gets a boost.
        var connected = Ranking().Where(p => p.Connected).ToList();
        if (Surprises && connected.Count >= 2 && _random.NextDouble() < GiftChance)
        {
            var bottom = connected.Skip(connected.Count / 2).ToList();
            var lucky = bottom[_random.Next(bottom.Count)];
            var gift = _random.Next(2, 7) * 50;
            Award(lucky, gift, "mystery-gift");
            AddNews("gift", $"🎁 Santa's Mystery Gift! {lucky.Name} unwraps {gift} bonus points!", lucky.Avatar);
            Cue("pop");
        }

        // Missions last through the game after they're given.
        if (_mission is { } m && _roundIndex >= m.LastRound)
        {
            if (_players.FirstOrDefault(p => p.Id == m.PlayerId) is { } mp) Whisper(mp, "⌛ Your secret mission ran out. Shh, nobody needs to know!");
            _mission = null;
        }

        // A personal line about the standings for everyone.
        var after = RankMap();
        var ranked = Ranking().ToList();
        foreach (var p in _players)
        {
            if (!after.TryGetValue(p.Id, out var now)) continue;
            var before = ranksBefore.GetValueOrDefault(p.Id, now);
            var line = (before - now) switch
            {
                >= 2 => $"⬆️ You climbed from #{before} to #{now}!",
                1 when now == 1 => "👑 You just took the lead!",
                1 => $"⬆️ Up to #{now}. Nice!",
                <= -2 => $"Hang in there: you're #{now} now. Next game is a fresh start!",
                _ => null,
            };
            if (now == 1 && line is null && ranked.Count > 1)
            {
                var gap = p.Score - ranked[1].Score;
                line = gap > 0 ? $"👑 Still on top! {ranked[1].Name} is {gap:N0} behind you." : "👑 You're tied for the lead!";
            }
            else if (now > 1 && line is null)
            {
                var ahead = ranked[now - 2];
                var gap = ahead.Score - p.Score;
                line = gap > 0 ? $"You're {gap:N0} points behind {ahead.Name}. One good game flips it!" : $"You're neck and neck with {ahead.Name}!";
            }
            if (line is not null) Whisper(p, line);
        }
    }

    /// <summary>A new game is coming up: maybe hand out a secret mission; hype the finale.</summary>
    private void SurprisesAtIntro()
    {
        if (IsFinaleRound)
        {
            var leader = Ranking().FirstOrDefault();
            foreach (var p in _players.Where(p => p.Connected && leader is not null && p.Id != leader.Id))
                Whisper(p, leader!.Score - p.Score <= 0
                    ? $"🔥 Last game, double points! You're tied with {leader.Name} for the lead. Win this and it's yours!"
                    : $"🔥 Last game, double points! You're {leader.Score - p.Score:N0} behind {leader.Name}. It's not over!");
        }
        if (!Surprises || _mission is not null || IsFinaleRound) return;
        var head = HeadElf();
        var candidates = _players.Where(p => p.Connected && p.Id != head?.Id).ToList();
        if (_players.Count(p => p.Connected) < 3 || candidates.Count == 0 || _random.NextDouble() >= MissionChance) return;
        var agent = candidates[_random.Next(candidates.Count)];
        // Lasts through this game and the next, so there's time for it to come up naturally.
        _mission = new Mission(agent.Id, MissionList[_random.Next(MissionList.Length)], _roundIndex + 1);
        Whisper(agent, "🕵️ Psst… you have a SECRET MISSION! It's at the top of your screen. Don't tell anyone!");
    }

    /// <summary>A side bet on who wins the next game. Open on the scores screen between games.</summary>
    public string? PlaceBet(Guid playerId, Guid pick)
    {
        lock (_sync)
        {
            Touch();
            if (!BetsOpen) return "Bets are closed right now.";
            if (_players.All(p => p.Id != playerId) || _players.All(p => p.Id != pick)) return "Pick someone in the party.";
            _bets[playerId] = pick;
            _betRound = _roundIndex + 1;
            MarkDirty();
            return null;
        }
    }

    /// <summary>The Head Elf decides whether the secret mission was done.</summary>
    public string? JudgeMission(Guid byPlayer, bool done)
    {
        lock (_sync)
        {
            Touch();
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can judge missions.";
            if (_mission is not { } m) return "There's no mission right now.";
            _mission = null;
            var agent = _players.FirstOrDefault(p => p.Id == m.PlayerId);
            if (agent is null) return null;
            if (done)
            {
                Award(agent, MissionPoints, "mission");
                AddNews("mission", $"🕵️ MISSION ACCOMPLISHED! {agent.Name}'s secret mission was: {m.Text.TrimEnd('.')}. +{MissionPoints}!", agent.Avatar);
                Cue("fanfare");
            }
            else Whisper(agent, "🕵️ The Head Elf says your mission isn't done. Better luck next time!");
            MarkDirty();
            return null;
        }
    }

    private bool BetsOpen => Surprises && Stage == RoomStage.RoundResults && _roundIndex + 1 < _playlist.Count && _players.Count(p => p.Connected) >= 3;

    private object SurprisesPlayerView(Player p, bool isHeadElf)
    {
        var next = _roundIndex + 1 < _playlist.Count ? _catalog.Info(_playlist[_roundIndex + 1]) : null;
        var agent = _mission is { } m ? _players.FirstOrDefault(x => x.Id == m.PlayerId) : null;
        return new
        {
            on = Surprises,
            bet = BetsOpen ? new { nextGame = next?.Name, nextIcon = next?.Icon, pick = _bets.TryGetValue(p.Id, out var b) ? b : (Guid?)null } : null,
            mission = _mission is { } mine && mine.PlayerId == p.Id ? mine.Text : null,
            judge = isHeadElf && _mission is { } j && agent is not null ? new { name = agent.Name, avatar = agent.Avatar, text = j.Text } : null,
        };
    }

    private object SurprisesHostView() => new
    {
        on = Surprises,
        betsOpen = BetsOpen,
        betCount = BetsOpen ? _bets.Count : 0,
    };
}
