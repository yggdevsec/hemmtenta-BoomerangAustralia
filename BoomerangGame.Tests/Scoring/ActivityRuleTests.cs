
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class ActivityRuleTests
{
    private const int PlayerId = 1;
    private const string Swimming = "Swimming";
    private const string Bushwalking = "Bushwalking";

    private static readonly string[] ValidActivities =
    {
        Swimming,
        Bushwalking,
        "Indigenous Culture",
        "Sightseeing"
    };

    private static readonly IReadOnlyDictionary<int, int> ActivityPoints =
        new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 0,
            [2] = 2,
            [3] = 4,
            [4] = 7,
            [5] = 10,
            [6] = 15
        };

    [Fact]
    public void Rule_HasCorrectMetadata()
    {
        var rule = CreateRule();

        Assert.Equal("Activities", rule.Category);
        Assert.Equal(ScoringPhase.Round, rule.Phase);
        Assert.False(rule.IsBonus);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 7)]
    [InlineData(5, 10)]
    [InlineData(6, 15)]
    public void CalculateScores_ReturnsCorrectPoints(
        int activityCount,
        int expectedPoints)
    {
        var context = CreateSinglePlayerContext(activityCount);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(expectedPoints, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoActivitySelected_ReturnsZero()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 4,
            selectedActivity: null);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_SelectedActivityNotOnCards_ReturnsZero()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 0);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IgnoresOtherActivitiesAndCategories()
    {
        var cards = new[]
        {
            CreateCard(1, new CardFeature("Activity", Swimming)),
            CreateCard(2, new CardFeature("Activity", Swimming)),
            CreateCard(3, new CardFeature("Activity", Bushwalking)),
            CreateCard(4, new CardFeature("Collection", Swimming))
        };

        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = cards
            },
            new Dictionary<int, IReadOnlyCollection<string>>
            {
                [PlayerId] = new[] { Swimming }
            });

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultiplePlayers_ScoresIndependently()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards(3, Swimming),
            [2] = CreateCards(5, Bushwalking),
            [3] = CreateCards(1, Swimming)
        };

        var selected = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [1] = new[] { Swimming },
            [2] = new[] { Bushwalking },
            [3] = new[] { Swimming }
        };

        var context = CreateContext(drafts, selected);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(4, scores[1]);
        Assert.Equal(10, scores[2]);
        Assert.Equal(0, scores[3]);
        Assert.Equal(3, scores.Count);
    }

    [Fact]
    public void CalculateScores_AlreadyUsedActivity_Throws()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 3,
            selectedActivity: Swimming,
            usedActivities: new[] { Swimming });

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_PreviouslyUsedDifferentActivity_IsAllowed()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 3,
            selectedActivity: Swimming,
            usedActivities: new[] { Bushwalking });

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(4, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultipleSelectedActivities_Throws()
    {
        var drafts = CreateDrafts(3);

        var selected = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { Swimming, Bushwalking }
        };

        var context = CreateContext(drafts, selected);

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("UnknownActivity")]
    public void CalculateScores_InvalidSelectedActivity_Throws(
        string activity)
    {
        var context = CreateSinglePlayerContext(
            activityCount: 3,
            selectedActivity: activity);

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_MissingActivitySelection_Throws()
    {
        var context = CreateContext(
            CreateDrafts(3),
            selected: new Dictionary<int, IReadOnlyCollection<string>>());

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_MissingUsedActivities_Throws()
    {
        var context = CreateContext(
            CreateDrafts(3),
            selected: new Dictionary<int, IReadOnlyCollection<string>>
            {
                [PlayerId] = new[] { Swimming }
            },
            used: new Dictionary<int, IReadOnlyCollection<string>>());

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_UnconfiguredActivityCount_Throws()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 7);

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => CreateRule().CalculateScores(null!));
    }

    [Fact]
    public void CalculateScores_NoPlayers_ReturnsEmptyScores()
    {
        var context = CreateContext(
            new Dictionary<int, IReadOnlyList<Card>>());

        var scores = CreateRule().CalculateScores(context);

        Assert.Empty(scores);
    }

    [Fact]
    public void CalculateScores_DoesNotModifyUsedActivities()
    {
        var context = CreateSinglePlayerContext(
            activityCount: 3,
            selectedActivity: Swimming,
            usedActivities: new[] { Bushwalking });

        CreateRule().CalculateScores(context);

        Assert.Single(context.UsedActivitiesByPlayer[PlayerId]);
        Assert.Contains(
            Bushwalking,
            context.UsedActivitiesByPlayer[PlayerId]);
        Assert.DoesNotContain(
            Swimming,
            context.UsedActivitiesByPlayer[PlayerId]);
    }

    [Fact]
    public void CalculateScores_ResultIsReadOnly()
    {
        var context = CreateSinglePlayerContext(3);

        var scores = CreateRule().CalculateScores(context);

        var dictionary =
            Assert.IsAssignableFrom<IDictionary<int, int>>(scores);

        Assert.Throws<NotSupportedException>(
            () => dictionary[PlayerId] = 100);
    }

    [Fact]
    public void Constructor_NullActivities_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ActivityRule(null!, ActivityPoints));
    }

    [Fact]
    public void Constructor_NullPoints_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ActivityRule(ValidActivities, null!));
    }

    [Fact]
    public void Constructor_EmptyActivities_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new ActivityRule(
                Array.Empty<string>(),
                ActivityPoints));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidActivityName_Throws(string activity)
    {
        Assert.Throws<ArgumentException>(
            () => new ActivityRule(
                new[] { activity },
                ActivityPoints));
    }

    [Fact]
    public void Constructor_DuplicateActivities_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new ActivityRule(
                new[] { Swimming, Swimming },
                ActivityPoints));
    }

    [Fact]
    public void Constructor_MissingZeroCount_Throws()
    {
        var points = new Dictionary<int, int>
        {
            [1] = 0,
            [2] = 2
        };

        Assert.Throws<ArgumentException>(
            () => new ActivityRule(ValidActivities, points));
    }

    [Fact]
    public void Constructor_NonzeroPointsForZeroIcons_Throws()
    {
        var points = new Dictionary<int, int>
        {
            [0] = 1,
            [1] = 0
        };

        Assert.Throws<ArgumentException>(
            () => new ActivityRule(ValidActivities, points));
    }

    [Fact]
    public void Constructor_NegativeIconCount_Throws()
    {
        var points = new Dictionary<int, int>
        {
            [0] = 0,
            [-1] = 2
        };

        Assert.Throws<ArgumentException>(
            () => new ActivityRule(ValidActivities, points));
    }

    [Fact]
    public void Constructor_NegativePoints_Throws()
    {
        var points = new Dictionary<int, int>
        {
            [0] = 0,
            [2] = -2
        };

        Assert.Throws<ArgumentException>(
            () => new ActivityRule(ValidActivities, points));
    }

    [Fact]
    public void Constructor_CopiesConfiguration()
    {
        var activities = new List<string>
        {
            Swimming
        };

        var points = new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 0,
            [2] = 2
        };

        var rule = new ActivityRule(activities, points);

        activities.Clear();
        points[2] = 100;

        var context = CreateSinglePlayerContext(2);

        var scores = rule.CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    private static ActivityRule CreateRule()
    {
        return new ActivityRule(ValidActivities, ActivityPoints);
    }

    private static ScoringContext CreateSinglePlayerContext(
        int activityCount,
        string? selectedActivity = Swimming,
        IEnumerable<string>? usedActivities = null)
    {
        var selected = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = selectedActivity is null
                ? Array.Empty<string>()
                : new[] { selectedActivity }
        };

        var used = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = usedActivities?.ToArray()
                ?? Array.Empty<string>()
        };

        return CreateContext(
            CreateDrafts(activityCount),
            selected,
            used);
    }

    private static IReadOnlyDictionary<int, IReadOnlyList<Card>>
        CreateDrafts(int activityCount)
    {
        return new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = CreateCards(activityCount, Swimming)
        };
    }

    private static IReadOnlyList<Card> CreateCards(
        int activityCount,
        string activity)
    {
        if (activityCount < 0 || activityCount > 7)
        {
            throw new ArgumentOutOfRangeException(nameof(activityCount));
        }

        return Enumerable.Range(1, 7)
            .Select(index =>
                index <= activityCount
                    ? CreateCard(
                        index,
                        new CardFeature("Activity", activity))
                    : CreateCard(index))
            .ToArray();
    }

    private static Card CreateCard(
        int id,
        params CardFeature[] features)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            features);
    }

    private static ScoringContext CreateContext(
        IReadOnlyDictionary<int, IReadOnlyList<Card>> drafts,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? selected = null,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? used = null)
    {
        selected ??= drafts.Keys.ToDictionary(
            playerId => playerId,
            _ => (IReadOnlyCollection<string>)Array.Empty<string>());

        used ??= drafts.Keys.ToDictionary(
            playerId => playerId,
            _ => (IReadOnlyCollection<string>)Array.Empty<string>());

        return new ScoringContext(
            roundNumber: 1,
            phase: ScoringPhase.Round,
            draftsByPlayer: drafts,
            visitedSitesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            claimedRegions: new Dictionary<string, int>(),
            usedActivitiesByPlayer: used,
            selectedActivitiesByPlayer: selected,
            scoreHistory: Array.Empty<ScoreResult>());
    }
}
