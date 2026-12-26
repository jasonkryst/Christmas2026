using System.Globalization;
using NorthPole.Core.Content;
using NorthPole.Core.Games.CocoaEstimates;
using NorthPole.Core.Games.FibbingElves;
using NorthPole.Core.Games.MerryMinds;
using NorthPole.Core.Games.NaughtyOrNice;
using NorthPole.Core.Games.ReindeerQuiz;
using NorthPole.Core.Games.SketchySanta;
using NorthPole.Core.Games.SnowballShowdown;
using NorthPole.Core.Rooms;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Games;

public class ReindeerQuizTests
{
    private static ContentItem Q(string prompt, string answer) =>
        new(Guid.NewGuid(), ReindeerQuizGame.GameId, prompt, answer, ["W1", "W2", "W3"], null, []);

    [Fact]
    public void Quiz_FastCorrectAnswer_ScoresMoreThanSlow()
    {
        var content = new ListContent(Enumerable.Range(0, 7).Select(i => Q($"Q{i}", "RIGHT")).ToArray());
        var h = new Harness(content).WithPlayers("Fast", "Slow", "Wrong").StartGame(ReindeerQuizGame.GameId);
        var choices = h.HostRound().GetProperty("choices").EnumerateArray().Select(c => c.GetString()).ToList();
        var right = choices.IndexOf("RIGHT");
        var wrong = (right + 1) % 4;

        h.Wait(1); h.Act(h.P("Fast"), "answer", new { choice = right });
        h.Wait(8); h.Act(h.P("Slow"), "answer", new { choice = right });
        h.Act(h.P("Wrong"), "answer", new { choice = wrong }); // all answered → reveal now

        Assert.Equal("reveal", h.Phase);
        Assert.True(h.P("Fast").Score > h.P("Slow").Score);
        Assert.True(h.P("Slow").Score >= ReindeerQuizGame.BasePoints);
        Assert.Equal(0, h.P("Wrong").Score);
    }

    [Fact]
    public void Quiz_AdvancesOnDeadline()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(ReindeerQuizGame.GameId);
        Assert.Equal("question", h.Phase);
        h.Wait(ReindeerQuizGame.QuestionSeconds + 0.5);
        Assert.Equal("reveal", h.Phase);
        h.Wait(ReindeerQuizGame.RevealSeconds + 0.5);
        Assert.Equal("question", h.Phase);
        Assert.Equal(1, h.HostRound().GetProperty("index").GetInt32());
    }

    [Fact]
    public void Quiz_CannotChangeAnswer()
    {
        var content = new ListContent(Q("Q", "RIGHT"));
        var h = new Harness(content).WithPlayers("A", "B").StartGame(ReindeerQuizGame.GameId);
        var choices = h.HostRound().GetProperty("choices").EnumerateArray().Select(c => c.GetString()).ToList();
        var right = choices.IndexOf("RIGHT");
        h.Act(h.P("A"), "answer", new { choice = (right + 1) % 4 });
        h.Act(h.P("A"), "answer", new { choice = right });
        h.Act(h.P("B"), "answer", new { choice = 99 }); // invalid: ignored
        h.Wait(ReindeerQuizGame.QuestionSeconds + 0.5);
        Assert.Equal(0, h.P("A").Score);
    }
}

public class NaughtyOrNiceTests
{
    [Fact]
    public void Naughty_MajorityVoters_Score_AndCannotVoteSelf()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy", "Dee").StartGame(NaughtyOrNiceGame.GameId);
        h.Act(h.P("Ann"), "vote", new { playerId = h.P("Ann").Id }); // self: ignored
        h.Act(h.P("Ann"), "vote", new { playerId = h.P("Ben").Id });
        h.Act(h.P("Cy"), "vote", new { playerId = h.P("Ben").Id });
        h.Act(h.P("Dee"), "vote", new { playerId = h.P("Ben").Id });
        h.Act(h.P("Ben"), "vote", new { playerId = h.P("Cy").Id });
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(NaughtyOrNiceGame.MajorityPoints, h.P("Ann").Score);
        Assert.Equal(NaughtyOrNiceGame.MajorityPoints, h.P("Dee").Score);
        Assert.Equal(NaughtyOrNiceGame.StarPoints, h.P("Ben").Score);
        Assert.Equal(NaughtyOrNiceGame.MajorityPoints, h.P("Cy").Score);
    }

    [Fact]
    public void Naughty_AdvancesOnDeadline()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy").StartGame(NaughtyOrNiceGame.GameId);
        h.Wait(NaughtyOrNiceGame.VoteSeconds + 0.5);
        Assert.Equal("reveal", h.Phase);
    }
}

