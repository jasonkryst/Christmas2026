using NorthPole.Core.Rooms;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Rooms;

public class RoomTests
{
    [Fact]
    public void Room_Join_RejectsWhenFull()
    {
        var h = new Harness();
        for (var i = 0; i < Room.MaxPlayers; i++) Assert.True(h.Room.Join($"Elf{i}", null).Ok);
        var eleventh = h.Room.Join("Late Larry", null);
        Assert.False(eleventh.Ok);
        Assert.Contains("full", eleventh.Error);
    }

    [Fact]
    public void Room_Configure_ReorderingEveryGameKeepsThemAll()
    {
        // The default playlist is every game; reordering it must not silently drop the last ones.
        var h = new Harness().WithPlayers("Head");
        var all = h.Room.Playlist.ToList();
        Assert.True(all.Count <= Room.MaxRounds, "MaxRounds must stay above the number of games");
        var reordered = all.Skip(1).Append(all[0]).ToList(); // move the first game to the end
        Assert.Null(h.Room.Configure(h.P("Head").Id, reordered, null));
        Assert.Equal(reordered, h.Room.Playlist);
    }

    [Fact]
    public void Room_Join_DuplicateName_GetsSuffix()
    {
        var h = new Harness().WithPlayers("Mia", "mia", "MIA");
        Assert.Equal(["Mia", "mia 2", "MIA 3"], h.Players.Select(p => p.Name));
    }

    [Fact]
    public void Room_Join_RequiresName_AndTrimsLongNames()
    {
        var h = new Harness();
        Assert.False(h.Room.Join("   ", null).Ok);
        var p = h.Room.Join("Bartholomew the Magnificent", null).Player!;
        Assert.True(p.Name.Length <= Room.MaxNameLength);
    }

    [Fact]
    public void Room_Join_AvatarsAreUnique()
    {
        var h = new Harness();
        var a = h.Room.Join("A", "penguin").Player!;
        var b = h.Room.Join("B", "penguin").Player!;
        Assert.Equal("penguin", a.Avatar);
        Assert.NotEqual("penguin", b.Avatar);
    }

    [Fact]
    public void Room_Rejoin_WithToken_KeepsScore()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        var ann = h.P("Ann");
        ann.Score = 1200;
        h.Room.SetConnected(ann.Id, false);
        var again = h.Room.Join("Whatever", null, ann.Token);
        Assert.True(again.Ok);
        Assert.Same(ann, again.Player);
        Assert.Equal(1200, again.Player!.Score);
        Assert.True(again.Player.Connected);
        Assert.Equal(3, h.Room.Players.Count);
    }

    [Fact]
    public void Room_HeadElf_TransfersOnLeave()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        Assert.Equal(h.P("Ann").Id, h.Room.HeadElfId);
        h.Room.SetConnected(h.P("Ann").Id, false);
        Assert.Equal(h.P("Ben").Id, h.Room.HeadElfId);
        h.Room.SetConnected(h.P("Ann").Id, true);
        Assert.Equal(h.P("Ann").Id, h.Room.HeadElfId);
    }

    [Fact]
    public void Room_OnlyHeadElf_CanStart()
    {
        var h = new Harness().WithPlayers("Ann", "Ben");
        Assert.NotNull(h.Room.StartGame(h.P("Ben").Id));
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        Assert.Equal(RoomStage.RoundIntro, h.Room.Stage);
    }

    [Fact]
    public void Room_FullParty_RunsToFinish_OnTimersAlone()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        for (var i = 0; i < 60 * 60 * 10 && h.Room.Stage != RoomStage.Finished; i++) { h.Clock.Advance(0.1); h.Room.Tick(); }
        Assert.Equal(RoomStage.Finished, h.Room.Stage);
        Assert.Equal(1, h.Observer.GamesEnded);
    }

    [Fact]
    public void Room_PlayAgain_ResetsScoresAndGameId()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        h.StartGame("reindeer-quiz");
        h.P("Ann").Score = 999;
        Assert.Null(h.Room.EndGame(h.P("Ann").Id));
        var oldGame = h.Room.GameId;
        Assert.Null(h.Room.PlayAgain(h.P("Ann").Id));
        Assert.Equal(RoomStage.Lobby, h.Room.Stage);
        Assert.NotEqual(oldGame, h.Room.GameId);
        Assert.All(h.Room.Players, p => Assert.Equal(0, p.Score));
    }

    [Fact]
    public void Room_LateJoiner_SpectatesCurrentRound()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        h.StartGame("reindeer-quiz");
        var late = h.Room.Join("Dee", null).Player!;
        var view = System.Text.Json.JsonSerializer.SerializeToElement(h.Room.PlayerView(late.Id), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.True(view.GetProperty("spectating").GetBoolean());
    }

    [Fact]
    public void Room_Snapshot_OnlyWhenDirty()
    {
        var h = new Harness().WithPlayers("Ann");
        Assert.NotNull(h.Room.TakeSnapshot());
        Assert.Null(h.Room.TakeSnapshot());
        h.Room.Join("Ben", null);
        Assert.NotNull(h.Room.TakeSnapshot());
    }

    [Fact]
    public void ContentProvider_FallsBackWhenEmpty()
    {
        // EmptyContent has nothing, so every game must fall back to built-in seed content.
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        h.StartGame("reindeer-quiz");
        Assert.Equal("question", h.Phase);
        Assert.False(string.IsNullOrEmpty(h.HostRound().GetProperty("prompt").GetString()));
    }

    [Fact]
    public void RoomManager_Codes_AreFourLettersWithoutIorO()
    {
        var mgr = new RoomManager(NorthPole.Core.Games.GameCatalog.CreateDefault(), new FakeClock(), new EmptyContent(), NullRoomObserver.Instance);
        for (var i = 0; i < 200; i++)
        {
            var code = mgr.Create().Code;
            Assert.Matches("^[A-HJ-NP-Z]{4}$", code);
        }
        Assert.NotNull(mgr.Find(mgr.Rooms.First().Code.ToLowerInvariant()));
    }
}

