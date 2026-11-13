
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule12Tests
{
    private static int PlayFourRounds(
        BoomerangAustralia.Player player,
        bool earnThrowCatchPoints = false)
    {
        int finalScore = 0;

        for (int round = 0; round < 4; round++)
        {
            player.Draft.Clear();

            player.Draft.AddRange(
                Enumerable.Range(0, 7)
                    .Select(i => TestDataFactory.CreateCard(
                        i,
                        number: earnThrowCatchPoints && i == 6
                            ? 7
                            : 1)));

            finalScore = player.RoundScore(round);
        }

        return finalScore;
    }

    [Fact]
    public void Rule12_FinalScoreIncludesUniqueTouristSites()
    {
        var player = TestDataFactory.CreateBot();

        int finalScore = PlayFourRounds(player);

        Assert.Equal(7, player.Sites.Count);
        Assert.Equal(7, finalScore);
    }

    [Fact]
    public void Rule12_FinalScoreIncludesThrowAndCatchFromAllRounds()
    {
        var player = TestDataFactory.CreateBot();

        for (int i = 0; i < 7; i++)
        {
            var card = TestDataFactory.CreateCard(i);

            player.Sites[card.Letter] = card.Region;
        }

        int finalScore = PlayFourRounds(
            player,
            earnThrowCatchPoints: true);

        Assert.Equal(24, finalScore);
    }

    [Fact]
    public void Rule12_FinalScoreIncludesRegionBonuses()
    {
        var player = TestDataFactory.CreateBot();

        for (int i = 0; i < 7; i++)
        {
            var card = TestDataFactory.CreateCard(i);

            player.Sites[card.Letter] = card.Region;
        }

        player.Region.Add("Western Australia");

        int finalScore = PlayFourRounds(player);

        Assert.Equal(3, finalScore);
    }

    [Fact]
    public void Rule12_RecordsScoresFromFourRounds()
    {
        var player = TestDataFactory.CreateBot();

        PlayFourRounds(player);

        Assert.Equal(4, player.RScore.Count);
    }
}