public class FibbingElvesTests
{
    private static ListContent Fact() => new(Enumerable.Range(0, 3).Select(i =>
        new ContentItem(Guid.NewGuid(), FibbingElvesGame.GameId, $"In Norway people hide their ___ ({i})", "Brooms", ["Shoes", "Spoons", "Socks"], null, [])).ToArray());

    [Fact]
    public void Fib_TruthIsRejected()
    {
        var h = new Harness(Fact()).WithPlayers("Ann", "Ben", "Cy").StartGame(FibbingElvesGame.GameId);
        h.Act(h.P("Ann"), "fib", new { text = "broom" });
        Assert.False(string.IsNullOrEmpty(h.PlayerRound(h.P("Ann")).GetProperty("error").GetString()));
        Assert.Equal("write", h.Phase);
    }

    [Fact]
    public void Fib_FoolingAndFindingTruth_Score()
    {
        var h = new Harness(Fact()).WithPlayers("Ann", "Ben", "Cy").StartGame(FibbingElvesGame.GameId);
        h.Act(h.P("Ann"), "fib", new { text = "Rubber chickens" });
        h.Act(h.P("Ben"), "fib", new { text = "Toothbrushes" });
        h.Act(h.P("Cy"), "fib", new { text = "Hamsters" });
        Assert.Equal("pick", h.Phase);

        int OptionId(string text) => h.HostRound().GetProperty("options").EnumerateArray()
            .First(o => o.GetProperty("text").GetString() == text).GetProperty("id").GetInt32();

        // Ann can't pick her own fib.
        Assert.DoesNotContain(h.PlayerRound(h.P("Ann")).GetProperty("options").EnumerateArray(), o => o.GetProperty("text").GetString() == "Rubber chickens");

        h.Act(h.P("Ann"), "pick", new { option = OptionId("Brooms") });
        h.Act(h.P("Ben"), "pick", new { option = OptionId("Rubber chickens") });
        h.Act(h.P("Cy"), "pick", new { option = OptionId("Rubber chickens") });
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(FibbingElvesGame.TruthPoints + 2 * FibbingElvesGame.FoolPoints, h.P("Ann").Score);
        Assert.Equal(0, h.P("Ben").Score);
    }

    [Fact]
    public void Fib_PadsOptionsWithHouseFibs_WhenFewPlayersWrite()
    {
        var h = new Harness(Fact()).WithPlayers("Ann", "Ben").StartGame(FibbingElvesGame.GameId);
        h.Wait(FibbingElvesGame.WriteSeconds + 0.5);
        Assert.Equal("pick", h.Phase);
        Assert.True(h.HostRound().GetProperty("options").GetArrayLength() >= FibbingElvesGame.MinOptions);
    }
}

public class MerryMindsTests
{
    [Fact]
    public void Merry_GroupsSimilarAnswers()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid(); var d = Guid.NewGuid();
        var groups = MerryMindsGame.GroupAnswers(new Dictionary<Guid, string>
        {
            [a] = "Gingerbread", [b] = "gingerbred", [c] = "Sugar cookies", [d] = "sugar cookie",
        });
        Assert.Equal(2, groups.Count);
        Assert.All(groups, g => Assert.Equal(2, g.Members.Count));
    }

    [Fact]
    public void Merry_HerdScoresMost_LonelyScoresNothing()
    {
        var h = new Harness().WithPlayers("A", "B", "C", "D", "E", "F").StartGame(MerryMindsGame.GameId);
        h.Act(h.P("A"), "answer", new { text = "Rudolph" });
        h.Act(h.P("B"), "answer", new { text = "rudolph" });
        h.Act(h.P("C"), "answer", new { text = "Rudolf" });
        h.Act(h.P("D"), "answer", new { text = "Dasher" });
        h.Act(h.P("E"), "answer", new { text = "Dasher!" });
        h.Act(h.P("F"), "answer", new { text = "Blitzen" });
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(MerryMindsGame.HerdPoints, h.P("A").Score);
        Assert.Equal(MerryMindsGame.HerdPoints, h.P("C").Score);
        Assert.Equal(MerryMindsGame.PackPoints, h.P("D").Score);
        Assert.Equal(0, h.P("F").Score);
    }
}

