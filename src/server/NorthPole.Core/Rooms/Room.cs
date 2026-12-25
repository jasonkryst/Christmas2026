using System.Security.Cryptography;
using System.Text.Json;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Games;
using NorthPole.Core.Players;

namespace NorthPole.Core.Rooms;

/// <summary>
/// One party. Holds players and runs the playlist of mini-games. All public members
/// are thread-safe (single lock); the ticker drives time and collects snapshots.
/// </summary>
public sealed class Room
{
    public const int MaxPlayers = 10;
    public const int MaxNameLength = 16;
    public const int MaxRounds = 12;
    public static readonly TimeSpan IntroDuration = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan ResultsDuration = TimeSpan.FromSeconds(16);

    private readonly object _sync = new();
    private readonly List<Player> _players = [];
    private readonly GameCatalog _catalog;
    private readonly IClock _clock;
    private readonly IContentSource _content;
    private readonly IRoomObserver _observer;
    private readonly Random _random;
    private readonly HashSet<Guid> _usedContent = [];
    private readonly List<RoomEvent> _pendingHostEvents = [];
    private readonly Dictionary<Guid, int> _roundPoints = [];

    private List<string> _playlist = [];
    private int _roundIndex = -1;
    private GameModule? _module;
    private RoundContext? _ctx;
    private DateTimeOffset? _stageEndsAt;
    private bool _dirty = true;
    private long _version;
    private int _joinCounter;

    public Room(string code, GameCatalog catalog, IClock clock, IContentSource content, IRoomObserver? observer = null, Random? random = null)
    {
        Code = code;
        HostToken = NewToken();
        _catalog = catalog;
        _clock = clock;
        _content = content;
        _observer = observer ?? NullRoomObserver.Instance;
        _random = random ?? new Random();
        CreatedAt = LastActivity = clock.Now;
        GameId = Guid.NewGuid();
        _playlist = catalog.All.Select(g => g.Id).ToList();
    }

    public string Code { get; }
    public string HostToken { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset LastActivity { get; private set; }
    /// <summary>Identifies one play-through; "play again" starts a new one in the same room.</summary>
    public Guid GameId { get; private set; }
    public RoomStage Stage { get; private set; } = RoomStage.Lobby;
    public Pace Pace { get; private set; } = Pace.Normal;
    public int HostConnections { get; set; }

    public IReadOnlyList<Player> Players { get { lock (_sync) return _players.ToList(); } }

    public IReadOnlyList<string> Playlist { get { lock (_sync) return _playlist.ToList(); } }

    public int RoundIndex { get { lock (_sync) return _roundIndex; } }

    internal GameModule? CurrentModule => _module;

    // ---------------------------------------------------------------- players

    public JoinResult Join(string? name, string? avatar, string? token = null)
    {
        lock (_sync)
        {
            Touch();
            if (!string.IsNullOrEmpty(token))
            {
                var existing = _players.FirstOrDefault(p => CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(p.Token), System.Text.Encoding.UTF8.GetBytes(token)));
                if (existing is not null)
                {
                    existing.Connected = true;
                    MarkDirty();
                    return new JoinResult(true, null, existing);
                }
            }

            var clean = CleanName(name);
            if (clean.Length == 0) return JoinResult.Fail("Please enter a name.");
            if (_players.Count >= MaxPlayers) return JoinResult.Fail($"This party is full ({MaxPlayers} elves max).");

            var player = new Player
            {
                Id = Guid.NewGuid(),
                Token = NewToken(),
                Name = UniqueName(clean),
                Avatar = PickAvatar(avatar),
                JoinOrder = ++_joinCounter,
                JoinedAt = _clock.Now,
            };
            _players.Add(player);
            _observer.PlayerJoined(this, player);
            MarkDirty();
            return new JoinResult(true, null, player);
        }
    }

    public Player? FindPlayer(Guid id)
    {
        lock (_sync) return _players.FirstOrDefault(p => p.Id == id);
    }

