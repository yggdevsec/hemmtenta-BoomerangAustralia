
using BoomerangGame.Configuration;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Engine;

public sealed class DraftServiceEdgeCaseTests
{
    [Fact]
    public void Constructor_SharedCardBetweenPlayers_Throws()
    {
        var players = CreatePlayers(2, 3);

        players[1].SetHand(new[]
        {
            CreateCard(3),
            CreateCard(4),
            CreateCard(5)
        });

        Assert.Throws<ArgumentException>(
            () => CreateService(players));
    }

    [Fact]
    public void Constructor_ExistingDraft_Throws()
    {
        var players = CreatePlayers(2, 3);

        players[0].DraftCard(1);
        players[0].SetHand(CreateCards(20, 3));

        Assert.Throws<ArgumentException>(
            () => CreateService(players));
    }

    [Fact]
    public void SelectCard_InvalidCard_DoesNotConsumeTurn()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 999));

        Assert.Empty(players[0].Draft);

        service.SelectCard(1, 1);

        Assert.Single(players[0].Draft);
        Assert.Equal(1, players[0].Draft[0].Id);
    }

    [Fact]
    public void SelectCard_DuplicateTurn_DoesNotChangeDraft()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        service.SelectCard(1, 1);

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 2));

        Assert.Single(players[0].Draft);
        Assert.Equal(2, players[0].Hand.Count);
    }

    [Fact]
    public void PassHands_IncompleteSelections_PreservesHands()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        service.SelectCard(1, 1);

        var firstHand = players[0].Hand
            .Select(card => card.Id)
            .ToArray();

        var secondHand = players[1].Hand
            .Select(card => card.Id)
            .ToArray();

        Assert.Throws<InvalidOperationException>(
            service.PassHands);

        Assert.Equal(
            firstHand,
            players[0].Hand.Select(card => card.Id));

        Assert.Equal(
            secondHand,
            players[1].Hand.Select(card => card.Id));

        service.SelectCard(2, 4);
        service.PassHands();

        Assert.False(service.IsThrowSelection);
    }

    [Fact]
    public void CompleteRound_IncompleteSelections_Throws()
    {
        var players = CreatePlayers(2, 2);
        var service = CreateService(players, cardsPerPlayer: 2);

        service.SelectCard(1, 1);

        Assert.Throws<InvalidOperationException>(
            service.CompleteRound);

        Assert.False(service.IsComplete);

        service.SelectCard(2, 3);
        service.CompleteRound();

        Assert.True(service.IsComplete);
    }

    [Fact]
    public void CompleteRound_TooEarly_CanContinueDrafting()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        SelectFirstCardForEachPlayer(service, players);

        Assert.Throws<InvalidOperationException>(
            service.CompleteRound);

        Assert.False(service.IsComplete);

        service.PassHands();

        SelectFirstCardForEachPlayer(service, players);

        service.CompleteRound();

        Assert.True(service.IsComplete);

        Assert.All(players, player =>
        {
            Assert.Empty(player.Hand);
            Assert.Equal(3, player.Draft.Count);
        });
    }

    [Fact]
    public void PassHands_DifferentHandCounts_Throws()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        SelectFirstCardForEachPlayer(service, players);

        players[1].SetHand(
            players[1].Hand.Take(1).ToArray());

        Assert.Throws<InvalidOperationException>(
            service.PassHands);

        Assert.True(service.IsThrowSelection);
        Assert.False(service.IsComplete);
    }

    [Fact]
    public void CompleteRound_DifferentHandCounts_Throws()
    {
        var players = CreatePlayers(2, 2);
        var service = CreateService(players, cardsPerPlayer: 2);

        SelectFirstCardForEachPlayer(service, players);

        players[1].SetHand(Array.Empty<Card>());

        Assert.Throws<InvalidOperationException>(
            service.CompleteRound);

        Assert.False(service.IsComplete);
    }

    [Theory]
    [InlineData(PassDirection.Left)]
    [InlineData(PassDirection.Right)]
    public void PassHands_ThreePlayers_WrapsCorrectly(
        PassDirection direction)
    {
        var players = CreatePlayers(3, 3);

        var service = CreateService(
            players,
            direction: direction);

        SelectFirstCardForEachPlayer(service, players);

        var originalHands = players
            .Select(player => player.Hand
                .Select(card => card.Id)
                .ToArray())
            .ToArray();

        service.PassHands();

        var expectedSourceIndices =
            direction == PassDirection.Left
                ? new[] { 2, 0, 1 }
                : new[] { 1, 2, 0 };

        for (var index = 0; index < players.Length; index++)
        {
            Assert.Equal(
                originalHands[expectedSourceIndices[index]],
                players[index].Hand.Select(card => card.Id));
        }
    }

    [Fact]
    public void CompleteRound_CatchCards_MoveToPreviousPlayer()
    {
        var players = CreatePlayers(3, 2);

        var service = CreateService(
            players,
            cardsPerPlayer: 2);

        SelectFirstCardForEachPlayer(service, players);

        var finalCardIds = players
            .Select(player => player.Hand.Single().Id)
            .ToArray();

        service.CompleteRound();

        Assert.Equal(
            finalCardIds[1],
            players[0].Draft.Last().Id);

        Assert.Equal(
            finalCardIds[2],
            players[1].Draft.Last().Id);

        Assert.Equal(
            finalCardIds[0],
            players[2].Draft.Last().Id);

        Assert.All(players, player =>
        {
            Assert.Empty(player.Hand);
            Assert.Equal(2, player.Draft.Count);
        });
    }

    [Fact]
    public void IsThrowSelection_ChangesAfterFirstPass()
    {
        var players = CreatePlayers(2, 3);
        var service = CreateService(players);

        Assert.True(service.IsThrowSelection);

        service.SelectCard(1, 1);

        Assert.True(service.IsThrowSelection);

        service.SelectCard(2, 4);

        Assert.True(service.IsThrowSelection);

        service.PassHands();

        Assert.False(service.IsThrowSelection);

        SelectFirstCardForEachPlayer(service, players);

        service.CompleteRound();

        Assert.False(service.IsThrowSelection);
        Assert.True(service.IsComplete);
    }

    [Fact]
    public void CompletedDraft_RejectsFurtherOperations()
    {
        var players = CreatePlayers(2, 2);

        var service = CreateService(
            players,
            cardsPerPlayer: 2);

        SelectFirstCardForEachPlayer(service, players);

        service.CompleteRound();

        Assert.True(service.IsComplete);

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 1));

        Assert.Throws<InvalidOperationException>(
            service.PassHands);

        Assert.Throws<InvalidOperationException>(
            service.CompleteRound);
    }

    private static DraftService CreateService(
        Player[] players,
        int cardsPerPlayer = 3,
        PassDirection direction = PassDirection.Left)
    {
        var rules = new GameRules(
            edition: GameEdition.Australia,
            minPlayers: 2,
            maxPlayers: 4,
            roundCount: 4,
            cardsPerPlayer: cardsPerPlayer,
            initialPassDirection: direction,
            alternatePassDirection: false,
            scoringRules: new IScoringRule[]
            {
                new ThrowCatchDifferenceRule()
            },
            tieBreakCategories: Array.Empty<string>());

        return new DraftService(players, rules, 1);
    }

    private static Player[] CreatePlayers(
        int playerCount,
        int cardsPerPlayer)
    {
        var players = new Player[playerCount];

        for (var index = 0; index < playerCount; index++)
        {
            var player = new Player(
                index + 1,
                $"Player {index + 1}");

            var firstCardId =
                index * cardsPerPlayer + 1;

            player.SetHand(
                CreateCards(firstCardId, cardsPerPlayer));

            players[index] = player;
        }

        return players;
    }

    private static void SelectFirstCardForEachPlayer(
        DraftService service,
        IEnumerable<Player> players)
    {
        foreach (var player in players)
        {
            service.SelectCard(
                player.Id,
                player.Hand[0].Id);
        }
    }

    private static Card[] CreateCards(
        int firstId,
        int count)
    {
        return Enumerable.Range(firstId, count)
            .Select(CreateCard)
            .ToArray();
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Site {id}",
            id,
            $"S{id}",
            "TestRegion",
            Array.Empty<CardFeature>());
    }
}