public class CocoaEstimatesTests
{
    [Fact]
    public void Cocoa_ClosestWins_BullseyeBonus_TiesShare()
    {
        var content = new ListContent(Enumerable.Range(0, 4).Select(i =>
            new ContentItem(Guid.NewGuid(), CocoaEstimatesGame.GameId, $"Q{i}", "100", [], null, [])).ToArray());
        var h = new Harness(content).WithPlayers("Exact", "Near", "Tie", "Far").StartGame(CocoaEstimatesGame.GameId);
        h.Act(h.P("Exact"), "guess", new { value = 100 });
        h.Act(h.P("Near"), "guess", new { value = 105 });
        h.Act(h.P("Tie"), "guess", new { value = 95 });
        h.Act(h.P("Far"), "guess", new { value = "5000" });
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(500 + 100 + 250, h.P("Exact").Score);
        Assert.Equal(300 + 100, h.P("Near").Score);
        Assert.Equal(300 + 100, h.P("Tie").Score);
        Assert.Equal(0, h.P("Far").Score);
    }

    [Fact]
    public void Cocoa_RejectsNonsense()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(CocoaEstimatesGame.GameId);
        h.Act(h.P("A"), "guess", new { value = "lots" });
        Assert.Equal(System.Text.Json.JsonValueKind.Null, h.PlayerRound(h.P("A")).GetProperty("myGuess").ValueKind);
    }
}

public class SnowballShowdownTests
{
    [Fact]
    public void Snowball_RateLimitsAutoClickers()
    {
        var h = new Harness().WithPlayers("Human", "Bot").StartGame(SnowballShowdownGame.GameId);
        h.Wait(SnowballShowdownGame.CountdownSeconds + 0.1);
        Assert.Equal("roll", h.Phase);
        for (var i = 0; i < 10; i++)
        {
            h.Act(h.P("Bot"), "tap", new { n = 30 });
            h.Act(h.P("Human"), "tap", new { n = 1 });
            h.Wait(0.1);
        }
        var bot = h.HostRound().GetProperty("lanes").EnumerateArray().First(l => l.GetProperty("player").GetProperty("name").GetString() == "Bot").GetProperty("size").GetInt32();
        // ~1 second of play: burst (20) + 15/s refill — nowhere near 300.
        Assert.InRange(bot, 1, (int)(SnowballShowdownGame.BurstCapacity + SnowballShowdownGame.TapsPerSecond * 1.2));
    }

    [Fact]
    public void Snowball_ThreeHeats_ThenFinishes()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(SnowballShowdownGame.GameId);
        var perHeat = SnowballShowdownGame.CountdownSeconds + SnowballShowdownGame.RollSeconds + SnowballShowdownGame.HeatResultSeconds;
        for (var i = 0; i < SnowballShowdownGame.Heats * perHeat * 10 + 50 && h.Room.Stage == RoomStage.Playing; i++)
        {
            if (h.Phase == "roll") h.Act(h.P("A"), "tap", new { n = 1 });
            h.Wait(0.1);
        }
        Assert.Equal(RoomStage.RoundResults, h.Room.Stage);
        Assert.True(h.P("A").Score > h.P("B").Score);
    }
}

public class SketchySantaTests
{
    private static ListContent Words() => new(Enumerable.Range(0, 10).Select(i =>
        new ContentItem(Guid.NewGuid(), SketchySantaGame.GameId, "Snowman", null, ["Frosty"], null, [])).ToArray());

    [Fact]
    public void Sketchy_CorrectGuess_ScoresGuesserAndArtist()
    {
        var h = new Harness(Words()).WithPlayers("A", "B", "C").StartGame(SketchySantaGame.GameId);
        var artistName = h.HostRound().GetProperty("artist").GetProperty("name").GetString()!;
        var artist = h.P(artistName);
        var guessers = h.Players.Where(p => p != artist).ToList();
        h.Act(artist, "choose", new { index = 0 });
        Assert.Equal("draw", h.Phase);

        h.Act(artist, "stroke", new { id = 1, c = "#d62828", w = 8, p = new[] { 10, 10, 20, 20 } });
        Assert.Equal(1, h.HostRound().GetProperty("strokeCount").GetInt32());

        h.Act(guessers[0], "guess", new { text = "snow man" });
        Assert.True(guessers[0].Score > 0);
        Assert.Equal(SketchySantaGame.ArtistPerGuess, artist.Score);
        h.Wait(1);
        h.Act(guessers[1], "guess", new { text = "frosty" });
        Assert.Equal("reveal", h.Phase); // everyone solved → early reveal
        Assert.True(guessers[0].Score > guessers[1].Score); // first + faster
    }

