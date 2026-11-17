
using BoomerangGame.Communication;
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Communication;

public sealed class CardSelectionRequestTests
{
    [Theory]
    [InlineData(SelectionType.Throw)]
    [InlineData(SelectionType.FaceUp)]
    public void Constructor_StoresValidProperties(
        SelectionType selectionType)
    {
        var cards = CreateCards(7);

        var request = new CardSelectionRequest(
            1,
            2,
            selectionType,
            cards);

        Assert.Equal(1, request.PlayerId);
        Assert.Equal(2, request.RoundNumber);
        Assert.Equal(selectionType, request.SelectionType);
        Assert.Equal(7, request.AvailableCards.Count);
    }

    [Fact]
    public void Constructor_AllowsZeroPlayerId()
    {
        var request = CreateRequest(playerId: 0);

        Assert.Equal(0, request.PlayerId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest(playerId: playerId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidRoundNumber_Throws(
        int roundNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest(roundNumber: roundNumber));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Constructor_InvalidSelectionType_Throws(
        int selectionType)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest(
                selectionType: (SelectionType)selectionType));
    }

    [Fact]
    public void Constructor_NullCards_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CardSelectionRequest(
                1,
                1,
                SelectionType.Throw,
                null!));
    }

    [Fact]
    public void Constructor_EmptyCards_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CreateRequest(
                cards: Array.Empty<Card>()));
    }

    [Fact]
    public void Constructor_OneCard_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CreateRequest(
                cards: CreateCards(1)));
    }

    [Fact]
    public void Constructor_TwoCards_AreAccepted()
    {
        var request = CreateRequest(
            cards: CreateCards(2));

        Assert.Equal(2, request.AvailableCards.Count);
    }

    [Fact]
    public void Constructor_SevenCards_AreAccepted()
    {
        var request = CreateRequest(
            cards: CreateCards(7));

        Assert.Equal(7, request.AvailableCards.Count);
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
            () => CreateRequest(cards: cards));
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
            () => CreateRequest(cards: cards));
    }

    [Fact]
    public void Constructor_DifferentIdsWithSameSite_AreAccepted()
    {
        var cards = new[]
        {
            CreateCard(1, "A"),
            CreateCard(2, "A")
        };

        var request = CreateRequest(cards: cards);

        Assert.Equal(2, request.AvailableCards.Count);
    }

    [Fact]
    public void Constructor_CopiesInputCollection()
    {
        var cards = CreateCards(3).ToList();

        var request = CreateRequest(cards: cards);

        cards.Clear();

        Assert.Equal(3, request.AvailableCards.Count);
    }

    [Fact]
    public void Constructor_CopiesInputArray()
    {
        var cards = CreateCards(3);

        var request = CreateRequest(cards: cards);

        var originalCard = request.AvailableCards[0];

        cards[0] = CreateCard(99);

        Assert.Same(
            originalCard,
            request.AvailableCards[0]);
    }

    [Fact]
    public void Constructor_PreservesCardOrder()
    {
        var cards = new[]
        {
            CreateCard(5),
            CreateCard(2),
            CreateCard(7)
        };

        var request = CreateRequest(cards: cards);

        Assert.Equal(
            new[] { 5, 2, 7 },
            request.AvailableCards.Select(card => card.Id));
    }

    [Fact]
    public void AvailableCards_CannotBeModifiedExternally()
    {
        var request = CreateRequest();

        var cards =
            Assert.IsAssignableFrom<IList<Card>>(
                request.AvailableCards);

        Assert.Throws<NotSupportedException>(
            () => cards.Add(CreateCard(99)));
    }

    [Fact]
    public void AvailableCards_CannotBeReplacedExternally()
    {
        var request = CreateRequest();

        var cards =
            Assert.IsAssignableFrom<IList<Card>>(
                request.AvailableCards);

        Assert.Throws<NotSupportedException>(
            () => cards[0] = CreateCard(99));
    }

    private static CardSelectionRequest CreateRequest(
        int playerId = 1,
        int roundNumber = 1,
        SelectionType selectionType = SelectionType.Throw,
        IEnumerable<Card>? cards = null)
    {
        return new CardSelectionRequest(
            playerId,
            roundNumber,
            selectionType,
            cards ?? CreateCards(7));
    }

    private static Card[] CreateCards(int count)
    {
        return Enumerable.Range(1, count)
            .Select(id => CreateCard(id))
            .ToArray();
    }

    private static Card CreateCard(
        int id,
        string? siteId = null)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            siteId ?? $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }
}
