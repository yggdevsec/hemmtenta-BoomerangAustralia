using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule03Tests
{
    [Fact]
    public void Rule3_ShufflePreservesAll28Cards()
    {
        var cards = CreateCards();
        var originalLetters = cards.Select(card => card.Letter).OrderBy(letter => letter).ToArray();

        Shuffle(cards);

        Assert.Equal(28, cards.Count);
        Assert.Equal(originalLetters, cards.Select(card => card.Letter).OrderBy(letter => letter));
    }

    [Fact]
    public void Rule3_ShuffleChangesCardOrder()
    {
        var originalOrder = CreateCards().Select(card => card.Letter).ToArray();
        var orderChanged = false;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var cards = CreateCards();
            Shuffle(cards);

            if (!cards.Select(card => card.Letter).SequenceEqual(originalOrder))
            {
                orderChanged = true;
                break;
            }
        }

        Assert.True(orderChanged, "The shuffle did not change the card order in ten attempts.");
    }

    private static List<BoomerangAustralia.Card> CreateCards()
    {
        const string siteLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ*-";

        return Enumerable.Range(0, 28)
            .Select(index => new BoomerangAustralia.Card(
                name: $"Test site {index + 1}",
                letter: siteLetters[index].ToString(),
                region: "Test region",
                number: 1,
                collections: "",
                animals: "",
                activities: ""))
            .ToList();
    }

    private static void Shuffle(List<BoomerangAustralia.Card> cards)
    {
        var method = typeof(BoomerangAustralia).GetMethod(
            "Shuffle", BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var closedMethod = method!.MakeGenericMethod(typeof(BoomerangAustralia.Card));
        closedMethod.Invoke(null, new object[] { cards });
    }
}