    [Fact]
    public void Sketchy_ArtistCannotGuess_AndBadStrokesIgnored()
    {
        var h = new Harness(Words()).WithPlayers("A", "B").StartGame(SketchySantaGame.GameId);
        var artist = h.P(h.HostRound().GetProperty("artist").GetProperty("name").GetString()!);
        h.Wait(SketchySantaGame.ChooseSeconds + 0.5); // auto-choose
        Assert.Equal("draw", h.Phase);
        h.Act(artist, "guess", new { text = "snowman" });
        Assert.Equal(0, artist.Score);
        h.Act(artist, "stroke", new { id = 1, c = "javascript:alert(1)", w = 999, p = new[] { 1, 2 } });
        var strokes = (System.Collections.IEnumerable)h.Room.QueryRound("strokes")!;
        Assert.Single(strokes.Cast<object>());
    }
}

public class SeedContentTests
{
    [Fact]
    public void Seed_EveryGameHasContent()
    {
        foreach (var info in NorthPole.Core.Games.GameCatalog.CreateDefault().All.Where(g => g.UsesContent))
            Assert.True(SeedContent.For(info.Id).Count >= 10, $"{info.Id} needs seed content");
    }

    [Fact]
    public void Seed_QuizItemsHaveThreeWrongAnswers() =>
        Assert.All(SeedContent.For(ReindeerQuizGame.GameId), q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Answer));
            Assert.True(q.Alternates.Count >= 3, q.Prompt);
            Assert.DoesNotContain(q.Answer, q.Alternates);
        });

    [Fact]
    public void Seed_FibsHaveBlankAndAnswer() =>
        Assert.All(SeedContent.For(FibbingElvesGame.GameId), f =>
        {
            Assert.Contains("___", f.Prompt);
            Assert.False(string.IsNullOrWhiteSpace(f.Answer));
            Assert.True(f.Alternates.Count >= 2, f.Prompt);
        });

    [Fact]
    public void Seed_EstimatesAreNumbers() =>
        Assert.All(SeedContent.For(CocoaEstimatesGame.GameId), q =>
            Assert.True(double.TryParse(q.Answer, NumberStyles.Float, CultureInfo.InvariantCulture, out _), q.Prompt));

    [Fact]
    public void Seed_TickerInterviewsNameTheSpeaker()
    {
        var items = SeedContent.For(NorthPole.Core.Games.GameCatalog.TickerInterviews.Id);
        Assert.True(items.Count >= 20);
        Assert.All(items, i => Assert.False(string.IsNullOrWhiteSpace(i.Answer), i.Prompt));
        Assert.Contains(NorthPole.Core.Games.GameCatalog.CreateDefault().ContentTypes, t => t.Id == "ticker-interviews");
    }
}

public class SleighSortTests
{
    private static Harness Setup()
    {
        var content = new ListContent(Enumerable.Range(0, 4).Select(i =>
            new ContentItem(Guid.NewGuid(), NorthPole.Core.Games.SleighSort.SleighSortGame.GameId, $"Q{i}", "1|2|3|4", ["a", "b", "c", "d"], null, [])).ToArray());
        return new Harness(content).WithPlayers("Perfect", "Half", "Junk").StartGame(NorthPole.Core.Games.SleighSort.SleighSortGame.GameId);
    }

    /// <summary>Card ids in the order that spells out the given item texts.</summary>
    private static int[] OrderFor(System.Text.Json.JsonElement round, params string[] texts) =>
        texts.Select(t => round.GetProperty("cards").EnumerateArray().First(c => c.GetProperty("text").GetString() == t).GetProperty("id").GetInt32()).ToArray();

    [Fact]
    public void SleighSort_ScoresSlotsAndPerfectBonus()
    {
        var h = Setup();
        var round = h.PlayerRound(h.P("Perfect"));
        h.Act(h.P("Perfect"), "lock", new { order = OrderFor(round, "a", "b", "c", "d") });
        h.Act(h.P("Junk"), "lock", new { order = new[] { 0, 0, 1, 2 } }); // not a permutation: ignored
        h.Wait(5);
        h.Act(h.P("Half"), "lock", new { order = OrderFor(round, "a", "b", "d", "c") });
        h.Act(h.P("Half"), "lock", new { order = OrderFor(round, "a", "b", "c", "d") }); // second lock ignored
        Assert.Equal("sort", h.Phase); // Junk hasn't locked validly
        h.Wait(31);
        Assert.Equal("reveal", h.Phase);
        Assert.True(h.P("Perfect").Score >= 400 + 200 + 190);
        Assert.Equal(200, h.P("Half").Score);
        Assert.Equal(0, h.P("Junk").Score);
    }

    [Fact]
    public void SleighSort_NeverStartsAlreadySorted()
    {
        var h = Setup();
        var texts = h.HostRound().GetProperty("cards").EnumerateArray().Select(c => c.GetProperty("text").GetString()).ToArray();
        Assert.NotEqual(new[] { "a", "b", "c", "d" }, texts);
    }
}