    public void SetConnected(Guid playerId, bool connected)
    {
        lock (_sync)
        {
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || p.Connected == connected) return;
            p.Connected = connected;
            MarkDirty();
        }
    }

    /// <summary>The Head Elf runs the show from their phone: the earliest-joined connected player.</summary>
    public Guid? HeadElfId
    {
        get { lock (_sync) return HeadElf()?.Id; }
    }

    private Player? HeadElf() => _players.Where(p => p.Connected).MinBy(p => p.JoinOrder);

    public bool Kick(Guid byPlayer, Guid target)
    {
        lock (_sync)
        {
            if (HeadElf()?.Id != byPlayer || byPlayer == target) return false;
            if (Stage is not (RoomStage.Lobby or RoomStage.Finished)) return false;
            var removed = _players.RemoveAll(p => p.Id == target) > 0;
            if (removed) MarkDirty();
            return removed;
        }
    }

    public bool Rename(Guid playerId, string? name, string? avatar)
    {
        lock (_sync)
        {
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || Stage != RoomStage.Lobby) return false;
            var clean = CleanName(name);
            if (clean.Length > 0 && !clean.Equals(p.Name, StringComparison.OrdinalIgnoreCase)) p.Name = UniqueName(clean, p);
            if (Avatars.IsValid(avatar) && avatar != p.Avatar && _players.All(x => x.Avatar != avatar)) p.Avatar = avatar!;
            MarkDirty();
            return true;
        }
    }

    public IReadOnlyList<string> TakenAvatars()
    {
        lock (_sync) return _players.Select(p => p.Avatar).ToList();
    }

    // ---------------------------------------------------------------- flow

    public string? Configure(Guid byPlayer, IReadOnlyList<string>? playlist, Pace? pace)
    {
        lock (_sync)
        {
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can change the party.";
            if (Stage != RoomStage.Lobby) return "The party has already started.";
            if (playlist is not null)
            {
                var valid = playlist.Where(_catalog.Contains).Take(MaxRounds).ToList();
                if (valid.Count == 0) return "Pick at least one game.";
                _playlist = valid;
            }
            if (pace is not null) Pace = pace.Value;
            MarkDirty();
            return null;
        }
    }

    public string? StartGame(Guid byPlayer)
    {
        lock (_sync)
        {
            Touch();
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can start the party.";
            if (Stage != RoomStage.Lobby) return "Already started.";
            if (_playlist.Count == 0) return "Pick at least one game.";
            foreach (var p in _players) p.Score = 0;
            _observer.GameStarted(this, _players.ToList(), _playlist.ToList());
            _roundIndex = -1;
            BeginNextRound();
            return null;
        }
    }

    /// <summary>Head Elf's big "Next" button: skips intro/results, or skips the current game phase.</summary>
    public string? Advance(Guid byPlayer)
    {
        lock (_sync)
        {
            Touch();
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can do that.";
            AdvanceCore();
            return null;
        }
    }

    /// <summary>The TV can also press "Next" (handy with a keyboard or remote).</summary>
    public void HostAdvance()
    {
        lock (_sync) { Touch(); AdvanceCore(); }
    }

    private void AdvanceCore()
    {
        switch (Stage)
        {
            case RoomStage.RoundIntro: StartModule(); break;
            case RoomStage.Playing: _module?.Skip(); AfterModuleChange(); break;
            case RoomStage.RoundResults: BeginNextRound(); break;
        }
    }

    public string? PlayAgain(Guid byPlayer)
    {
        lock (_sync)
        {
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can do that.";
            if (Stage != RoomStage.Finished) return "The party is still going!";
            ResetToLobby();
            return null;
        }
    }

    /// <summary>Head Elf ends the party early (everyone to the podium).</summary>
    public string? EndGame(Guid byPlayer)
    {
        lock (_sync)
        {
            if (HeadElf()?.Id != byPlayer) return "Only the Head Elf can do that.";
            if (Stage is RoomStage.Lobby or RoomStage.Finished) return null;
            if (Stage == RoomStage.Playing) EndRound();
            FinishGame();
            return null;
        }
    }

    private void ResetToLobby()
    {
        Stage = RoomStage.Lobby;
        GameId = Guid.NewGuid();
        _roundIndex = -1;
        _module = null;
        _ctx = null;
        _stageEndsAt = null;
        _roundPoints.Clear();
        foreach (var p in _players) p.Score = 0;
        MarkDirty();
    }

    public void PlayerAction(Guid playerId, string action, JsonElement data)
    {
        lock (_sync)
        {
            Touch();
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null || Stage != RoomStage.Playing || _module is null || _ctx is null) return;
            if (!_ctx.IsParticipant(p)) return;
            _module.OnAction(p, action, data);
            AfterModuleChange();
        }
    }

    /// <summary>Emoji a player can float up the TV at any time.</summary>
    public static readonly IReadOnlyList<string> Reactions = ["😂", "😍", "🔥", "👏", "😱", "🎄", "⛄", "🎅"];
    private static readonly TimeSpan ReactionCooldown = TimeSpan.FromMilliseconds(600);
    private readonly Dictionary<Guid, DateTimeOffset> _lastReaction = [];

    /// <summary>Relays a reaction to the TV as an ephemeral event. Rate-limited per player; not stored.</summary>
    public bool React(Guid playerId, string emoji)
    {
        lock (_sync)
        {
            if (!Reactions.Contains(emoji)) return false;
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            if (p is null) return false;
            var now = _clock.Now;
            if (_lastReaction.TryGetValue(p.Id, out var last) && now - last < ReactionCooldown) return false;
            _lastReaction[p.Id] = now;
            _pendingHostEvents.Add(new RoomEvent("react", new { emoji, avatar = p.Avatar, name = p.Name }));
            return true;
        }
    }

    public void Tick()
    {
        lock (_sync)
        {
            var now = _clock.Now;
            switch (Stage)
            {
                case RoomStage.RoundIntro when _stageEndsAt <= now:
                    StartModule();
                    break;
                case RoomStage.Playing:
                    _module?.Tick();
                    AfterModuleChange();
                    break;
                case RoomStage.RoundResults when _stageEndsAt <= now:
                    BeginNextRound();
                    break;
            }
        }
    }

    private void BeginNextRound()
    {
        _roundIndex++;
        if (_roundIndex >= _playlist.Count)
        {
            FinishGame();
            return;
        }
        Stage = RoomStage.RoundIntro;
        _stageEndsAt = _clock.Now + IntroDuration;
        _module = null;
        _roundPoints.Clear();
        Cue("intro");
        MarkDirty();
    }

    private void StartModule()
    {
        var gameId = _playlist[_roundIndex];
        var participants = _players.ToList();
        _module = _catalog.Create(gameId);
        _ctx = new RoundContext(
            participants,
            _clock,
            _random,
            Pace == Pace.Relaxed ? 1.5 : 1.0,
            award: (p, pts, reason) => Award(p, pts, reason),
            hostEvent: (name, payload) => _pendingHostEvents.Add(new RoomEvent(name, payload)),
            markDirty: MarkDirty,
            drawContent: DrawContent);
        _module.Attach(_ctx);
        Stage = RoomStage.Playing;
        _stageEndsAt = null;
        _observer.RoundStarted(this, _roundIndex, gameId);
        _module.Start();
        MarkDirty();
        AfterModuleChange();
    }

    private void AfterModuleChange()
    {
        if (Stage == RoomStage.Playing && _module is { IsFinished: true }) EndRound();
    }

    private void EndRound()
    {
        if (_module is not null) _observer.RoundEnded(this, _roundIndex, _module.Info.Id);
        Stage = RoomStage.RoundResults;
        _stageEndsAt = _clock.Now + ResultsDuration;
        Cue("results");
        MarkDirty();
    }

    private void FinishGame()
    {
        Stage = RoomStage.Finished;
        _stageEndsAt = null;
        _module = null;
        Cue("finale");
        _observer.GameEnded(this, Ranking());
        MarkDirty();
    }

    private void Award(Player p, int points, string reason)
    {
        p.Score += points;
        _roundPoints[p.Id] = _roundPoints.GetValueOrDefault(p.Id) + points;
        _observer.PointsAwarded(this, _roundIndex, _module?.Info.Id ?? "", p, points, reason);
        MarkDirty();
    }

    private IReadOnlyList<ContentItem> DrawContent(string gameType, int count)
    {
        var pool = _content.GetItems(gameType);
        if (pool.Count == 0) pool = SeedContent.For(gameType);
        var fresh = pool.Where(i => !_usedContent.Contains(i.Id)).ToList();
        if (fresh.Count < count)
        {
            // Out of unseen content: allow repeats rather than run short.
            foreach (var i in pool) _usedContent.Remove(i.Id);
            fresh = pool.ToList();
        }
        var picked = fresh.OrderBy(_ => _random.Next()).Take(count).ToList();
        foreach (var i in picked) _usedContent.Add(i.Id);
        return picked;
    }

    private IReadOnlyList<Player> Ranking() => _players.OrderByDescending(p => p.Score).ThenBy(p => p.JoinOrder).ToList();

    // ---------------------------------------------------------------- views

    /// <summary>Returns a snapshot if anything changed since the last call (or if forced).</summary>
    public RoomSnapshot? TakeSnapshot(bool force = false)
    {
        lock (_sync)
        {
            if (!_dirty && !force && _pendingHostEvents.Count == 0) return null;
            var events = _pendingHostEvents.ToList();
            _pendingHostEvents.Clear();
            if (!_dirty && !force) return new RoomSnapshot(_version, null, new Dictionary<Guid, object>(), events);
            _dirty = false;
            _version++;
            var views = _players.ToDictionary(p => p.Id, p => BuildPlayerView(p));
            return new RoomSnapshot(_version, BuildHostView(), views, events);
        }
    }

    public object HostView() { lock (_sync) return BuildHostView(); }

    /// <summary>On-demand data from the running game (e.g. "strokes" for a reconnecting TV).</summary>
    public object? QueryRound(string what)
    {
        lock (_sync) return Stage == RoomStage.Playing ? _module?.Query(what) : null;
    }

    public object? PlayerView(Guid playerId)
    {
        lock (_sync)
        {
            var p = _players.FirstOrDefault(x => x.Id == playerId);
            return p is null ? null : BuildPlayerView(p);
        }
    }

    private object BuildHostView()
    {
        var headElf = HeadElf();
        return new
        {
            roomCode = Code,
            gameId = GameId,
            stage = Stage.ToString().ToLowerInvariant(),
            version = _version,
            serverNow = _clock.Now.ToUnixTimeMilliseconds(),
            stageEndsAt = _stageEndsAt?.ToUnixTimeMilliseconds() ?? 0,
            pace = Pace.ToString().ToLowerInvariant(),
            maxPlayers = MaxPlayers,
            players = _players.OrderBy(p => p.JoinOrder).Select(p => new
            {
                id = p.Id,
                name = p.Name,
                avatar = p.Avatar,
                score = p.Score,
                roundPoints = _roundPoints.GetValueOrDefault(p.Id),
                connected = p.Connected,
                isHeadElf = headElf?.Id == p.Id,
            }),
            ranking = Ranking().Select(p => p.Id),
            playlist = _playlist.Select(id => _catalog.Info(id)),
            roundIndex = _roundIndex,
            game = CurrentGameInfo(),
            phase = _module?.Phase,
            phaseEndsAt = _module?.PhaseEndsAt?.ToUnixTimeMilliseconds() ?? 0,
            round = Stage == RoomStage.Playing ? _module?.HostView() : null,
        };
    }

    private object BuildPlayerView(Player p)
    {
        var headElf = HeadElf();
        var isHeadElf = headElf?.Id == p.Id;
        var participant = _ctx?.IsParticipant(p) ?? false;
        var rank = Ranking().ToList().IndexOf(p) + 1;
        return new
        {
            roomCode = Code,
            stage = Stage.ToString().ToLowerInvariant(),
            version = _version,
            serverNow = _clock.Now.ToUnixTimeMilliseconds(),
            stageEndsAt = _stageEndsAt?.ToUnixTimeMilliseconds() ?? 0,
            pace = Pace.ToString().ToLowerInvariant(),
            you = new { id = p.Id, name = p.Name, avatar = p.Avatar, score = p.Score, rank, roundPoints = _roundPoints.GetValueOrDefault(p.Id), isHeadElf },
            headElfName = headElf?.Name,
            playerCount = _players.Count,
            players = _players.OrderBy(x => x.JoinOrder).Select(x => new { id = x.Id, name = x.Name, avatar = x.Avatar, connected = x.Connected }),
            playlist = _playlist,
            catalog = isHeadElf && Stage == RoomStage.Lobby ? _catalog.All : null,
            roundIndex = _roundIndex,
            roundCount = _playlist.Count,
            game = CurrentGameInfo(),
            phase = _module?.Phase,
            phaseEndsAt = _module?.PhaseEndsAt?.ToUnixTimeMilliseconds() ?? 0,
            spectating = Stage == RoomStage.Playing && !participant,
            round = Stage == RoomStage.Playing && participant ? _module?.PlayerView(p) : null,
        };
    }

    private GameInfo? CurrentGameInfo() =>
        _roundIndex >= 0 && _roundIndex < _playlist.Count ? _catalog.Info(_playlist[_roundIndex]) : null;

    // ---------------------------------------------------------------- helpers

    private void Cue(string sound) => _pendingHostEvents.Add(new RoomEvent("cue", sound));

    private void MarkDirty() => _dirty = true;

    private void Touch() => LastActivity = _clock.Now;

    private static string CleanName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        var chars = name.Trim().Where(c => !char.IsControl(c)).ToArray();
        var s = System.Text.RegularExpressions.Regex.Replace(new string(chars), @"\s+", " ");
        var info = new System.Globalization.StringInfo(s);
        return info.LengthInTextElements > MaxNameLength ? info.SubstringByTextElements(0, MaxNameLength).Trim() : s;
    }

    private string UniqueName(string name, Player? self = null)
    {
        var candidate = name;
        for (var n = 2; _players.Any(p => p != self && p.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase)); n++)
            candidate = $"{name} {n}";
        return candidate;
    }

    private string PickAvatar(string? requested)
    {
        var taken = _players.Select(p => p.Avatar).ToHashSet();
        if (Avatars.IsValid(requested) && !taken.Contains(requested!)) return requested!;
        return Avatars.All.FirstOrDefault(a => !taken.Contains(a)) ?? Avatars.All[0];
    }

    private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
}
