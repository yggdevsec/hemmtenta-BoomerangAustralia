
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class MatchingPairsRuleTests
{
    private const int PlayerId = 1;
    private const string CategoryName = "Animals";
    private const string FeatureCategory = "Animal";

    private static readonly IReadOnlyDictionary<string, int> AnimalPoints =
        new Dictionary<string, int>
        {
            ["Kangaroos"] = 3,
            ["Emus"] = 4,
            ["Wombats"] = 5,
            ["Koalas"] = 7,
            ["Platypuses"] = 9
        };

    [Fact]
    public void Constructor_StoresRuleMetadata()
    {
        var rule = CreateRule();

        Assert.Equal(CategoryName, rule.Category);
        Assert.Equal(ScoringPhase.Round, rule.Phase);
        Assert.False(rule.IsBonus);
    }

    [Fact]
    public void CalculateScores_TwoKangaroos_ReturnsThree()
    {
        var context = CreateContext(
            "Kangaroos", "Kangaroos");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_FourKangaroos_ReturnsSix()
    {
        var context = CreateContext(
            "Kangaroos",
            "Kangaroos",
            "Kangaroos",
            "Kangaroos");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(6, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_ThreeKangaroos_ReturnsThree()
    {
        var context = CreateContext(
            "Kangaroos",
            "Kangaroos",
            "Kangaroos");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_FiveKangaroos_ReturnsSix()
    {
        var context = CreateContext(
            "Kangaroos",
            "Kangaroos",
            "Kangaroos",
            "Kangaroos",
            "Kangaroos");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(6, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultipleAnimalPairs_SumsPoints()
    {
        var context = CreateContext(
            "Kangaroos",
            "Kangaroos",
            "Emus",
            "Emus");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(7, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_KoalasAndPlatypuses_ReturnsSixteen()
    {
        var context = CreateContext(
            "Koalas",
            "Koalas",
            "Platypuses",
            "Platypuses");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(16, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoMatchingAnimals_ReturnsZero()
    {
        var context = CreateContext(
            "Kangaroos",
            "Emus",
            "Wombats",
            "Koalas",
            "Platypuses");

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoAnimals_ReturnsZero()
    {
        var context = CreateContext();

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IgnoresOtherFeatureCategories()
    {
        var cards = Enumerable.Range(1, 7)
            .Select(index =>
                CreateCard(
                    index,
                    new CardFeature("Collection", "Leaves")))
            .ToArray();

        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = cards
        };

        var context = CreateContext(drafts);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultiplePlayers_ScoresIndependently()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards(
                "Kangaroos",
                "Kangaroos",
                "Emus"),

            [2] = CreateCards(
                "Koalas",
                "Koalas",
                "Platypuses",
                "Platypuses")
        };

        var context = CreateContext(drafts);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[1]);
        Assert.Equal(16, scores[2]);
        Assert.Equal(2, scores.Count);
    }

    [Fact]
    public void CalculateScores_UnknownAnimal_Throws()
    {
        var context = CreateContext("UnknownAnimal");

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
    public void Constructor_NullAnimalPoints_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new MatchingPairsRule(
                CategoryName,
                FeatureCategory,
                null!));
    }

    [Fact]
    public void Constructor_EmptyAnimalPoints_Throws()
    {
        var points = new Dictionary<string, int>();

        Assert.Throws<ArgumentException>(
            () => new MatchingPairsRule(
                CategoryName,
                FeatureCategory,
                points));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidCategory_Throws(string category)
    {
        Assert.Throws<ArgumentException>(
            () => new MatchingPairsRule(
                category,
                FeatureCategory,
                AnimalPoints));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidFeatureCategory_Throws(
        string featureCategory)
    {
        Assert.Throws<ArgumentException>(
            () => new MatchingPairsRule(
                CategoryName,
                featureCategory,
                AnimalPoints));
    }

    [Fact]
    public void Constructor_EmptyAnimalName_Throws()
    {
        var points = new Dictionary<string, int>
        {
            [""] = 3
        };

        Assert.Throws<ArgumentException>(
            () => new MatchingPairsRule(
                CategoryName,
                FeatureCategory,
                points));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidPairPoints_Throws(int points)
    {
        var values = new Dictionary<string, int>
        {
            ["Kangaroos"] = points
        };

        Assert.Throws<ArgumentException>(
            () => new MatchingPairsRule(
                CategoryName,
                FeatureCategory,
                values));
    }

    [Fact]
    public void Constructor_CopiesAnimalPoints()
    {
        var points = new Dictionary<string, int>
        {
            ["Kangaroos"] = 3
        };

        var rule = new MatchingPairsRule(
            CategoryName,
            FeatureCategory,
            points);

        points["Kangaroos"] = 99;

        var context = CreateContext(
            "Kangaroos", "Kangaroos");

        var scores = rule.CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IntegerOverflow_Throws()
    {
        var points = new Dictionary<string, int>
        {
            ["Kangaroos"] = int.MaxValue
        };

        var rule = new MatchingPairsRule(
            CategoryName,
            FeatureCategory,
            points);

        var context = CreateContext(
            "Kangaroos",
            "Kangaroos",
            "Kangaroos",
            "Kangaroos");

        Assert.Throws<OverflowException>(
            () => rule.CalculateScores(context));
    }

    private static MatchingPairsRule CreateRule()
    {
        return new MatchingPairsRule(
            CategoryName,
            FeatureCategory,
            AnimalPoints);
    }

    private static ScoringContext CreateContext(
        params string[] animals)
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = CreateCards(animals)
        };

        return CreateContext(drafts);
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
        params string[] animals)
    {
        if (animals.Length > 7)
        {
            throw new ArgumentException(
                "A player cannot have more than seven cards.",
                nameof(animals));
        }

        return Enumerable.Range(1, 7)
            .Select(index =>
            {
                var features = index <= animals.Length
                    ? new[]
                    {
                        new CardFeature(
                            FeatureCategory,
                            animals[index - 1])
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