public class ChimneyDropTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 1000)]
    [InlineData(0.25, 500)]
    [InlineData(1.0, 0)]
    public void ChimneyDrop_TriangleWave(double fraction, double expected) =>
        Assert.Equal(expected, NorthPole.Core.Games.ChimneyDrop.ChimneyDropGame.PositionAt(fraction * 2, 2), 3);

    [Fact]
    public void ChimneyDrop_UsesClaimedTimeWithinLagWindow_AndOneDropEach()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(NorthPole.Core.Games.ChimneyDrop.ChimneyDropGame.GameId);
        Assert.Equal("ready", h.Phase);
        h.Wait(3.6);
        Assert.Equal("drop", h.Phase);
        var round = h.HostRound();
        var start = round.GetProperty("dropStart").GetInt64();
        var target = round.GetProperty("target").GetInt32();
        var period = round.GetProperty("period").GetDouble();
        // Time (on the way out) at which the present is exactly over the chimney.
        var hitMs = start + (long)(target / 1000.0 * (period / 2) * 1000);
        while (DateTimeOffset.FromUnixTimeMilliseconds(hitMs) < h.Clock.Now - TimeSpan.FromSeconds(1)) hitMs += (long)(period * 1000);
        h.Clock.Now = DateTimeOffset.FromUnixTimeMilliseconds(hitMs).AddMilliseconds(400); // tap arrives 400 ms late
        h.Act(h.P("A"), "drop", new { at = hitMs });
        h.Act(h.P("A"), "drop", new { at = hitMs }); // second drop ignored
        Assert.Equal(600, h.P("A").Score);
        h.Act(h.P("B"), "drop", new { at = 0 }); // absurd claim → clamped, still one drop
        Assert.Equal("result", h.Phase);
    }
}

public class SecretSantaTests
{
    [Fact]
    public void SecretSanta_GuessersScore_AuthorEarnsForFooling()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy").StartGame(NorthPole.Core.Games.SecretSanta.SecretSantaGame.GameId);
        Assert.Equal("write", h.Phase);
        h.Act(h.P("Ann"), "write", new { text = "A pony" });
        h.Act(h.P("Ben"), "write", new { text = "Socks" });
        h.Act(h.P("Cy"), "write", new { text = "   " }); // blank ignored
        Assert.Equal("write", h.Phase);
        h.Act(h.P("Cy"), "write", new { text = "A drone" });
        Assert.Equal("guess", h.Phase);

        var round = h.HostRound();
        var text = round.GetProperty("text").GetString();
        var author = text == "A pony" ? h.P("Ann") : text == "Socks" ? h.P("Ben") : h.P("Cy");
        var others = h.Players.Where(p => p != author).ToList();
        h.Act(author, "guess", new { playerId = others[0].Id }); // authors can't guess their own
        h.Act(others[0], "guess", new { playerId = author.Id });   // right
        h.Act(others[1], "guess", new { playerId = others[0].Id }); // wrong → author fooled one
        Assert.Equal("unmask", h.Phase);
        Assert.Equal(200, others[0].Score);
        Assert.Equal(0, others[1].Score);
        Assert.Equal(100, author.Score);
    }

    [Fact]
    public void SecretSanta_SkipsWhenTooFewAnswers()
    {
        var h = new Harness().WithPlayers("Ann", "Ben", "Cy", "Di", "Ed", "Flo").StartGame(NorthPole.Core.Games.SecretSanta.SecretSantaGame.GameId);
        h.Act(h.P("Ann"), "write", new { text = "Only me" });
        h.Wait(61);
        Assert.NotEqual("guess", h.Phase); // a single answer has nobody to guess between
    }
}

public class OddElfOutTests
{
    private static Harness Setup() =>
        new Harness(new ListContent(Enumerable.Range(0, 3).Select(i =>
            new ContentItem(Guid.NewGuid(), NorthPole.Core.Games.OddElfOut.OddElfOutGame.GameId, "Reindeer", "Moose", [], null, [])).ToArray()))
        .WithPlayers("Ann", "Ben", "Cy", "Di").StartGame(NorthPole.Core.Games.OddElfOut.OddElfOutGame.GameId);

