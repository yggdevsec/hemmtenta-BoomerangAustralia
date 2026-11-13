
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule11Tests
{
    [Fact]
    public void Rule11_StoresScoresForEachRoundSeparately()
    {
        var player = TestDataFactory.CreateBot();

        player.Draft.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(
                    i,
                    number: i == 6 ? 7 : 1)));

        player.RoundScore(0);

        player.Draft.Clear();

        player.Draft.AddRange(
            Enumerable.Range(7, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.RoundScore(1);

        Assert.Equal(2, player.RScore.Count);

        Assert.Equal(
            6,
            player.RScore[0]["Throw and Catch score"]);

        Assert.Equal(
            0,
            player.RScore[1]["Throw and Catch score"]);
    }

    [Fact]
    public void Rule11_PreservesVisitedSitesBetweenRounds()
    {
        var player = TestDataFactory.CreateBot();

        player.Draft.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.RoundScore(0);

        player.Draft.Clear();

        player.Draft.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.RoundScore(1);

        Assert.Equal(7, player.Sites.Count);

        Assert.Equal(
            7,
            player.RScore[0]["Tourist sites score"]);

        Assert.Equal(
            0,
            player.RScore[1]["Tourist sites score"]);
    }

    [Fact]
    public void Rule11_ResetsRegionRoundScore()
    {
        var player = TestDataFactory.CreateBot();

        player.RegionRoundScore = 3;

        player.Draft.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        int firstRoundScore = player.RoundScore(0);

        Assert.Equal(0, player.RegionRoundScore);

        player.Draft.Clear();

        player.Draft.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        int secondRoundScore = player.RoundScore(1);

        Assert.Equal(10, firstRoundScore);
        Assert.Equal(0, secondRoundScore);
    }
}
