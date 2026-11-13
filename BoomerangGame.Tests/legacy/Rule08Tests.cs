
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule08Tests
{
    [Fact]
    public void Rule8_ContinuesDraftingUntilOneCardRemains()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        player.Draft.Add(TestDataFactory.CreateCard(0));

        player.Hand.AddRange(
            Enumerable.Range(1, 6)
                .Select(i => TestDataFactory.CreateCard(i)));

        for (int i = 0; i < 5; i++)
        {
            int previousHandCount = player.Hand.Count;

            player.AddCardToDraft(nextPlayer);

            Assert.Equal(
                previousHandCount - 1,
                player.Hand.Count);

            Assert.Equal(
                i + 2,
                player.Draft.Count);

            Assert.Equal(
                player.Hand.Count,
                nextPlayer.NextHand.Count);
        }

        Assert.Single(player.Hand);
        Assert.Equal(6, player.Draft.Count);

        Assert.DoesNotContain(
            player.Hand[0],
            player.Draft);
    }

    [Fact]
    public void Rule8_AllSelectedCardsCanBeShownExceptThrowCard()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        var throwCard = TestDataFactory.CreateCard(0);

        player.Draft.Add(throwCard);

        player.Hand.AddRange(
            Enumerable.Range(1, 6)
                .Select(i => TestDataFactory.CreateCard(i)));

        for (int i = 0; i < 5; i++)
        {
            player.AddCardToDraft(nextPlayer);
        }

        var revealedCards = player.Draft.Skip(1).ToList();
        var visibleOutput = player.PrintCards(revealedCards);

        Assert.Equal(5, revealedCards.Count);

        foreach (var card in revealedCards)
        {
            Assert.Contains(
                card.Name,
                visibleOutput);
        }

        Assert.DoesNotContain(
            throwCard.Name,
            visibleOutput);
    }
}