    [Fact]
    public void OddElfOut_OneOddWord_CluesCantGiveItAway_VotesScore()
    {
        var h = Setup();
        var words = h.Players.ToDictionary(p => p, p => h.PlayerRound(p).GetProperty("word").GetString());
        var groups = words.GroupBy(kv => kv.Value).OrderBy(g => g.Count()).ToList();
        Assert.Equal(2, groups.Count);
        var odd = groups[0].Single().Key;              // the one player with the different word
        var normals = h.Players.Where(p => p != odd).ToList();

        h.Act(normals[0], "clue", new { text = words[normals[0]] });      // saying your own word is refused
        Assert.Equal(System.Text.Json.JsonValueKind.Null, h.PlayerRound(normals[0]).GetProperty("myClue").ValueKind);
        foreach (var p in h.Players) h.Act(p, "clue", new { text = "antlers forest" }); // only the first word counts
        Assert.Equal("vote", h.Phase);
        Assert.Equal("antlers", h.PlayerRound(odd).GetProperty("myClue").GetString());

        // Two normals spot the odd elf, one is fooled, the odd elf blames someone.
        h.Act(normals[0], "vote", new { playerId = odd.Id });
        h.Act(normals[1], "vote", new { playerId = odd.Id });
        h.Act(normals[2], "vote", new { playerId = normals[0].Id });
        h.Act(odd, "vote", new { playerId = odd.Id });                     // can't vote for yourself
        h.Act(odd, "vote", new { playerId = normals[0].Id });
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(250, normals[0].Score);
        Assert.Equal(250, normals[1].Score);
        Assert.Equal(0, normals[2].Score);
        Assert.Equal(100 + 300, odd.Score);                                 // dodged one vote, and a 2–2 tie means they escaped
    }
}

public class GiftAuctionTests
{
    [Fact]
    public void GiftAuction_HighestBidWins_PaysAndScores_SavingsAtEnd()
    {
        var id = NorthPole.Core.Games.GiftAuction.GiftAuctionGame.GameId;
        var content = new ListContent(
            new ContentItem(Guid.NewGuid(), id, "hint", "Treasure", [], "700", []),
            new ContentItem(Guid.NewGuid(), id, "hint", "Coal", [], "-300", []));
        var h = new Harness(content).WithPlayers("Ann", "Ben");
        h.StartGame(id);
        var first = h.HostRound();
        h.Act(h.P("Ann"), "bid", new { amount = 2000 });   // more than you have: ignored
        h.Act(h.P("Ann"), "bid", new { amount = 400 });
        h.Act(h.P("Ben"), "bid", new { amount = 400 });    // tie → Ann bid first
        Assert.Equal("reveal", h.Phase);
        var lot1Value = h.HostRound().GetProperty("value").GetInt32();
        Assert.Equal(lot1Value, h.P("Ann").Score);
        h.Wait(9.5);
        Assert.Equal("bid", h.Phase);
        h.Act(h.P("Ben"), "bid", new { amount = 100 });
        h.Act(h.P("Ann"), "bid", new { amount = 0 });
        h.Wait(9.5);                                        // reveal → savings
        Assert.Equal("savings", h.Phase);
        var lot2Value = 400 - lot1Value; // the other lot (700 or -300 → sums to 400)
        Assert.Equal(lot1Value + 180, h.P("Ann").Score);   // 600 bucks left × 0.3
        Assert.Equal(lot2Value + 270, h.P("Ben").Score);   // 900 bucks left × 0.3
    }
}

public class ElfTelephoneTests
{
    [Fact]
    public void ElfTelephone_ChainsPassAround_MatchesScore()
    {
        var src = NorthPole.Core.Games.ElfTelephone.ElfTelephoneGame.WordSource;
        var content = new ListContent(new[] { "Snowman", "Reindeer", "Candy cane", "Sleigh" }
            .Select(w => new ContentItem(Guid.NewGuid(), src, w, null, [], null, [])).ToArray());
        var h = new Harness(content).WithPlayers("Ann", "Ben", "Cy", "Di").StartGame(NorthPole.Core.Games.ElfTelephone.ElfTelephoneGame.GameId);
        Assert.Equal("draw", h.Phase);
        var words = h.Players.ToDictionary(p => p, p => h.PlayerRound(p).GetProperty("text").GetString()!);
        Assert.Equal(4, words.Values.Distinct().Count());

        foreach (var p in h.Players)
        {
            h.Act(p, "stroke", new { c = "#c8102e", w = 8, p = new[] { 10, 10, 500, 500 } });
            h.Act(p, "stroke", new { c = "#nope", w = 999, p = new[] { 1, 2, 3 } });   // odd count trimmed, colour reset
            h.Act(p, "done", new { });
        }
        Assert.Equal("guess", h.Phase);
        // Each guesser sees the previous seat's drawing and types the right word for it.
        for (var i = 0; i < 4; i++)
        {
            var me = h.Players[i];
            var view = h.PlayerRound(me);
            Assert.Equal(2, view.GetProperty("strokes").GetArrayLength());
            var drawer = h.Players[(i + 3) % 4];
            h.Act(me, "guess", new { text = words[drawer].ToLowerInvariant() });
        }
        Assert.Equal("draw", h.Phase);
        Assert.Equal(words[h.Players[2]], h.PlayerRound(h.Players[0]).GetProperty("text").GetString(), ignoreCase: true);
        foreach (var p in h.Players) { h.Act(p, "stroke", new { p = new[] { 0, 0, 9, 9 } }); h.Act(p, "done", new { }); }
        // Last guess round: Ann gets it right, the rest shrug by timing out.
        var annSource = h.PlayerRound(h.Players[0]);
        Assert.Equal(System.Text.Json.JsonValueKind.Array, annSource.GetProperty("strokes").ValueKind);
        h.Wait(31);
        Assert.Equal("reveal", h.Phase);
        Assert.Equal(5, h.HostRound().GetProperty("entries").GetArrayLength());
        Assert.Equal(150, h.Players[0].Score);   // chain 0 is scored as it's revealed: Ann drew, Ben guessed
        Assert.Equal(150, h.Players[1].Score);
        for (var i = 0; i < 4; i++) h.Wait(17);
        Assert.Equal(RoomStage.RoundResults, h.Room.Stage);
        // Every first guess was right → each player earned a match as guesser and as drawer.
        Assert.All(h.Players, p => Assert.True(p.Score >= 300, $"{p.Name} {p.Score}"));
    }
}