public class NotesAndNewsTests
{
    private static System.Text.Json.JsonElement View(Harness h, object v) =>
        System.Text.Json.JsonSerializer.SerializeToElement(v, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

    [Fact]
    public void Notes_PrivateAnonymousAndBroadcast_WithCooldown()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy");
        Assert.Null(h.Room.SendNote(h.P("Ann").Id, h.P("Ben").Id, "nice hat", anonymous: true));
        Assert.NotNull(h.Room.SendNote(h.P("Ann").Id, null, "too soon", anonymous: false)); // cooldown
        h.Clock.Advance(9);
        Assert.Null(h.Room.SendNote(h.P("Ann").Id, null, "Merry Christmas all!", anonymous: false));
        Assert.NotNull(h.Room.SendNote(h.P("Ben").Id, h.P("Ben").Id, "me", anonymous: false)); // not to yourself
        Assert.NotNull(h.Room.SendNote(h.P("Cy").Id, null, "   ", anonymous: false)); // empty

        var ben = View(h, h.Room.PlayerView(h.P("Ben").Id)!).GetProperty("inbox");
        Assert.Equal(2, ben.GetArrayLength());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, ben[0].GetProperty("from").ValueKind); // anonymous
        Assert.Equal("Ann", ben[1].GetProperty("from").GetProperty("name").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, View(h, h.Room.PlayerView(h.P("Ann").Id)!).GetProperty("inbox").ValueKind);

        var news = View(h, h.Room.HostView()).GetProperty("news").EnumerateArray().Select(n => n.GetProperty("text").GetString()).ToList();
        Assert.Contains(news, t => t!.Contains("Merry Christmas all!"));
        Assert.DoesNotContain(news, t => t!.Contains("nice hat")); // private stays private
    }
}

