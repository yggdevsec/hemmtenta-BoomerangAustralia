
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Models;

public sealed class DeckTests
{
    [Fact]
    public void Constructor_StoresCardsAndCounts()
    {
        var deck = CreateDeck(28);

        Assert.Equal(28, deck.TotalCount);
        Assert.Equal(28, deck.RemainingCount);
        Assert.Equal(28, deck.Cards.Count);
    }

    [Fact]
    public void Constructor_NullCards_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Deck(null!));
    }

    [Fact]
    public void Constructor_EmptyCards_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new Deck(Array.Empty<Card>()));
    }

    [Fact]
    public void Constructor_NullCardItem_Throws()
    {
        var cards = new Card[]
        {
            CreateCard(1),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => new Deck(cards));
    }

    [Fact]
    public void Constructor_DuplicateCardIds_Throws()
    {
        var cards = new[]
        {
            CreateCard(1),
            CreateCard(1)
        };

        Assert.Throws<ArgumentException>(
            () => new Deck(cards));
    }

    [Fact]
    public void Constructor_CopiesInputCollection()
    {
        var cards = CreateCards(5).ToList();

        var deck = new Deck(cards);

        cards.Clear();

        Assert.Equal(5, deck.TotalCount);
        Assert.Equal(5, deck.RemainingCount);
        Assert.Equal(5, deck.Cards.Count);
    }

    [Fact]
    public void Cards_CannotBeModified()
    {
        var deck = CreateDeck(5);

        var cards =
            Assert.IsAssignableFrom<IList<Card>>(deck.Cards);

        Assert.Throws<NotSupportedException>(
            () => cards.Add(CreateCard(6)));
    }

    [Fact]
    public void Shuffle_WithSameSeed_ProducesSameOrder()
    {
        var firstDeck = new Deck(
            CreateCards(10),
            new Random(12345));

        var secondDeck = new Deck(
            CreateCards(10),
            new Random(12345));

        firstDeck.Shuffle();
        secondDeck.Shuffle();

        var firstCards = firstDeck.Deal(10)
            .Select(card => card.Id)
            .ToArray();

        var secondCards = secondDeck.Deal(10)
            .Select(card => card.Id)
            .ToArray();

        Assert.Equal(firstCards, secondCards);
        Assert.Equal(
            Enumerable.Range(1, 10).ToArray(),
            firstCards.OrderBy(id => id).ToArray());
    }

    [Fact]
    public void Shuffle_AfterDealing_Throws()
    {
        var deck = CreateDeck(10);

        deck.Deal(2);

        Assert.Throws<InvalidOperationException>(
            () => deck.Shuffle());

        Assert.Equal(8, deck.RemainingCount);
    }

    [Fact]
    public void Deal_ReturnsTopCardsAndReducesRemainingCount()
    {
        var deck = CreateDeck(7);

        var cards = deck.Deal(3);

        Assert.Equal(
            new[] { 1, 2, 3 },
            cards.Select(card => card.Id).ToArray());

        Assert.Equal(4, deck.RemainingCount);
        Assert.Equal(7, deck.TotalCount);
    }

    [Fact]
    public void Deal_MultipleCalls_DoNotReturnSameCards()
    {
        var deck = CreateDeck(7);

        var first = deck.Deal(3);
        var second = deck.Deal(3);

        Assert.Equal(
            new[] { 1, 2, 3 },
            first.Select(card => card.Id).ToArray());

        Assert.Equal(
            new[] { 4, 5, 6 },
            second.Select(card => card.Id).ToArray());

        Assert.Equal(1, deck.RemainingCount);
    }

    [Fact]
    public void Deal_AllCards_EmptiesDeck()
    {
        var deck = CreateDeck(7);

        var cards = deck.Deal(7);

        Assert.Equal(7, cards.Count);
        Assert.Equal(0, deck.RemainingCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Deal_InvalidCount_Throws(int count)
    {
        var deck = CreateDeck(7);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => deck.Deal(count));

        Assert.Equal(7, deck.RemainingCount);
    }

    [Fact]
    public void Deal_MoreCardsThanAvailable_Throws()
    {
        var deck = CreateDeck(7);

        deck.Deal(5);

        Assert.Throws<InvalidOperationException>(
            () => deck.Deal(3));

        Assert.Equal(2, deck.RemainingCount);
    }

    [Fact]
    public void Deal_ResultCannotBeModified()
    {
        var deck = CreateDeck(7);

        var dealtCards = deck.Deal(3);

        var cards =
            Assert.IsAssignableFrom<IList<Card>>(dealtCards);

        Assert.Throws<NotSupportedException>(
            () => cards.Add(CreateCard(99)));
    }

    [Fact]
    public void Reset_RestoresAllDealtCards()
    {
        var deck = CreateDeck(7);

        deck.Deal(7);

        Assert.Equal(0, deck.RemainingCount);

        deck.Reset();

        Assert.Equal(7, deck.RemainingCount);

        var cards = deck.Deal(7);

        Assert.Equal(
            Enumerable.Range(1, 7).ToArray(),
            cards.Select(card => card.Id)
                .OrderBy(id => id)
                .ToArray());
    }

    [Fact]
    public void Reset_ShufflesEntireDeck()
    {
        var deck = CreateDeck(28);

        deck.Deal(14);
        deck.Reset();

        Assert.Equal(28, deck.RemainingCount);

        var cards = deck.Deal(28);

        Assert.Equal(
            28,
            cards.Select(card => card.Id).Distinct().Count());

        Assert.Contains(
            cards.Take(14),
            card => card.Id <= 14);
    }

    [Fact]
    public void Reset_WithoutDealtCards_DoesNotChangeDeck()
    {
        var deck = CreateDeck(7);

        deck.Reset();

        Assert.Equal(7, deck.RemainingCount);

        var cards = deck.Deal(7);

        Assert.Equal(
            Enumerable.Range(1, 7).ToArray(),
            cards.Select(card => card.Id).ToArray());
    }

    [Fact]
    public void Reset_AllowsShufflingAgain()
    {
        var deck = CreateDeck(7);

        deck.Deal(3);
        deck.Reset();

        var exception = Record.Exception(
            () => deck.Shuffle());

        Assert.Null(exception);
        Assert.Equal(7, deck.RemainingCount);
    }

    [Fact]
    public void Reset_MultipleRounds_DoesNotDuplicateCards()
    {
        var deck = CreateDeck(28);

        for (var round = 0; round < 4; round++)
        {
            var cards = deck.Deal(28);

            Assert.Equal(28, cards.Count);
            Assert.Equal(
                28,
                cards.Select(card => card.Id).Distinct().Count());

            Assert.Equal(0, deck.RemainingCount);

            deck.Reset();

            Assert.Equal(28, deck.RemainingCount);
        }
    }

    private static Deck CreateDeck(int cardCount)
    {
        return new Deck(
            CreateCards(cardCount),
            new Random(12345));
    }

    private static IReadOnlyList<Card> CreateCards(int count)
    {
        return Enumerable.Range(1, count)
            .Select(CreateCard)
            .ToArray();
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }
}
