
using BoomerangGame.Configuration;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Engine;

public sealed class DraftServiceTests
{
    [Fact]
    public void Constructor_InitializesDraftState()
    {
        var (service, players) = CreateGame();

        Assert.True(service.IsThrowSelection);
        Assert.False(service.IsComplete);
        Assert.All(players, player =>
        {
            Assert.Equal(7, player.Hand.Count);
            Assert.Empty(player.Draft);
        });
    }

    [Fact]
    public void Constructor_NullPlayers_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new DraftService(null!, CreateRules(), 1));
    }

    [Fact]
    public void Constructor_NullRules_Throws()
    {
        var players = CreatePlayers(2);

        Assert.Throws<ArgumentNullException>(
            () => new DraftService(players, null!, 1));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Constructor_InvalidPlayerCount_Throws(int count)
    {
        var players = CreatePlayers(count);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DraftService(players, CreateRules(), 1));
    }

    [Fact]
    public void Constructor_DuplicatePlayerIds_Throws()
    {
        var players = CreatePlayers(2);

        var duplicate = new Player(1, "Duplicate");
        duplicate.SetHand(CreateCards(20, 7));

        players[1] = duplicate;

        Assert.Throws<ArgumentException>(
            () => new DraftService(players, CreateRules(), 1));
    }

    [Fact]
    public void Constructor_IncorrectHandCount_Throws()
    {
        var players = CreatePlayers(2);

        players[0].SetHand(CreateCards(1, 6));

        Assert.Throws<ArgumentException>(
            () => new DraftService(players, CreateRules(), 1));
    }

    [Fact]
    public void Constructor_NonEmptyDraft_Throws()
    {
        var players = CreatePlayers(2);

        players[0].DraftCard(1);

        Assert.Throws<ArgumentException>(
            () => new DraftService(players, CreateRules(), 1));
    }

    [Fact]
    public void Constructor_SameCardInMultipleHands_Throws()
    {
        var players = CreatePlayers(2);

        var secondHand = new List<Card>
        {
            players[0].Hand[0]
        };

        secondHand.AddRange(players[1].Hand.Skip(1));
        players[1].SetHand(secondHand);

        Assert.Throws<ArgumentException>(
            () => new DraftService(players, CreateRules(), 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Constructor_InvalidRoundNumber_Throws(int roundNumber)
    {
        var players = CreatePlayers(2);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DraftService(
                players,
                CreateRules(),
                roundNumber));
    }

    [Fact]
    public void SelectCard_MovesCardFromHandToDraft()
    {
        var (service, players) = CreateGame();

        service.SelectCard(1, 3);

        Assert.Equal(6, players[0].Hand.Count);
        Assert.Single(players[0].Draft);
        Assert.Equal(3, players[0].Draft[0].Id);
        Assert.DoesNotContain(
            players[0].Hand,
            card => card.Id == 3);
    }

    [Fact]
    public void SelectCard_UnknownPlayer_Throws()
    {
        var (service, _) = CreateGame();

        Assert.Throws<ArgumentException>(
            () => service.SelectCard(999, 1));
    }

    [Fact]
    public void SelectCard_CardNotInHand_Throws()
    {
        var (service, _) = CreateGame();

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 999));
    }

    [Fact]
    public void SelectCard_TwiceInSameTurn_Throws()
    {
        var (service, players) = CreateGame();

        service.SelectCard(1, 1);

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 2));

        Assert.Single(players[0].Draft);
    }

    [Fact]
    public void PassHands_BeforeAllPlayersSelect_Throws()
    {
        var (service, _) = CreateGame();

        service.SelectCard(1, 1);

        Assert.Throws<InvalidOperationException>(
            () => service.PassHands());
    }

    [Fact]
    public void PassHands_LeftDirection_WrapsLastToFirst()
    {
        var (service, players) = CreateGame(
            direction: PassDirection.Left);

        SelectOneCardEach(service, players);

        service.PassHands();

        Assert.Equal(16, players[0].Hand[0].Id);
        Assert.Equal(2, players[1].Hand[0].Id);
        Assert.Equal(9, players[2].Hand[0].Id);
    }

    [Fact]
    public void PassHands_RightDirection_WrapsFirstToLast()
    {
        var (service, players) = CreateGame(
            direction: PassDirection.Right);

        SelectOneCardEach(service, players);

        service.PassHands();

        Assert.Equal(9, players[0].Hand[0].Id);
        Assert.Equal(16, players[1].Hand[0].Id);
        Assert.Equal(2, players[2].Hand[0].Id);
    }

    [Fact]
    public void PassHands_AlternatingDirection_UsesRightOnSecondRound()
    {
        var (service, players) = CreateGame(
            direction: PassDirection.Left,
            alternate: true,
            roundNumber: 2);

        SelectOneCardEach(service, players);

        service.PassHands();

        Assert.Equal(9, players[0].Hand[0].Id);
        Assert.Equal(16, players[1].Hand[0].Id);
        Assert.Equal(2, players[2].Hand[0].Id);
    }

    [Fact]
    public void PassHands_AfterPassing_AllowsNextSelection()
    {
        var (service, players) = CreateGame();

        SelectOneCardEach(service, players);
        service.PassHands();

        Assert.False(service.IsThrowSelection);

        SelectOneCardEach(service, players);

        Assert.All(players, player =>
            Assert.Equal(2, player.Draft.Count));
    }

    [Fact]
    public void CompleteRound_BeforeFinalCard_Throws()
    {
        var (service, players) = CreateGame();

        SelectOneCardEach(service, players);

        Assert.Throws<InvalidOperationException>(
            () => service.CompleteRound());

        Assert.False(service.IsComplete);
    }

    [Fact]
    public void CompleteRound_RequiresAllPlayersToSelect()
    {
        var (service, players) = CreateGame();

        for (var turn = 0; turn < 5; turn++)
        {
            SelectOneCardEach(service, players);
            service.PassHands();
        }

        service.SelectCard(
            players[0].Id,
            players[0].Hand[0].Id);

        Assert.Throws<InvalidOperationException>(
            () => service.CompleteRound());
    }

    [Fact]
    public void PassHands_WhenOnlyCatchRemains_Throws()
    {
        var (service, players) = CreateGame();

        SelectSixCardsEach(service, players);

        Assert.Throws<InvalidOperationException>(
            () => service.PassHands());
    }

    [Fact]
    public void CompleteRound_PassesCatchToPreviousPlayer()
    {
        var (service, players) = CreateGame();

        SelectSixCardsEach(service, players);

        var finalCardIds = players
            .Select(player => player.Hand[0].Id)
            .ToArray();

        service.CompleteRound();

        Assert.True(service.IsComplete);
        Assert.False(service.IsThrowSelection);

        for (var source = 0; source < players.Length; source++)
        {
            var destination =
                (source - 1 + players.Length) % players.Length;

            Assert.Equal(
                finalCardIds[source],
                players[destination].Draft[^1].Id);
        }

        Assert.All(players, player =>
        {
            Assert.Empty(player.Hand);
            Assert.Equal(7, player.Draft.Count);
        });
    }

    [Fact]
    public void CompleteRound_CannotBeCalledTwice()
    {
        var (service, players) = CreateGame();

        SelectSixCardsEach(service, players);
        service.CompleteRound();

        Assert.Throws<InvalidOperationException>(
            () => service.CompleteRound());
    }

    [Fact]
    public void SelectCard_AfterRoundCompleted_Throws()
    {
        var (service, players) = CreateGame();

        SelectSixCardsEach(service, players);
        service.CompleteRound();

        Assert.Throws<InvalidOperationException>(
            () => service.SelectCard(1, 1));
    }

    [Fact]
    public void PassHands_AfterRoundCompleted_Throws()
    {
        var (service, players) = CreateGame();

        SelectSixCardsEach(service, players);
        service.CompleteRound();

        Assert.Throws<InvalidOperationException>(
            () => service.PassHands());
    }

    private static void SelectOneCardEach(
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

    private static void SelectSixCardsEach(
        DraftService service,
        Player[] players)
    {
        for (var turn = 0; turn < 6; turn++)
        {
            SelectOneCardEach(service, players);

            if (turn < 5)
            {
                service.PassHands();
            }
        }
    }

    private static (DraftService Service, Player[] Players) CreateGame(
        PassDirection direction = PassDirection.Left,
        bool alternate = false,
        int roundNumber = 1)
    {
        var players = CreatePlayers(3);

        var service = new DraftService(
            players,
            CreateRules(direction, alternate),
            roundNumber);

        return (service, players);
    }

    private static GameRules CreateRules(
        PassDirection direction = PassDirection.Left,
        bool alternate = false)
    {
        return new GameRules(
            edition: GameEdition.Australia,
            minPlayers: 2,
            maxPlayers: 4,
            roundCount: 4,
            cardsPerPlayer: 7,
            initialPassDirection: direction,
            alternatePassDirection: alternate,
            scoringRules: new IScoringRule[]
            {
                new ThrowCatchDifferenceRule()
            },
            tieBreakCategories: Array.Empty<string>());
    }

    private static Player[] CreatePlayers(int count)
    {
        return Enumerable.Range(1, count)
            .Select(index =>
            {
                var player = new Player(
                    index,
                    $"Player {index}");

                var firstCardId = (index - 1) * 7 + 1;

                player.SetHand(CreateCards(firstCardId, 7));

                return player;
            })
            .ToArray();
    }

    private static Card[] CreateCards(int firstId, int count)
    {
        return Enumerable.Range(firstId, count)
            .Select(id => new Card(
                id,
                $"Test Site {id}",
                1,
                $"Site{id}",
                "Western Australia",
                Array.Empty<CardFeature>()))
            .ToArray();
    }
}