public class ShelfShuffleTests
{
    private const string Id = NorthPole.Core.Games.ShelfShuffle.ShelfShuffleGame.GameId;

    private static Harness Setup() => new Harness().WithPlayers("Fast", "Slow", "Wrong").StartGame(Id);

    /// <summary>Ticks until the phase changes (no drift from guessing durations); returns seconds waited.</summary>
    private static double Until(Harness h, string phase, double max = 40)
    {
        var waited = 0.0;
        while (h.Phase != phase && waited < max) { h.Wait(0.1); waited += 0.1; }
        Assert.Equal(phase, h.Phase);
        return waited;
    }

    private static void ToGuess(Harness h)
    {
        Assert.Equal("look", h.Phase);
        var size = h.HostRound().GetProperty("size").GetInt32();
        var look = Until(h, "dark");
        Assert.InRange(look, 6 + (size - 6) * 0.5 - 0.2, 6 + (size - 6) * 0.5 + 0.2); // look time grows with the shelf
        Until(h, "guess", 2);
    }

    [Fact]
    public void ShelfShuffle_HidesChoicesUntilLightsReturn_AndScoresSpeed()
    {
        var h = Setup();
        Assert.Equal(System.Text.Json.JsonValueKind.Null, h.PlayerRound(h.P("Fast")).GetProperty("choices").ValueKind);
        var before = h.HostRound().GetProperty("items").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Equal(6, before.Length);
        Assert.All(before, Assert.NotNull);
        ToGuess(h);

        var host = h.HostRound();
        var after = host.GetProperty("items").EnumerateArray().Select(e => e.ValueKind == System.Text.Json.JsonValueKind.Null ? null : e.GetString()).ToArray();
        Assert.Single(after, e => e is null);
        var gone = before.Except(after).Single();
        var choices = h.PlayerRound(h.P("Fast")).GetProperty("choices").EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Equal(4, choices.Length);
        Assert.Contains(gone, choices);
        // Decoys were never on the shelf.
        Assert.All(choices.Where(c => c != gone), c => Assert.DoesNotContain(c, before));
        Assert.False(host.TryGetProperty("choices", out var hc) && hc.ValueKind != System.Text.Json.JsonValueKind.Null, "TV must not show choices before the reveal");

        var right = Array.IndexOf(choices, gone);
        h.Act(h.P("Fast"), "answer", new { choice = right });
        h.Wait(6);
        h.Act(h.P("Slow"), "answer", new { choice = right });
        h.Act(h.P("Wrong"), "answer", new { choice = (right + 1) % 4 });
        Assert.Equal("reveal", h.Phase); // everyone answered: ends early
        Assert.True(h.P("Fast").Score > h.P("Slow").Score);
        Assert.True(h.P("Slow").Score >= 500);
        Assert.Equal(0, h.P("Wrong").Score);
        Assert.Equal(gone, h.HostRound().GetProperty("missing").GetString());
    }