public class DoubleFinaleTests
{
    private static int RunToFinaleAndGuess(bool doubleFinale)
    {
        var id = NorthPole.Core.Games.CocoaEstimates.CocoaEstimatesGame.GameId;
        var content = new ListContent(Enumerable.Range(0, 8).Select(i =>
            new NorthPole.Core.Content.ContentItem(Guid.NewGuid(), id, $"Q{i}", "100", [], null, [])).ToArray());
        var h = new Harness(content).WithPlayers("Ann", "Ben");
        Assert.Null(h.Room.Configure(h.Players[0].Id, [id, id], null, doubleFinale));
        Assert.Null(h.Room.StartGame(h.Players[0].Id));
        for (var i = 0; i < 200; i++)
        {
            var v = System.Text.Json.JsonSerializer.SerializeToElement(h.Room.HostView(), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
            if (v.GetProperty("roundIndex").GetInt32() == 1 && h.Room.Stage == RoomStage.Playing) break;
            h.Room.Advance(h.Players[0].Id);
        }
        Assert.Equal(RoomStage.Playing, h.Room.Stage);
        var before = h.P("Ann").Score;
        h.Act(h.P("Ann"), "guess", new { value = 100 });
        h.Act(h.P("Ben"), "guess", new { value = 900 });
        return h.P("Ann").Score - before;
    }

    [Fact]
    public void Finale_ScoresDouble_WhenOn() => Assert.Equal(2 * (500 + 100 + 250), RunToFinaleAndGuess(true));

    [Fact]
    public void Finale_ScoresNormally_WhenOff() => Assert.Equal(500 + 100 + 250, RunToFinaleAndGuess(false));
}

public class PartyAwardsTests
{
    [Fact]
    public void Awards_GoToWhoEarnedThem_AtTheEnd()
    {
        var id = NorthPole.Core.Games.CocoaEstimates.CocoaEstimatesGame.GameId;
        var content = new ListContent(Enumerable.Range(0, 4).Select(i =>
            new NorthPole.Core.Content.ContentItem(Guid.NewGuid(), id, $"Q{i}", "100", [], null, [])).ToArray());
        var h = new Harness(content).WithPlayers("Ann", "Ben").StartGame(id);
        h.Act(h.P("Ann"), "guess", new { value = 100 });
        h.Act(h.P("Ben"), "guess", new { value = 5000 });
        var json = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, System.Text.Json.JsonSerializer.SerializeToElement(h.Room.HostView(), json).GetProperty("awards").ValueKind);
        Assert.Null(h.Room.EndGame(h.Players[0].Id));
        var awards = System.Text.Json.JsonSerializer.SerializeToElement(h.Room.HostView(), json).GetProperty("awards");
        var calc = awards.EnumerateArray().Single(a => a.GetProperty("title").GetString() == "Human Calculator");
        Assert.Equal("Ann", calc.GetProperty("player").GetProperty("name").GetString());
    }
}

public class SurprisesTests
{
    private const string Cocoa = NorthPole.Core.Games.CocoaEstimates.CocoaEstimatesGame.GameId;

    private static Harness Party(params string[] names)
    {
        var content = new ListContent(Enumerable.Range(0, 20).Select(i =>
            new NorthPole.Core.Content.ContentItem(Guid.NewGuid(), Cocoa, $"Q{i}", "100", [], null, [])).ToArray());
        var h = new Harness(content).WithPlayers(names);
        h.Room.GiftChance = 0;
        h.Room.MissionChance = 0;
        Assert.Null(h.Room.Configure(h.Players[0].Id, [Cocoa, Cocoa, Cocoa], null, doubleFinale: false));
        return h;
    }

