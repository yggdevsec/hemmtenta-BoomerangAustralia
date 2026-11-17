
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class TouristSiteRuleTests
{
    private const int PlayerId = 1;

    [Fact]
    public void Rule_HasCorrectMetadata()
    {
        var rule = new TouristSiteRule();

        Assert.Equal("TouristSites", rule.Category);
        Assert.Equal(ScoringPhase.Round, rule.Phase);
        Assert.False(rule.IsBonus);
    }

    [Fact]
    public void CalculateScores_SevenUniqueSites_ReturnsSeven()
    {
        var context = CreateContext(
            CreateDrafts("A", "B", "C", "D", "E", "F", "G"));

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(7, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_OneSite_ReturnsOne()
    {
        var context = CreateContext(
            CreateDrafts("A"));

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(1, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_DuplicateSites_CountsOnlyOnce()
    {
        var context = CreateContext(
            CreateDrafts("A", "A", "B", "B", "C", "C", "C"));

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(3, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_PreviouslyVisitedSites_AreNotScoredAgain()
    {
        var drafts = CreateDrafts("A", "B", "C", "D");

        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { "A", "B" }
        };

        var context = CreateContext(drafts, visited);

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(2, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_AllSitesPreviouslyVisited_ReturnsZero()
    {
        var drafts = CreateDrafts("A", "B", "C");

        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new[] { "A", "B", "C" }
        };

        var context = CreateContext(drafts, visited);

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_NoCards_ReturnsZero()
    {
        var context = CreateContext(CreateDrafts());

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(0, scores[PlayerId]);
    }

    [Fact]
    public void CalculateScores_MultiplePlayers_ScoresIndependently()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards("A", "B", "C"),
            [2] = CreateCards("A", "C", "D"),
            [3] = CreateCards("E", "F", "G")
        };

        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [1] = new[] { "A" },
            [2] = new[] { "A", "C" },
            [3] = Array.Empty<string>()
        };

        var context = CreateContext(drafts, visited);

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(2, scores[1]);
        Assert.Equal(1, scores[2]);
        Assert.Equal(3, scores[3]);
        Assert.Equal(3, scores.Count);
    }

    [Fact]
    public void CalculateScores_SameSiteForDifferentPlayers_ScoresBoth()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = CreateCards("A"),
            [2] = CreateCards("A")
        };

        var context = CreateContext(drafts);

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Equal(1, scores[1]);
        Assert.Equal(1, scores[2]);
    }

    [Fact]
    public void CalculateScores_MissingVisitedSites_Throws()
    {
        var drafts = CreateDrafts("A", "B");

        var visited =
            new Dictionary<int, IReadOnlyCollection<string>>();

        var context = CreateContext(drafts, visited);

        var rule = new TouristSiteRule();

        Assert.Throws<InvalidOperationException>(
            () => rule.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_NullContext_Throws()
    {
        var rule = new TouristSiteRule();

        Assert.Throws<ArgumentNullException>(
            () => rule.CalculateScores(null!));
    }

    [Fact]
    public void CalculateScores_NoPlayers_ReturnsEmptyScores()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>();

        var context = CreateContext(drafts);

        var scores = new TouristSiteRule().CalculateScores(context);

        Assert.Empty(scores);
    }

    [Fact]
    public void CalculateScores_DoesNotModifyVisitedSites()
    {
        var drafts = CreateDrafts("A", "B", "C");

        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = new List<string> { "A" }
        };

        var context = CreateContext(drafts, visited);

        var rule = new TouristSiteRule();

        rule.CalculateScores(context);

        Assert.Single(context.VisitedSitesByPlayer[PlayerId]);
        Assert.Contains("A", context.VisitedSitesByPlayer[PlayerId]);
        Assert.DoesNotContain("B", context.VisitedSitesByPlayer[PlayerId]);
        Assert.DoesNotContain("C", context.VisitedSitesByPlayer[PlayerId]);
    }

    [Fact]
    public void CalculateScores_ResultIsReadOnly()
    {
        var context = CreateContext(CreateDrafts("A"));

        var scores = new TouristSiteRule().CalculateScores(context);

        var dictionary =
            Assert.IsAssignableFrom<IDictionary<int, int>>(scores);

        Assert.Throws<NotSupportedException>(
            () => dictionary[PlayerId] = 100);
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
        return siteIds
            .Select((siteId, index) =>
                new Card(
                    index + 1,
                    $"Test Site {siteId}",
                    index + 1,
                    siteId,
                    "Western Australia",
                    Array.Empty<CardFeature>()))
            .ToArray();
    }

    private static ScoringContext CreateContext(
        IReadOnlyDictionary<int, IReadOnlyList<Card>> drafts,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? visited = null)
    {
        visited ??= drafts.Keys.ToDictionary(
            playerId => playerId,
            playerId => (IReadOnlyCollection<string>)Array.Empty<string>());

        return new ScoringContext(
            roundNumber: 1,
            phase: ScoringPhase.Round,
            draftsByPlayer: drafts,
            visitedSitesByPlayer: visited,
            claimedRegions: new Dictionary<string, int>(),
            usedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            selectedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            scoreHistory: Array.Empty<ScoreResult>());
    }
}