    [Fact]
    public void ShelfShuffle_ShelfGrowsAndLaterRoundsRearrange()
    {
        var h = Setup();
        var sizes = new List<int>();
        var shuffled = new List<bool>();
        for (var r = 0; r < 5; r++)
        {
            var round = h.HostRound();
            sizes.Add(round.GetProperty("size").GetInt32());
            shuffled.Add(round.GetProperty("shuffled").GetBoolean());
            ToGuess(h);
            Until(h, "reveal"); // nobody answers
            if (r < 4) Until(h, "look");
            else h.Wait(6.2);
        }
        Assert.Equal(new[] { 6, 8, 10, 12, 14 }, sizes);
        Assert.Equal(new[] { false, false, false, true, true }, shuffled);
        Assert.NotEqual(NorthPole.Core.Rooms.RoomStage.Playing, h.Room.Stage); // game over after 5 shelves
    }
}

public class CookieJarTests
{
    private const string Id = NorthPole.Core.Games.CookieJar.CookieJarGame.GameId;

    private static NorthPole.Core.Games.CookieJar.CookieJarGame Game(Harness h) =>
        (NorthPole.Core.Games.CookieJar.CookieJarGame)h.Room.CurrentModule!;

    private static double Until(Harness h, string phase, double max = 40)
    {
        var waited = 0.0;
        while (h.Phase != phase && waited < max) { h.Wait(0.1); waited += 0.1; }
        Assert.Equal(phase, h.Phase);
        return waited;
    }

    [Fact]
    public void Pot_StartsAtZeroAndClimbsFasterOverTime()
    {
        Assert.Equal(0, NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(0));
        var a = NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(5) - NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(0);
        var b = NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(10) - NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(5);
        Assert.True(b > a);
        Assert.Equal(0, NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(7.3) % 10);
    }

    [Fact]
    public void CookieJar_CaughtPlayersGetNothing_StashersKeepTheirCookies_BravestGetsBonus()
    {
        var h = new Harness().WithPlayers("Early", "Brave", "Greedy").StartGame(Id);
        Until(h, "grab", 4);
        var catchAt = Game(h).CatchAfterForTests;
        // The secret catch time is nowhere in what the TV or phones receive.
        Assert.False(h.HostRound().GetProperty("finalPot").ValueKind == System.Text.Json.JsonValueKind.Number);
        Assert.False(h.PlayerRound(h.P("Greedy")).GetProperty("finalPot").ValueKind == System.Text.Json.JsonValueKind.Number);
        var opts = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        Assert.Equal(0, System.Text.Json.JsonSerializer.SerializeToElement(h.Room.HostView(), opts).GetProperty("phaseEndsAt").GetInt64());
        Assert.Equal(0, System.Text.Json.JsonSerializer.SerializeToElement(h.Room.PlayerView(h.P("Greedy").Id), opts).GetProperty("phaseEndsAt").GetInt64());

        h.Wait(Math.Min(1.0, catchAt / 3));
        h.Act(h.P("Early"), "stash", new { });
        h.Wait(Math.Min(1.0, catchAt / 3));
        h.Act(h.P("Brave"), "stash", new { });
        var early = h.PlayerRound(h.P("Early")).GetProperty("myStash").GetInt32();
        var brave = h.PlayerRound(h.P("Brave")).GetProperty("myStash").GetInt32();
        Assert.True(brave >= early);
        Assert.Equal("grab", h.Phase); // Greedy is still in

        Until(h, "result", catchAt + 1);
        var host = h.HostRound();
        Assert.True(host.GetProperty("caught").GetBoolean());
        Assert.Equal(NorthPole.Core.Games.CookieJar.CookieJarGame.Pot(catchAt), host.GetProperty("finalPot").GetInt32());
        Assert.Equal(0, h.P("Greedy").Score);
        Assert.Equal(early + (early == brave ? 200 : 0), h.P("Early").Score);
        Assert.Equal(brave + (brave > 0 ? 200 : 0), h.P("Brave").Score);
    }

    [Fact]
    public void CookieJar_EveryoneStashed_EndsTheJarEarly_ThenAllJarsPlay()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(Id);
        for (var jar = 0; jar < 5; jar++)
        {
            Assert.Equal(jar, h.HostRound().GetProperty("index").GetInt32());
            Until(h, "grab", 4);
            h.Act(h.P("A"), "stash", new { });
            h.Act(h.P("A"), "stash", new { }); // a second tap does nothing
            h.Act(h.P("B"), "stash", new { });
            Assert.Equal("result", h.Phase);
            Assert.False(h.HostRound().GetProperty("caught").GetBoolean());
            if (jar < 4) Until(h, "ready", 7);
        }
        h.Wait(7);
        Assert.NotEqual(NorthPole.Core.Rooms.RoomStage.Playing, h.Room.Stage);
    }
}
