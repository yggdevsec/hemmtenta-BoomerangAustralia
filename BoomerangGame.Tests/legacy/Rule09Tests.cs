
using System.Linq;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule09Tests
{
    [Fact]
    public void Rule9_FinalCardIsPassedToPreviousPlayer()
    {
        var players = Enumerable.Range(0, 3)
            .Select(i => TestDataFactory.CreateBot(i))
            .ToArray();

        for (int i = 0; i < players.Length; i++)
        {
            players[i].Hand.AddRange(
                Enumerable.Range(i * 2, 2)
                    .Select(index =>
                        TestDataFactory.CreateCard(index)));
        }

        for (int i = 0; i < players.Length; i++)
        {
            int previousPlayerIndex =
                (i + players.Length - 1) % players.Length;

            players[i].AddCardToDraft(
                players[previousPlayerIndex]);
        }

        Assert.Same(
            players[0].Hand.Single(),
            players[2].NextHand.Single());

        Assert.Same(
            players[1].Hand.Single(),
            players[0].NextHand.Single());

        Assert.Same(
            players[2].Hand.Single(),
            players[1].NextHand.Single());
    }

    [Fact]
    public void Rule9_FinalCardIsNotDraftedBySendingPlayer()
    {
        var sender = TestDataFactory.CreateBot(1);
        var receiver = TestDataFactory.CreateBot(0);

        sender.Hand.AddRange(
            Enumerable.Range(0, 2)
                .Select(i => TestDataFactory.CreateCard(i)));

        sender.AddCardToDraft(receiver);

        var remainingCard = Assert.Single(sender.Hand);
        var transferredCard = Assert.Single(receiver.NextHand);

        Assert.Same(remainingCard, transferredCard);
        Assert.DoesNotContain(transferredCard, sender.Draft);
        Assert.Single(sender.Draft);
    }
}
