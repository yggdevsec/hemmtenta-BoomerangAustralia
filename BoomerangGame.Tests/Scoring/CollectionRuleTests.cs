
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Australia;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class CollectionRuleTests
{
    private const int PlayerId = 1;

    private static readonly IReadOnlyDictionary<string, int> CollectionValues =
        new Dictionary<string, int>
        {
            ["Leaves"] = 1,
            ["Wildflowers"] = 2,
            ["Shells"] = 3,
            ["Souvenirs"] = 5
        };

    [Fact]
    public void CalculateScores_ThreeLeavesAndOneShell_Returns12()
    {
        var context = CreateContext(
            "Leaves", "Leaves", "Leaves", "Shells");

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(12, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_TotalSeven_DoublesTo14()
    {
        var context = CreateContext(
            "Souvenirs", "Wildflowers");

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(14, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_TotalEight_DoesNotDouble()
    {
        var context = CreateContext(
            "Souvenirs", "Shells");

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(8, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_SingleLeaf_ReturnsTwo()
    {
        var context = CreateContext("Leaves");

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoCollections_ReturnsZero()
    {
        var context = CreateContext();

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IgnoresOtherFeatureCategories()
    {
        var cards = CreateCards("Leaves").ToArray();

        cards[1] = CreateCard(
            2,
            new CardFeature("Animal", "Kangaroos"));

        var context = CreateContextWithDrafts(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = cards
            });

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_ScoresMultiplePlayersIndependently()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards(
                "Leaves", "Leaves", "Leaves", "Shells"),

            [2] = CreateCards(
                "Souvenirs", "Shells")
        };

        var context = CreateContextWithDrafts(drafts);

        var rule = CreateRule();

        var scores = rule.CalculateScores(context);

        Assert.Equal(12, scores[1]);
        Assert.Equal(8, scores[2]);
        Assert.Equal(2, scores.Count);
    }

    [Fact]
    public void CalculateScores_UnknownCollection_Throws()
    {
        var context = CreateContext("UnknownCollection");

        var rule = CreateRule();

        Assert.Throws<InvalidOperationException>(
            () => rule.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_NullContext_Throws()
    {
        var rule = CreateRule();

        Assert.Throws<ArgumentNullException>(
            () => rule.CalculateScores(null!));
    }

    [Fact]
    public void Constructor_NullCollectionValues_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CollectionRule(null!));
    }

    [Fact]
    public void Constructor_EmptyCollectionValues_Throws()
    {
        var values = new Dictionary<string, int>();

        Assert.Throws<ArgumentException>(
            () => new CollectionRule(values));
    }

    [Fact]
    public void Constructor_EmptyCollectionName_Throws()
    {
        var values = new Dictionary<string, int>
        {
            [""] = 1
        };

        Assert.Throws<ArgumentException>(
            () => new CollectionRule(values));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidCollectionPoints_Throws(int points)
    {
        var values = new Dictionary<string, int>
        {
            ["Leaves"] = points
        };

        Assert.Throws<ArgumentException>(
            () => new CollectionRule(values));
    }

    [Fact]
    public void Constructor_CopiesCollectionValues()
    {
        var values = new Dictionary<string, int>
        {
            ["Leaves"] = 1
        };

        var rule = new CollectionRule(values);

        values["Leaves"] = 20;

        var context = CreateContext("Leaves");

        var scores = rule.CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    private static CollectionRule CreateRule()
    {
        return new CollectionRule(CollectionValues);
    }

    private static ScoringContext CreateContext(
        params string[] collections)
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = CreateCards(collections)
        };

        return CreateContextWithDrafts(drafts);
    }

    private static ScoringContext CreateContextWithDrafts(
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
        params string[] collections)
    {
        if (collections.Length > 7)
        {
            throw new ArgumentException(
                "A player cannot have more than seven cards.",
                nameof(collections));
        }

        return Enumerable.Range(1, 7)
            .Select(index =>
            {
                var features = index <= collections.Length
                    ? new[]
                    {
                        new CardFeature(
                            "Collection",
                            collections[index - 1])
                    }
                    : Array.Empty<CardFeature>();

                return CreateCard(index, features);
            })
            .ToArray();
    }

    private static Card CreateCard(
        int id,
        params CardFeature[] features)
    {
        return new Card(
            id,
            $"Test Site {id}",
            id,
            $"Site{id}",
            "Western Australia",
            features);
    }
}
