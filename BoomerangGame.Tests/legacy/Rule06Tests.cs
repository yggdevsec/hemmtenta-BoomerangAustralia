
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule06Tests
{
    [Fact]
    public void Rule6_PassesSixRemainingCardsToNextPlayer()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        player.Hand.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.AddCardToDraft(nextPlayer);

        Assert.Single(player.Draft);
        Assert.Equal(6, player.Hand.Count);
        Assert.Equal(6, nextPlayer.NextHand.Count);

        for (int i = 0; i < player.Hand.Count; i++)
        {
            Assert.Same(
                player.Hand[i],
                nextPlayer.NextHand[i]);
        }
    }

    [Fact]
    public void Rule6_LastPlayerCanPassCardsToFirstPlayer()
    {
        var players = Enumerable.Range(0, 3)
            .Select(i => TestDataFactory.CreateBot(i))
            .ToList();

        var lastPlayer = players[2];
        var firstPlayer = players[0];

        lastPlayer.Hand.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        lastPlayer.AddCardToDraft(firstPlayer);

        Assert.Single(lastPlayer.Draft);
        Assert.Equal(6, firstPlayer.NextHand.Count);
    }

    [Fact]
    public void Rule6_PassingReplacesPreviousPendingHand()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        nextPlayer.NextHand.Add(
            TestDataFactory.CreateCard(20));

        player.Hand.AddRange(
            Enumerable.Range(0, 7)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.AddCardToDraft(nextPlayer);

        Assert.Equal(6, nextPlayer.NextHand.Count);

        Assert.DoesNotContain(
            nextPlayer.NextHand,
            card => card.Letter == "U");
    }
}
