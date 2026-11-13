
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule10eTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 7)]
    [InlineData(5, 10)]
    [InlineData(6, 15)]
    public void Rule10e_ActivitiesUseCorrectScoreTable(
        int matchingCards,
        int expectedScore)
    {
        var player = TestDataFactory.CreateBot();

        player.ActivitiesScore["Indigenous Culture"] = 0;
        player.ActivitiesScore["Swimming"] = 0;
        player.ActivitiesScore["Sightseeing"] = 0;

        var cards = Enumerable.Range(0, 7)
            .Select(i => TestDataFactory.CreateCard(i))
            .ToList();

        foreach (var card in cards.Take(matchingCards))
        {
            card.Activities = "Bushwalking";
        }

        player.Draft.AddRange(cards);

        player.RoundScore(0);

        Assert.Equal(
            expectedScore,
            player.ActivitiesScore["Bushwalking"]);
    }

    [Fact]
    public void Rule10e_OnlyOneActivityCanBeScoredPerRound()
    {
        var player = TestDataFactory.CreateBot();

        player.ActivitiesScore["Indigenous Culture"] = 0;
        player.ActivitiesScore["Sightseeing"] = 0;

        var cards = Enumerable.Range(0, 7)
            .Select(i => TestDataFactory.CreateCard(i))
            .ToList();

        foreach (var card in cards.Take(3))
        {
            card.Activities = "Bushwalking";
        }

        foreach (var card in cards.Skip(3).Take(3))
        {
            card.Activities = "Swimming";
        }

        player.Draft.AddRange(cards);

        player.RoundScore(0);

        bool scoredBushwalking =
            player.ActivitiesScore.ContainsKey("Bushwalking");

        bool scoredSwimming =
            player.ActivitiesScore.ContainsKey("Swimming");

        Assert.True(scoredBushwalking ^ scoredSwimming);
        Assert.Equal(3, player.ActivitiesScore.Count);
    }

    [Fact]
    public void Rule10e_ActivityCannotBeScoredTwice()
    {
        var player = TestDataFactory.CreateBot();

        player.ActivitiesScore["Indigenous Culture"] = 0;
        player.ActivitiesScore["Swimming"] = 0;
        player.ActivitiesScore["Sightseeing"] = 0;

        for (int round = 0; round < 2; round++)
        {
            player.Draft.Clear();

            var cards = Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i))
                .ToList();

            foreach (var card in cards.Take(3))
            {
                card.Activities = "Bushwalking";
            }

            player.Draft.AddRange(cards);

            int roundScore = player.RoundScore(round);

            if (round == 1)
            {
                Assert.Equal(0, roundScore);
            }
        }

        Assert.Equal(4, player.ActivitiesScore["Bushwalking"]);
        Assert.Equal(4, player.ActivitiesScore.Count);
    }
}
