using NorthPole.Core.Text;

namespace NorthPole.Core.Tests.Text;

public class AnswerMatcherTests
{
    [Theory]
    [InlineData("Candy Cane", "candy cane")]
    [InlineData("candycane", "candy cane")]
    [InlineData("The Grinch", "grinch")]
    [InlineData("reindeers", "reindeer")]
    [InlineData("Snowmen", "snowman")]
    [InlineData("gingerbred man", "gingerbread man")]
    [InlineData("Crème brûlée", "creme brulee")]
    public void Matches(string guess, string answer) => Assert.True(AnswerMatcher.IsMatch(guess, [answer]));

    [Theory]
    [InlineData("star", "bell")]
    [InlineData("cat", "car")]
    [InlineData("", "tree")]
    [InlineData("tree", "christmas lights")]
    public void DoesNotMatch(string guess, string answer) => Assert.False(AnswerMatcher.IsMatch(guess, [answer]));

    [Fact]
    public void Close_ButNotAMatch() => Assert.True(AnswerMatcher.IsClose("ginger", ["gingerbread man"]));
}
