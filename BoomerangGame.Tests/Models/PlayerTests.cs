
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Models;

public sealed class PlayerTests
{
    private const int PlayerId = 1;
    private const string PlayerName = "Test Player";

    [Fact]
    public void Constructor_StoresValidProperties()
    {
        var player = CreatePlayer();

        Assert.Equal(PlayerId, player.Id);
        Assert.Equal(PlayerName, player.Name);
    }

    [Fact]
    public void Constructor_InitializesEmptyCollections()
    {
        var player = CreatePlayer();

        Assert.Empty(player.Hand);
        Assert.Empty(player.Draft);
        Assert.Empty(player.VisitedSites);
        Assert.Empty(player.UsedActivities);
    }

    [Fact]
    public void Constructor_AllowsZeroPlayerId()
    {
        var player = new Player(0, PlayerName);

        Assert.Equal(0, player.Id);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Player(id, PlayerName));
    }

    [Fact]
    public void Constructor_NullName_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Player(PlayerId, null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(
            () => new Player(PlayerId, name));
    }

    [Fact]
    public void SetHand_StoresCards()
    {
        var player = CreatePlayer();
        var cards = CreateCards(7);

        player.SetHand(cards);

        Assert.Equal(7, player.Hand.Count);
        Assert.Equal(
            Enumerable.Range(1, 7),
            player.Hand.Select(card => card.Id));
    }

    [Fact]
    public void SetHand_ReplacesPreviousHand()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(7));
        player.SetHand(new[]
        {
            CreateCard(10),
            CreateCard(11)
        });

        Assert.Equal(2, player.Hand.Count);
        Assert.Equal(10, player.Hand[0].Id);
        Assert.Equal(11, player.Hand[1].Id);
    }

    [Fact]
    public void SetHand_CopiesInputCollection()
    {
        var player = CreatePlayer();

        var cards = CreateCards(3).ToList();

        player.SetHand(cards);
        cards.Clear();

        Assert.Equal(3, player.Hand.Count);
    }

    [Fact]
    public void SetHand_NullCards_Throws()
    {
        var player = CreatePlayer();

        Assert.Throws<ArgumentNullException>(
            () => player.SetHand(null!));
    }

    [Fact]
    public void SetHand_NullCardItem_Throws()
    {
        var player = CreatePlayer();

        var cards = new Card[]
        {
            CreateCard(1),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => player.SetHand(cards));
    }

    [Fact]
    public void SetHand_DuplicateCardIds_Throws()
    {
        var player = CreatePlayer();

        var cards = new[]
        {
            CreateCard(1),
            CreateCard(1)
        };

        Assert.Throws<ArgumentException>(
            () => player.SetHand(cards));
    }

    [Fact]
    public void SetHand_DraftedCardCannotReturnToHand()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));
        player.DraftCard(1);

        Assert.Throws<ArgumentException>(
            () => player.SetHand(new[]
            {
                CreateCard(1),
                CreateCard(4)
            }));
    }

    [Fact]
    public void SetHand_InvalidInput_DoesNotChangeExistingHand()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));

        Assert.Throws<ArgumentException>(
            () => player.SetHand(new[]
            {
                CreateCard(4),
                CreateCard(4)
            }));

        Assert.Equal(
            new[] { 1, 2, 3 },
            player.Hand.Select(card => card.Id));
    }

    [Fact]
    public void DraftCard_MovesCardFromHandToDraft()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(7));

        var selectedCard = player.DraftCard(3);

        Assert.Equal(3, selectedCard.Id);
        Assert.Equal(6, player.Hand.Count);
        Assert.Single(player.Draft);
        Assert.Equal(3, player.Draft[0].Id);
        Assert.DoesNotContain(
            player.Hand,
            card => card.Id == 3);
    }

    [Fact]
    public void DraftCard_MultipleSelections_PreservesOrder()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(7));

        player.DraftCard(5);
        player.DraftCard(2);
        player.DraftCard(7);

        Assert.Equal(
            new[] { 5, 2, 7 },
            player.Draft.Select(card => card.Id));

        Assert.Equal(4, player.Hand.Count);
    }

    [Fact]
    public void DraftCard_CardNotInHand_Throws()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));

        Assert.Throws<InvalidOperationException>(
            () => player.DraftCard(99));

        Assert.Equal(3, player.Hand.Count);
        Assert.Empty(player.Draft);
    }

    [Fact]
    public void DraftCard_CannotSelectSameCardTwice()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));
        player.DraftCard(1);

        Assert.Throws<InvalidOperationException>(
            () => player.DraftCard(1));

        Assert.Single(player.Draft);
    }

    [Fact]
    public void Hand_CannotBeModifiedExternally()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));

        var hand =
            Assert.IsAssignableFrom<IList<Card>>(player.Hand);

        Assert.Throws<NotSupportedException>(
            () => hand.Add(CreateCard(10)));
    }

    [Fact]
    public void Draft_CannotBeModifiedExternally()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(3));
        player.DraftCard(1);

        var draft =
            Assert.IsAssignableFrom<IList<Card>>(player.Draft);

        Assert.Throws<NotSupportedException>(
            () => draft.Clear());
    }

    [Fact]
    public void MarkSiteVisited_FirstVisit_ReturnsTrue()
    {
        var player = CreatePlayer();

        var added = player.MarkSiteVisited("A");

        Assert.True(added);
        Assert.Contains("A", player.VisitedSites);
    }

    [Fact]
    public void MarkSiteVisited_DuplicateVisit_ReturnsFalse()
    {
        var player = CreatePlayer();

        player.MarkSiteVisited("A");

        var added = player.MarkSiteVisited("A");

        Assert.False(added);
        Assert.Single(player.VisitedSites);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MarkSiteVisited_InvalidSiteId_Throws(
        string? siteId)
    {
        var player = CreatePlayer();

        Assert.ThrowsAny<ArgumentException>(
            () => player.MarkSiteVisited(siteId!));
    }

    [Fact]
    public void MarkSiteVisited_IsCaseSensitive()
    {
        var player = CreatePlayer();

        player.MarkSiteVisited("A");
        player.MarkSiteVisited("a");

        Assert.Equal(2, player.VisitedSites.Count);
    }

    [Fact]
    public void MarkActivityUsed_FirstUse_ReturnsTrue()
    {
        var player = CreatePlayer();

        var added = player.MarkActivityUsed("Swimming");

        Assert.True(added);
        Assert.Contains("Swimming", player.UsedActivities);
    }

    [Fact]
    public void MarkActivityUsed_DuplicateUse_ReturnsFalse()
    {
        var player = CreatePlayer();

        player.MarkActivityUsed("Swimming");

        var added = player.MarkActivityUsed("Swimming");

        Assert.False(added);
        Assert.Single(player.UsedActivities);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MarkActivityUsed_InvalidActivityId_Throws(
        string? activityId)
    {
        var player = CreatePlayer();

        Assert.ThrowsAny<ArgumentException>(
            () => player.MarkActivityUsed(activityId!));
    }

    [Fact]
    public void StartNewRound_ClearsHandAndDraft()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(7));
        player.DraftCard(1);
        player.DraftCard(2);

        player.StartNewRound();

        Assert.Empty(player.Hand);
        Assert.Empty(player.Draft);
    }

    [Fact]
    public void StartNewRound_PreservesVisitedSites()
    {
        var player = CreatePlayer();

        player.MarkSiteVisited("A");
        player.MarkSiteVisited("B");

        player.StartNewRound();

        Assert.Equal(2, player.VisitedSites.Count);
        Assert.Contains("A", player.VisitedSites);
        Assert.Contains("B", player.VisitedSites);
    }

    [Fact]
    public void StartNewRound_PreservesUsedActivities()
    {
        var player = CreatePlayer();

        player.MarkActivityUsed("Swimming");
        player.MarkActivityUsed("Bushwalking");

        player.StartNewRound();

        Assert.Equal(2, player.UsedActivities.Count);
        Assert.Contains("Swimming", player.UsedActivities);
        Assert.Contains("Bushwalking", player.UsedActivities);
    }

    [Fact]
    public void StartNewRound_AllowsNewHand()
    {
        var player = CreatePlayer();

        player.SetHand(CreateCards(7));
        player.DraftCard(1);

        player.StartNewRound();

        player.SetHand(CreateCards(7));

        Assert.Equal(7, player.Hand.Count);
        Assert.Empty(player.Draft);
    }

    private static Player CreatePlayer()
    {
        return new Player(PlayerId, PlayerName);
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
