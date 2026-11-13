
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule07Tests
{
    [Fact]
    public void Rule7_PlayerSelectsOneCardFromNewHand()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        var throwCard = TestDataFactory.CreateCard(0);
        player.Draft.Add(throwCard);

        var newHand = Enumerable.Range(1, 5)
            .Select(i => TestDataFactory.CreateCard(i))
            .ToList();

        player.Hand.AddRange(newHand);

        player.AddCardToDraft(nextPlayer);

        Assert.Equal(2, player.Draft.Count);
        Assert.Equal(4, player.Hand.Count);

        var selectedCard = player.Draft[1];

        Assert.Contains(selectedCard, newHand);
        Assert.DoesNotContain(selectedCard, player.Hand);
        Assert.Equal(4, nextPlayer.NextHand.Count);
    }

    [Fact]
    public void Rule7_SelectedCardCanBeRevealedWithoutThrowCard()
    {
        var player = TestDataFactory.CreateBot(1);
        var nextPlayer = TestDataFactory.CreateBot(2);

        var throwCard = TestDataFactory.CreateCard(0);
        player.Draft.Add(throwCard);

        player.Hand.AddRange(
            Enumerable.Range(1, 5)
                .Select(i => TestDataFactory.CreateCard(i)));

        player.AddCardToDraft(nextPlayer);

        var selectedCard = player.Draft[1];

        var visibleCards = player.PrintCards(
            player.Draft.Skip(1));

        Assert.Contains(selectedCard.Name, visibleCards);
        Assert.DoesNotContain(throwCard.Name, visibleCards);
    }
}