    private static System.Text.Json.JsonElement View(Harness h, NorthPole.Core.Players.Player p) =>
        System.Text.Json.JsonSerializer.SerializeToElement(h.Room.PlayerView(p.Id), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

    /// <summary>Plays the current Cocoa round with the given guesses until results show.</summary>
    private static void PlayRound(Harness h, Dictionary<string, int> guesses)
    {
        for (var i = 0; i < 60 && h.Room.Stage != RoomStage.Playing; i++) h.Room.Advance(h.Players[0].Id);
        for (var q = 0; q < 50 && h.Room.Stage == RoomStage.Playing; q++)
        {
            foreach (var (name, value) in guesses) h.Act(h.P(name), "guess", new { value });
            h.Wait(1);
            h.Room.Advance(h.Players[0].Id);
        }
        Assert.Equal(RoomStage.RoundResults, h.Room.Stage);
    }

    [Fact]
    public void SideBet_PaysWhenYourPickWinsTheNextGame()
    {
        var h = Party("Ann", "Ben", "Cat");
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        Assert.NotNull(h.Room.PlaceBet(h.P("Ben").Id, h.P("Ann").Id)); // not open during the intro
        PlayRound(h, new() { ["Ann"] = 500, ["Ben"] = 500, ["Cat"] = 500 });
        Assert.NotEqual(System.Text.Json.JsonValueKind.Null, View(h, h.P("Ben")).GetProperty("surprises").GetProperty("bet").ValueKind);
        Assert.Null(h.Room.PlaceBet(h.P("Ben").Id, h.P("Ann").Id));
        Assert.Null(h.Room.PlaceBet(h.P("Cat").Id, h.P("Ben").Id));
        var ben = h.P("Ben").Score; var cat = h.P("Cat").Score;
        PlayRound(h, new() { ["Ann"] = 100, ["Ben"] = 900, ["Cat"] = 900 }); // Ann wins game 2
        Assert.Contains(h.Observer.Awards, a => a.Player == "Ben" && a.Reason == "side-bet" && a.Points == Room.BetPoints);
        Assert.DoesNotContain(h.Observer.Awards, a => a.Player == "Cat" && a.Reason == "side-bet");
        Assert.Contains(View(h, h.P("Ben")).GetProperty("inbox").EnumerateArray(), n => n.GetProperty("text").GetString()!.Contains("paid off"));
    }

    [Fact]
    public void MysteryGift_GoesToTheBottomHalf()
    {
        var h = Party("Ann", "Ben", "Cat", "Dee");
        h.Room.GiftChance = 1;
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        PlayRound(h, new() { ["Ann"] = 100, ["Ben"] = 100, ["Cat"] = 9000, ["Dee"] = 9000 });
        var gift = Assert.Single(h.Observer.Awards, a => a.Reason == "mystery-gift");
        Assert.Contains(gift.Player, new[] { "Cat", "Dee" });
        Assert.InRange(gift.Points, 100, 300);
    }

    [Fact]
    public void Surprises_Off_MeansNoGiftsBetsOrMissions()
    {
        var h = Party("Ann", "Ben", "Cat");
        h.Room.GiftChance = 1; h.Room.MissionChance = 1;
        Assert.Null(h.Room.Configure(h.P("Ann").Id, null, null, surprises: false));
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        PlayRound(h, new() { ["Ann"] = 100, ["Ben"] = 500, ["Cat"] = 900 });
        Assert.NotNull(h.Room.PlaceBet(h.P("Ben").Id, h.P("Ann").Id));
        Assert.DoesNotContain(h.Observer.Awards, a => a.Reason is "mystery-gift" or "side-bet");
        Assert.All(h.Players, p => Assert.Equal(System.Text.Json.JsonValueKind.Null, View(h, p).GetProperty("surprises").GetProperty("mission").ValueKind));
    }

    [Fact]
    public void Mission_OnlyTheHeadElfJudges_AndSuccessPays()
    {
        var h = Party("Ann", "Ben", "Cat");
        h.Room.MissionChance = 1;
        Assert.Null(h.Room.StartGame(h.P("Ann").Id)); // intro of game 1 hands out a mission
        var agent = h.Players.Single(p => View(h, p).GetProperty("surprises").GetProperty("mission").ValueKind == System.Text.Json.JsonValueKind.String);
        Assert.NotEqual("Ann", agent.Name); // never the Head Elf, who judges
        Assert.Equal(agent.Name, View(h, h.P("Ann")).GetProperty("surprises").GetProperty("judge").GetProperty("name").GetString());
        Assert.NotNull(h.Room.JudgeMission(agent.Id, true));
        var before = agent.Score;
        Assert.Null(h.Room.JudgeMission(h.P("Ann").Id, true));
        Assert.Equal(before + Room.MissionPoints, agent.Score);
        Assert.NotNull(h.Room.JudgeMission(h.P("Ann").Id, true)); // already judged
    }

    [Fact]
    public void RoundEnd_SendsEachPlayerOneWhisper()
    {
        var h = Party("Ann", "Ben", "Cat");
        Assert.Null(h.Room.StartGame(h.P("Ann").Id));
        PlayRound(h, new() { ["Ann"] = 100, ["Ben"] = 500, ["Cat"] = 900 });
        foreach (var p in h.Players)
        {
            var notes = View(h, p).GetProperty("inbox").EnumerateArray().Where(n => n.GetProperty("from").GetProperty("name").GetString() == "North Pole News").ToList();
            Assert.Single(notes);
        }
    }
}
