
using BoomerangGame.Communication;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Communication;

public sealed class PlayerUpdateTests
{
    [Fact]
    public void Constructor_StoresValidProperties()
    {
        var hand = CreateCards(1, 3);
        var draft = CreateCards(4, 2);

        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = CreateCards(10, 2)
        };

        var update = CreateUpdate(
            playerId: 1,
            roundNumber: 2,
            phase: GamePhase.Drafting,
            hand: hand,
            ownDraft: draft,
            faceUp: faceUp);

        Assert.Equal(1, update.PlayerId);
        Assert.Equal(2, update.RoundNumber);
        Assert.Equal(GamePhase.Drafting, update.Phase);
        Assert.Equal(3, update.Hand.Count);
        Assert.Equal(2, update.OwnDraft.Count);
        Assert.Equal(2, update.FaceUpCardsByPlayer[2].Count);
    }

    [Fact]
    public void Constructor_AllowsZeroPlayerId()
    {
        var update = CreateUpdate(playerId: 0);

        Assert.Equal(0, update.PlayerId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateUpdate(playerId: playerId));
    }

    [Fact]
    public void Constructor_AllowsRoundZeroWhenNotStarted()
    {
        var update = CreateUpdate(
            roundNumber: 0,
            phase: GamePhase.NotStarted);

        Assert.Equal(0, update.RoundNumber);
        Assert.Equal(GamePhase.NotStarted, update.Phase);
    }

    [Theory]
    [InlineData(-1, GamePhase.NotStarted)]
    [InlineData(0, GamePhase.Drafting)]
    [InlineData(0, GamePhase.Scoring)]
    [InlineData(0, GamePhase.Finished)]
    public void Constructor_InvalidRoundNumber_Throws(
        int roundNumber,
        GamePhase phase)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateUpdate(
                roundNumber: roundNumber,
                phase: phase));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Constructor_InvalidGamePhase_Throws(int phase)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateUpdate(
                phase: (GamePhase)phase));
    }

    [Fact]
    public void Constructor_NullHand_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PlayerUpdate(
                1,
                1,
                GamePhase.Drafting,
                null!,
                Array.Empty<Card>(),
                EmptyFaceUp()));
    }

    [Fact]
    public void Constructor_NullOwnDraft_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PlayerUpdate(
                1,
                1,
                GamePhase.Drafting,
                Array.Empty<Card>(),
                null!,
                EmptyFaceUp()));
    }

    [Fact]
    public void Constructor_NullFaceUpCards_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PlayerUpdate(
                1,
                1,
                GamePhase.Drafting,
                Array.Empty<Card>(),
                Array.Empty<Card>(),
                null!));
    }

    [Fact]
    public void Constructor_AllowsEmptyCollections()
    {
        var update = CreateUpdate();

        Assert.Empty(update.Hand);
        Assert.Empty(update.OwnDraft);
        Assert.Empty(update.FaceUpCardsByPlayer);
    }

    [Fact]
    public void Constructor_NullHandCard_Throws()
    {
        var hand = new Card[]
        {
            CreateCard(1),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(hand: hand));
    }

    [Fact]
    public void Constructor_NullDraftCard_Throws()
    {
        var draft = new Card[]
        {
            CreateCard(1),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(ownDraft: draft));
    }

    [Fact]
    public void Constructor_NullFaceUpCard_Throws()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = new Card[]
            {
                CreateCard(1),
                null!
            }
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(faceUp: faceUp));
    }

    [Fact]
    public void Constructor_NullFaceUpCardCollection_Throws()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = null!
        };

        Assert.Throws<ArgumentNullException>(
            () => CreateUpdate(faceUp: faceUp));
    }

    [Fact]
    public void Constructor_DuplicateHandCardIds_Throws()
    {
        var hand = new[]
        {
            CreateCard(1),
            CreateCard(1)
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(hand: hand));
    }

    [Fact]
    public void Constructor_DuplicateDraftCardIds_Throws()
    {
        var draft = new[]
        {
            CreateCard(1),
            CreateCard(1)
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(ownDraft: draft));
    }

    [Fact]
    public void Constructor_DuplicateFaceUpCardIds_Throws()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = new[]
            {
                CreateCard(1),
                CreateCard(1)
            }
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(faceUp: faceUp));
    }

    [Fact]
    public void Constructor_NegativeVisiblePlayerId_Throws()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [-1] = CreateCards(1, 2)
        };

        Assert.Throws<ArgumentException>(
            () => CreateUpdate(faceUp: faceUp));
    }

    [Fact]
    public void Constructor_SameCardIdInDifferentVisiblePlayers_IsAllowed()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = new[] { CreateCard(1) },
            [3] = new[] { CreateCard(1) }
        };

        var update = CreateUpdate(faceUp: faceUp);

        Assert.Equal(2, update.FaceUpCardsByPlayer.Count);
    }

    [Fact]
    public void Constructor_CopiesHandCollection()
    {
        var hand = CreateCards(1, 3).ToList();

        var update = CreateUpdate(hand: hand);

        hand.Clear();

        Assert.Equal(3, update.Hand.Count);
    }

    [Fact]
    public void Constructor_CopiesDraftCollection()
    {
        var draft = CreateCards(4, 3).ToList();

        var update = CreateUpdate(ownDraft: draft);

        draft.Clear();

        Assert.Equal(3, update.OwnDraft.Count);
    }

    [Fact]
    public void Constructor_CopiesFaceUpDictionary()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = CreateCards(10, 2)
        };

        var update = CreateUpdate(faceUp: faceUp);

        faceUp.Clear();

        Assert.Single(update.FaceUpCardsByPlayer);
        Assert.Equal(2, update.FaceUpCardsByPlayer[2].Count);
    }

    [Fact]
    public void Constructor_CopiesFaceUpCardCollection()
    {
        var cards = CreateCards(10, 2).ToList();

        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = cards
        };

        var update = CreateUpdate(faceUp: faceUp);

        cards.Clear();

        Assert.Equal(2, update.FaceUpCardsByPlayer[2].Count);
    }

    [Fact]
    public void Constructor_PreservesCardOrder()
    {
        var hand = new[]
        {
            CreateCard(5),
            CreateCard(2),
            CreateCard(7)
        };

        var update = CreateUpdate(hand: hand);

        Assert.Equal(
            new[] { 5, 2, 7 },
            update.Hand.Select(card => card.Id));
    }

    [Fact]
    public void Hand_CannotBeModifiedExternally()
    {
        var update = CreateUpdate(
            hand: CreateCards(1, 3));

        var hand =
            Assert.IsAssignableFrom<IList<Card>>(update.Hand);

        Assert.Throws<NotSupportedException>(
            () => hand.Add(CreateCard(99)));
    }

    [Fact]
    public void OwnDraft_CannotBeModifiedExternally()
    {
        var update = CreateUpdate(
            ownDraft: CreateCards(1, 3));

        var draft =
            Assert.IsAssignableFrom<IList<Card>>(update.OwnDraft);

        Assert.Throws<NotSupportedException>(
            () => draft.Clear());
    }

    [Fact]
    public void FaceUpDictionary_CannotBeModifiedExternally()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = CreateCards(10, 2)
        };

        var update = CreateUpdate(faceUp: faceUp);

        var dictionary =
            Assert.IsAssignableFrom<IDictionary<int, IReadOnlyList<Card>>>(
                update.FaceUpCardsByPlayer);

        Assert.Throws<NotSupportedException>(
            () => dictionary.Remove(2));
    }

    [Fact]
    public void FaceUpCards_CannotBeModifiedExternally()
    {
        var faceUp = new Dictionary<int, IReadOnlyList<Card>>
        {
            [2] = CreateCards(10, 2)
        };

        var update = CreateUpdate(faceUp: faceUp);

        var cards =
            Assert.IsAssignableFrom<IList<Card>>(
                update.FaceUpCardsByPlayer[2]);

        Assert.Throws<NotSupportedException>(
            () => cards.Add(CreateCard(99)));
    }

    [Fact]
    public void Constructor_WithoutLatestScore_StoresNull()
    {
        var update = CreateUpdate();

        Assert.Null(update.LatestScore);
    }

    [Fact]
    public void Constructor_WithLatestScore_PreservesReference()
    {
        var score = CreateScoreResult();

        var update = CreateUpdate(
            phase: GamePhase.Scoring,
            latestScore: score);

        Assert.Same(score, update.LatestScore);
        Assert.Equal(5, update.LatestScore!.GetTotalScore(1));
    }

    private static PlayerUpdate CreateUpdate(
        int playerId = 1,
        int roundNumber = 1,
        GamePhase phase = GamePhase.Drafting,
        IEnumerable<Card>? hand = null,
        IEnumerable<Card>? ownDraft = null,
        IReadOnlyDictionary<int, IReadOnlyList<Card>>? faceUp = null,
        ScoreResult? latestScore = null)
    {
        return new PlayerUpdate(
            playerId,
            roundNumber,
            phase,
            hand ?? Array.Empty<Card>(),
            ownDraft ?? Array.Empty<Card>(),
            faceUp ?? EmptyFaceUp(),
            latestScore);
    }

    private static Dictionary<int, IReadOnlyList<Card>> EmptyFaceUp()
    {
        return new Dictionary<int, IReadOnlyList<Card>>();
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
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }

    private static ScoreResult CreateScoreResult()
    {
        var scores =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = 5
                }
            };

        return new ScoreResult(
            1,
            ScoringPhase.Round,
            scores);
    }
}
