using System.Text.Json;
using NorthPole.Core.Abstractions;
using NorthPole.Core.Content;
using NorthPole.Core.Games;
using NorthPole.Core.Players;
using NorthPole.Core.Rooms;

namespace NorthPole.Core.Tests.Support;

public sealed class FakeClock : IClock
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    public void Advance(double seconds) => Now = Now.AddSeconds(seconds);
}

public sealed class EmptyContent : IContentSource
{
    public IReadOnlyList<ContentItem> GetItems(string gameType) => [];
}

public sealed class ListContent(params ContentItem[] items) : IContentSource
{
    public IReadOnlyList<ContentItem> GetItems(string gameType) => items.Where(i => i.GameType == gameType).ToList();
}

public sealed class FixedSettings(string gameId, Dictionary<string, int> values) : IGameSettingsSource
{
    public IReadOnlyDictionary<string, int> For(string id) => id == gameId ? values : new Dictionary<string, int>();
}

public sealed class RecordingObserver : IRoomObserver
{
    public List<(string Player, int Points, string Reason)> Awards { get; } = [];
    public int GamesEnded { get; private set; }
    public void PointsAwarded(Room room, int roundIndex, string gameId, Player player, int points, string reason) => Awards.Add((player.Name, points, reason));
    public void GameEnded(Room room, IReadOnlyList<Player> ranking) => GamesEnded++;
}

/// <summary>Drives a single-game room end to end with a fake clock.</summary>
public sealed class Harness
{
    public FakeClock Clock { get; } = new();
    public Room Room { get; }
    public RecordingObserver Observer { get; } = new();
    public List<Player> Players { get; } = [];

    public Harness(IContentSource? content = null, int seed = 42, IGameSettingsSource? settings = null)
    {
        Room = new Room("TEST", GameCatalog.CreateDefault(), Clock, content ?? new EmptyContent(), Observer, new Random(seed), settings);
    }

    public Harness WithPlayers(params string[] names)
    {
        foreach (var n in names) Players.Add(Room.Join(n, null).Player!);
        return this;
    }

    public Player P(string name) => Players.First(p => p.Name == name);

    public Harness StartGame(string gameId)
    {
        Assert.Null(Room.Configure(Players[0].Id, [gameId], null));
        Assert.Null(Room.StartGame(Players[0].Id));
        Assert.Null(Room.Advance(Players[0].Id)); // skip intro
        Assert.Equal(RoomStage.Playing, Room.Stage);
        return this;
    }

    public void Act(Player p, string action, object data) =>
        Room.PlayerAction(p.Id, action, JsonSerializer.SerializeToElement(data));

    public void Wait(double seconds)
    {
        // Tick in small steps like the real 20 Hz ticker.
        var steps = (int)Math.Ceiling(seconds * 10);
        for (var i = 0; i < steps; i++) { Clock.Advance(0.1); Room.Tick(); }
    }

    public string? Phase => Room.CurrentModule?.Phase;

    public JsonElement HostRound() => JsonSerializer.SerializeToElement(Room.HostView(), new JsonSerializerOptions(JsonSerializerDefaults.Web)).GetProperty("round");

    public JsonElement PlayerRound(Player p) => JsonSerializer.SerializeToElement(Room.PlayerView(p.Id), new JsonSerializerOptions(JsonSerializerDefaults.Web)).GetProperty("round");
}
