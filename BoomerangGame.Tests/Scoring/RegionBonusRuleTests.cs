
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class RegionBonusRuleTests
{
    private const int PlayerId = 1;
    private const string WesternAustralia = "Western Australia";
    private const string Queensland = "Queensland";

    [Fact]
    public void Rule_HasCorrectMetadata()
    {
        var rule = CreateRule();

        Assert.Equal("RegionBonus", rule.Category);
        Assert.Equal(ScoringPhase.Round, rule.Phase);
        Assert.True(rule.IsBonus);
    }

    [Fact]
    public void CalculateScores_CompletedRegion_ReturnsThree()
    {
        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D"));

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IncompleteRegion_ReturnsZero()
    {
        var context = CreateContext(
            CreateDrafts("A", "B", "C"));

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_PreviouslyVisitedSites_CountTowardsCompletion()
    {
        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { "A", "B", "C" }
        };

        var context = CreateContext(
            CreateDrafts("D"),
            visited: visited);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_AlreadyClaimedRegion_ReturnsZero()
    {
        var claimed = new Dictionary<string, int>
        {
            [WesternAustralia] = 2
        };

        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D"),
            claimed: claimed);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_TwoPlayersCompleteSameRegion_BothReceiveBonus()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards("A", "B", "C", "D"),
            [2] = CreateCards("A", "B", "C", "D")
        };

        var context = CreateContext(drafts);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[1]);
        Assert.Equal(3, scores[2]);
    }

    [Fact]
    public void CalculateScores_OnlyCompletedPlayerReceivesBonus()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards("A", "B", "C", "D"),
            [2] = CreateCards("A", "B", "C")
        };

        var context = CreateContext(drafts);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[1]);
        Assert.Equal(0, scores[2]);
    }

    [Fact]
    public void CalculateScores_TwoCompletedRegions_ReturnsSix()
    {
        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { "A", "B", "C" }
        };

        var context = CreateContext(
            CreateDrafts("D", "E", "F", "G", "H"),
            visited: visited);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(6, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_ClaimedRegionDoesNotPreventOtherRegionBonus()
    {
        var claimed = new Dictionary<string, int>
        {
            [WesternAustralia] = 2
        };

        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D", "E", "F", "G", "H"),
            claimed: claimed);

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoCards_ReturnsZero()
    {
        var context = CreateContext(CreateDrafts());

        var scores = CreateRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MissingVisitedSites_Throws()
    {
        var context = CreateContext(
            CreateDrafts("A"),
            visited: new Dictionary<int, IReadOnlyCollection<string>>());

        Assert.Throws<InvalidOperationException>(
            () => CreateRule().CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_NullContext_Throws()
    {
        var rule = CreateRule();

        Assert.Throws<ArgumentNullException>(
            () => rule.CalculateScores(null!));
    }

    [Fact]
    public void CalculateScores_NoPlayers_ReturnsEmptyScores()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>();

        var context = CreateContext(drafts);

        var scores = CreateRule().CalculateScores(context);

        Assert.Empty(scores);
    }

    [Fact]
    public void CalculateScores_DoesNotModifyContext()
    {
        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { "A", "B", "C" }
        };

        var context = CreateContext(
            CreateDrafts("D"),
            visited: visited);

        CreateRule().CalculateScores(context);

        Assert.Equal(3, context.VisitedSitesByPlayer[PlayerId].Count);
        Assert.Empty(context.ClaimedRegions);
    }

    [Fact]
    public void CalculateScores_ResultIsReadOnly()
    {
        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D"));

        var scores = CreateRule().CalculateScores(context);

        var dictionary =
            Assert.IsAssignableFrom<IDictionary<int, int>>(scores);

        Assert.Throws<NotSupportedException>(
            () => dictionary[PlayerId] = 100);
    }

    [Fact]
    public void Constructor_NullCards_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new RegionBonusRule(null!, CreateBonusPoints()));
    }

    [Fact]
    public void Constructor_NullBonusPoints_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new RegionBonusRule(CreateRegionCards(), null!));
    }

    [Fact]
    public void Constructor_NoRegions_Throws()
    {
        var cards = new[]
        {
            CreateCard(1, "A", null)
        };

        Assert.Throws<ArgumentException>(
            () => new RegionBonusRule(cards, CreateBonusPoints()));
    }

    [Fact]
    public void Constructor_DuplicateSiteIds_Throws()
    {
        var cards = new[]
        {
            CreateCard(1, "A", WesternAustralia),
            CreateCard(2, "A", WesternAustralia)
        };

        Assert.Throws<ArgumentException>(
            () => new RegionBonusRule(cards, CreateBonusPoints()));
    }

    [Fact]
    public void Constructor_MissingRegionBonusConfiguration_Throws()
    {
        var bonuses = new Dictionary<string, int>
        {
            [WesternAustralia] = 3
        };

        Assert.Throws<ArgumentException>(
            () => new RegionBonusRule(CreateRegionCards(), bonuses));
    }

    [Fact]
    public void Constructor_UnknownRegionConfiguration_Throws()
    {
        var bonuses = new Dictionary<string, int>
        {
            [WesternAustralia] = 3,
            ["Unknown Region"] = 3
        };

        Assert.Throws<ArgumentException>(
            () => new RegionBonusRule(CreateRegionCards(), bonuses));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidBonusPoints_Throws(int points)
    {
        var bonuses = CreateBonusPoints();

        bonuses[WesternAustralia] = points;

        Assert.Throws<ArgumentException>(
            () => new RegionBonusRule(CreateRegionCards(), bonuses));
    }

    [Fact]
    public void Constructor_CopiesBonusConfiguration()
    {
        var bonuses = CreateBonusPoints();

        var rule = new RegionBonusRule(
            CreateRegionCards(),
            bonuses);

        bonuses[WesternAustralia] = 100;

        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D"));

        var scores = rule.CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_IntegerOverflow_Throws()
    {
        var bonuses = new Dictionary<string, int>
        {
            [WesternAustralia] = int.MaxValue,
            [Queensland] = int.MaxValue
        };

        var rule = new RegionBonusRule(
            CreateRegionCards(),
            bonuses);

        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D", "E", "F", "G", "H"));

        Assert.Throws<OverflowException>(
            () => rule.CalculateScores(context));
    }

    private static RegionBonusRule CreateRule()
    {
        return new RegionBonusRule(
            CreateRegionCards(),
            CreateBonusPoints());
    }

    private static Dictionary<string, int> CreateBonusPoints()
    {
        return new Dictionary<string, int>
        {
            [WesternAustralia] = 3,
            [Queensland] = 3
        };
    }

    private static Card[] CreateRegionCards()
    {
        return new[]
        {
            CreateCard(1, "A", WesternAustralia),
            CreateCard(2, "B", WesternAustralia),
            CreateCard(3, "C", WesternAustralia),
            CreateCard(4, "D", WesternAustralia),
            CreateCard(5, "E", Queensland),
            CreateCard(6, "F", Queensland),
            CreateCard(7, "G", Queensland),
            CreateCard(8, "H", Queensland)
        };
    }

    private static Card CreateCard(
        int id,
        string siteId,
        string? regionId)
    {
        return new Card(
            id,
            $"Test Site {siteId}",
            1,
            siteId,
            regionId,
            Array.Empty<CardFeature>());
    }

    private static IReadOnlyDictionary<int, IReadOnlyList<Card>>
        CreateDrafts(params string[] siteIds)
    {
        return new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = CreateCards(siteIds)
        };
    }

    private static IReadOnlyList<Card> CreateCards(
        params string[] siteIds)
    {
        return CreateRegionCards()
            .Where(card => siteIds.Contains(
                card.SiteId,
                StringComparer.Ordinal))
            .ToArray();
    }

    private static ScoringContext CreateContext(
        IReadOnlyDictionary<int, IReadOnlyList<Card>> drafts,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? visited = null,
        IReadOnlyDictionary<string, int>? claimed = null)
    {
        visited ??= drafts.Keys.ToDictionary(
            playerId => playerId,
            playerId => (IReadOnlyCollection<string>)Array.Empty<string>());

        return new ScoringContext(
            roundNumber: 1,
            phase: ScoringPhase.Round,
            draftsByPlayer: drafts,
            visitedSitesByPlayer: visited,
            claimedRegions: claimed ?? new Dictionary<string, int>(),
            usedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            selectedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            scoreHistory: Array.Empty<ScoreResult>());
    }
}
