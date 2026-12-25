using System.Text.Json;
using NorthPole.Core.Games;
using NorthPole.Core.Games.NaughtyOrNice;
using NorthPole.Core.Games.ReindeerQuiz;
using NorthPole.Core.Rooms;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Rooms;

public class RoomStateTests
{
    private static RoomState RoundTrip(RoomState s) =>
        JsonSerializer.Deserialize<RoomState>(JsonSerializer.Serialize(s))!;

    private static Room Restore(Harness h, RoomState s) =>
        Room.Restore(RoundTrip(s), GameCatalog.CreateDefault(), h.Clock, new EmptyContent());

    [Fact]
    public void Lobby_RestoresPlayersTokensAndSettings()
    {
        var h = new Harness().WithPlayers("Ann", "Bob");
        h.Room.Configure(h.P("Ann").Id, [ReindeerQuizGame.GameId, NaughtyOrNiceGame.GameId], Pace.Relaxed, doubleFinale: false);
        var room = Restore(h, h.Room.ExportState());

        Assert.Equal(h.Room.Code, room.Code);
        Assert.Equal(h.Room.HostToken, room.HostToken);
        Assert.Equal(RoomStage.Lobby, room.Stage);
        Assert.Equal(Pace.Relaxed, room.Pace);
        Assert.False(room.DoubleFinale);
        Assert.Equal([ReindeerQuizGame.GameId, NaughtyOrNiceGame.GameId], room.Playlist);
        Assert.All(room.Players, p => Assert.False(p.Connected));

        // The phone rejoins its seat with its saved token.
        var back = room.Join(null, null, h.P("Bob").Token);
        Assert.True(back.Ok);
        Assert.Equal(h.P("Bob").Id, back.Player!.Id);
        Assert.Equal(2, room.Players.Count);
    }

    [Fact]
    public void MidRound_RestoresAsThatRoundsIntro_WithPreRoundScores()
    {
        var h = new Harness().WithPlayers("Ann", "Bob", "Cat", "Dan");
        h.Room.Configure(h.P("Ann").Id, [NaughtyOrNiceGame.GameId, ReindeerQuizGame.GameId], null);
        h.Room.StartGame(h.P("Ann").Id);
        h.Room.Advance(h.P("Ann").Id);                    // intro → playing round 0
        while (h.Room.Stage == RoomStage.Playing) h.Room.Advance(h.P("Ann").Id);
        Assert.Equal(RoomStage.RoundResults, h.Room.Stage);
        h.Room.Advance(h.P("Ann").Id);                    // → intro round 1
        h.Room.Advance(h.P("Ann").Id);                    // → playing round 1
        var before = h.Room.Players.ToDictionary(p => p.Id, p => p.Score);

        // Four players pick four different choices, so someone scores mid-round. Then the server dies.
        string[] names = ["Ann", "Bob", "Cat", "Dan"];
        for (var i = 0; i < 4; i++) h.Act(h.P(names[i]), "answer", new { choice = i });
        Assert.Contains(h.Room.Players, p => p.Score > before[p.Id]);
        var state = h.Room.ExportState();

        var room = Restore(h, state);
        Assert.Equal(RoomStage.RoundIntro, room.Stage);
        Assert.Equal(1, room.RoundIndex);
        Assert.All(room.Players, p => Assert.Equal(before[p.Id], p.Score));
    }

    [Fact]
    public void Results_AndFinished_Restore()
    {
        var h = new Harness().WithPlayers("Ann", "Bob").StartGame(NaughtyOrNiceGame.GameId);
        while (h.Room.Stage == RoomStage.Playing) h.Room.Advance(h.P("Ann").Id);
        Assert.Equal(RoomStage.RoundResults, Restore(h, h.Room.ExportState()).Stage);

        h.Room.Advance(h.P("Ann").Id);
        Assert.Equal(RoomStage.Finished, h.Room.Stage);
        var room = Restore(h, h.Room.ExportState());
        Assert.Equal(RoomStage.Finished, room.Stage);
        Assert.Equal(h.P("Ann").Score, room.Players.Single(p => p.Name == "Ann").Score);
    }

    [Fact]
    public void StateVersion_ChangesOnStageAndPlayers_NotOnEveryTick()
    {
        var h = new Harness().WithPlayers("Ann");
        var v0 = h.Room.StateVersion;
        h.Room.Join("Bob", null);
        Assert.True(h.Room.StateVersion > v0);
        var v1 = h.Room.StateVersion;
        h.Wait(2);
        Assert.Equal(v1, h.Room.StateVersion);
    }

    [Fact]
    public void Restore_DropsGamesThatNoLongerExist()
    {
        var h = new Harness().WithPlayers("Ann");
        var state = h.Room.ExportState() with { Playlist = ["no-such-game", ReindeerQuizGame.GameId] };
        Assert.Equal([ReindeerQuizGame.GameId], Restore(h, state).Playlist);
    }
}
