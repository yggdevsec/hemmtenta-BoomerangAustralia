
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class ThrowCatchDifferenceRuleTests
{
    private const int PlayerId = 1;

    [Fact]
    public void Rule_HasCorrectMetadata()
    {
        var rule = new ThrowCatchDifferenceRule();

        Assert.Equal("ThrowCatch", rule.Category);
        Assert.Equal(ScoringPhase.Round, rule.Phase);
        Assert.False(rule.IsBonus);
    }

    [Theory]
    [InlineData(1, 7, 6)]
    [InlineData(7, 1, 6)]
    [InlineData(4, 4, 0)]
    [InlineData(2, 6, 4)]
    public void CalculateScores_ReturnsAbsoluteDifference(
        int throwNumber,
        int catchNumber,
        int expected)
    {
        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = CreateCards(
                    throwNumber, 3, 3, 3, 3, 3, catchNumber)
            });

        var rule = new ThrowCatchDifferenceRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(expected, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_UsesOnlyFirstAndLastCard()
    {
        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = CreateCards(
                    2, 100, 200, 300, 400, 500, 7)
            });

        var rule = new ThrowCatchDifferenceRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(5, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultiplePlayers_ScoresIndependently()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards(1, 3, 3, 3, 3, 3, 7),
            [2] = CreateCards(6, 3, 3, 3, 3, 3, 2),
            [3] = CreateCards(4, 3, 3, 3, 3, 3, 4)
        };

        var context = CreateContext(drafts);

        var rule = new ThrowCatchDifferenceRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(6, scores[1]);
        Assert.Equal(4, scores[2]);
        Assert.Equal(0, scores[3]);
        Assert.Equal(3, scores.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CalculateScores_FewerThanTwoCards_Throws(int cardCount)
    {
        var cards = Enumerable.Range(1, cardCount)
            .Select(index => CreateCard(index, index))
            .ToArray();

        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = cards
            });

        var rule = new ThrowCatchDifferenceRule();

        Assert.Throws<InvalidOperationException>(
            () => rule.CalculateScores(context));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CalculateScores_NullThrowOrCatchCard_Throws(
        bool nullThrow)
    {
        var cards = new[]
        {
            CreateCard(1, 2),
            CreateCard(2, 5)
        };

        cards[nullThrow ? 0 : 1] = null!;

        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = cards
            });

        var rule = new ThrowCatchDifferenceRule();

        Assert.Throws<InvalidOperationException>(
            () => rule.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_NullContext_Throws()
    {
        var rule = new ThrowCatchDifferenceRule();

        Assert.Throws<ArgumentNullException>(
            () => rule.CalculateScores(null!));
    }

    [Fact]
    public void CalculateScores_NoPlayers_ReturnsEmptyScores()
    {
        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>());

        var rule = new ThrowCatchDifferenceRule();

        var scores = rule.CalculateScores(context);

        Assert.Empty(scores);
    }

    [Fact]
    public void CalculateScores_ResultIsReadOnly()
    {
        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = CreateCards(1, 7)
            });

        var rule = new ThrowCatchDifferenceRule();

        var scores = rule.CalculateScores(context);

        var dictionary =
            Assert.IsAssignableFrom<IDictionary<int, int>>(scores);

        Assert.Throws<NotSupportedException>(
            () => dictionary[PlayerId] = 100);
    }

    private static ScoringContext CreateContext(
        IReadOnlyDictionary<int, IReadOnlyList<Card>> drafts)
    {
        return new ScoringContext(
            roundNumber: 1,
            phase: ScoringPhase.Round,
            draftsByPlayer: drafts,
            visitedSitesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            claimedRegions:
                new Dictionary<string, int>(),
            usedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            selectedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            scoreHistory: Array.Empty<ScoreResult>());
    }

    private static IReadOnlyList<Card> CreateCards(
        params int[] numbers)
    {
        return numbers
            .Select((number, index) =>
                CreateCard(index + 1, number))
            .ToArray();
    }

    private static Card CreateCard(int id, int number)
    {
        return new Card(
            id,
            $"Test Site {id}",
            number,
            $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }
}
