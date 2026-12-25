using NorthPole.Core.Games;
using NorthPole.Core.Games.ReindeerQuiz;
using NorthPole.Core.Games.OddElfOut;
using NorthPole.Core.Tests.Support;

namespace NorthPole.Core.Tests.Games;

public class GameSettingsTests
{
    [Fact]
    public void Overrides_ChangeRoundCountAndTimer()
    {
        var settings = new FixedSettings(ReindeerQuizGame.GameId, new() { ["questions"] = 3, ["seconds"] = 10 });
        var h = new Harness(settings: settings).WithPlayers("A", "B").StartGame(ReindeerQuizGame.GameId);
        Assert.Equal(3, h.HostRound().GetProperty("total").GetInt32());
        h.Wait(9.5);
        Assert.Equal("question", h.Phase);
        h.Wait(1);
        Assert.Equal("reveal", h.Phase);
    }

    [Fact]
    public void Overrides_AreClampedToTheDeclaredRange()
    {
        var settings = new FixedSettings(ReindeerQuizGame.GameId, new() { ["questions"] = 999 });
        var h = new Harness(settings: settings).WithPlayers("A", "B").StartGame(ReindeerQuizGame.GameId);
        var max = ReindeerQuizGame.Tunables.Single(s => s.Key == "questions").Max;
        Assert.True(h.HostRound().GetProperty("total").GetInt32() <= max);
    }

    [Fact]
    public void NoOverrides_UseDefaults()
    {
        var h = new Harness().WithPlayers("A", "B").StartGame(ReindeerQuizGame.GameId);
        Assert.Equal(ReindeerQuizGame.QuestionCount, h.HostRound().GetProperty("total").GetInt32());
    }

    [Fact]
    public void EveryDeclaredSetting_HasADefaultInsideItsRange()
    {
        var catalog = GameCatalog.CreateDefault();
        foreach (var g in catalog.All)
            foreach (var s in catalog.Settings(g.Id))
            {
                Assert.InRange(s.Default, s.Min, s.Max);
                Assert.Single(catalog.Settings(g.Id), x => x.Key == s.Key);
            }
        Assert.NotEmpty(catalog.Settings(OddElfOutGame.GameId));
    }
}
