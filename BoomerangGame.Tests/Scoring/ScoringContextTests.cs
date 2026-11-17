
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class ScoringContextTests
{
    private const int PlayerId = 1;

    [Fact]
    public void Constructor_StoresRoundNumberAndPhase()
    {
        var context = CreateContext(
            roundNumber: 2,
            phase: ScoringPhase.Final);

        Assert.Equal(2, context.RoundNumber);
        Assert.Equal(ScoringPhase.Final, context.Phase);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Constructor_RejectsInvalidRoundNumber(int roundNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateContext(roundNumber: roundNumber));
    }

    [Fact]
    public void Constructor_AcceptsEmptyCollections()
    {
        var context = CreateContext();

        Assert.Empty(context.DraftsByPlayer);
        Assert.Empty(context.VisitedSitesByPlayer);
        Assert.Empty(context.ClaimedRegions);
        Assert.Empty(context.UsedActivitiesByPlayer);
        Assert.Empty(context.SelectedActivitiesByPlayer);
        Assert.Empty(context.ScoreHistory);
    }

    [Fact]
    public void Constructor_CopiesPlayerDrafts()
    {
        var cards = new List<Card>
        {
            CreateCard(1)
        };

        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = cards
        };

        var context = CreateContext(drafts: drafts);

        cards.Add(CreateCard(2));
        drafts.Clear();

        Assert.Single(context.DraftsByPlayer);
        Assert.Single(context.DraftsByPlayer[PlayerId]);
        Assert.Equal(1, context.DraftsByPlayer[PlayerId][0].Id);
    }

    [Fact]
    public void Constructor_CopiesVisitedSites()
    {
        var sites = new List<string>
        {
            "A"
        };

        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = sites
        };

        var context = CreateContext(visited: visited);

        sites.Add("B");
        visited.Clear();

        Assert.Single(context.VisitedSitesByPlayer);
        Assert.Equal(
            new[] { "A" },
            context.VisitedSitesByPlayer[PlayerId]);
    }

    [Fact]
    public void Constructor_CopiesClaimedRegions()
    {
        var regions = new Dictionary<string, int>
        {
            ["Western Australia"] = PlayerId
        };

        var context = CreateContext(regions: regions);

        regions["Western Australia"] = 2;
        regions["Queensland"] = 2;

        Assert.Single(context.ClaimedRegions);
        Assert.Equal(
            PlayerId,
            context.ClaimedRegions["Western Australia"]);
    }

    [Fact]
    public void Constructor_CopiesUsedActivities()
    {
        var activities = new List<string>
        {
            "Swimming"
        };

        var used = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = activities
        };

        var context = CreateContext(used: used);

        activities.Add("Bushwalking");
        used.Clear();

        Assert.Single(context.UsedActivitiesByPlayer);
        Assert.Equal(
            new[] { "Swimming" },
            context.UsedActivitiesByPlayer[PlayerId]);
    }

    [Fact]
    public void Constructor_CopiesSelectedActivities()
    {
        var activities = new List<string>
        {
            "Sightseeing"
        };

        var selected = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = activities
        };

        var context = CreateContext(selected: selected);

        activities.Add("Swimming");
        selected.Clear();

        Assert.Single(context.SelectedActivitiesByPlayer);
        Assert.Equal(
            new[] { "Sightseeing" },
            context.SelectedActivitiesByPlayer[PlayerId]);
    }

    [Fact]
    public void Constructor_CopiesScoreHistory()
    {
        var result = new ScoreResult(
            1,
            ScoringPhase.Round,
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [PlayerId] = new Dictionary<string, int>
                {
                    ["Collections"] = 12
                }
            });

        var history = new List<ScoreResult>
        {
            result
        };

        var context = CreateContext(history: history);

        history.Clear();

        Assert.Single(context.ScoreHistory);
        Assert.Same(result, context.ScoreHistory[0]);
    }

    [Fact]
    public void Constructor_RejectsNullPlayerDraft()
    {
        var drafts = new Dictionary<int, IReadOnlyList<Card>>
        {
            [PlayerId] = null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateContext(drafts: drafts));
    }

    [Fact]
    public void Constructor_RejectsNullVisitedSitesCollection()
    {
        var visited = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateContext(visited: visited));
    }

    [Fact]
    public void Constructor_RejectsNullUsedActivitiesCollection()
    {
        var used = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateContext(used: used));
    }

    [Fact]
    public void Constructor_RejectsNullSelectedActivitiesCollection()
    {
        var selected = new Dictionary<int, IReadOnlyCollection<string>>
        {
            [PlayerId] = null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateContext(selected: selected));
    }

    [Fact]
    public void Constructor_ExposesReadOnlyDrafts()
    {
        var cards = new List<Card>
        {
            CreateCard(1)
        };

        var context = CreateContext(
            drafts: new Dictionary<int, IReadOnlyList<Card>>
            {
                [PlayerId] = cards
            });

        var exposedCards =
            Assert.IsAssignableFrom<IList<Card>>(
                context.DraftsByPlayer[PlayerId]);

        Assert.Throws<NotSupportedException>(
            () => exposedCards.Add(CreateCard(2)));
    }

    private static ScoringContext CreateContext(
        int roundNumber = 1,
        ScoringPhase phase = ScoringPhase.Round,
        IReadOnlyDictionary<int, IReadOnlyList<Card>>? drafts = null,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? visited = null,
        IReadOnlyDictionary<string, int>? regions = null,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? used = null,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>>? selected = null,
        IEnumerable<ScoreResult>? history = null)
    {
        return new ScoringContext(
            roundNumber,
            phase,
            drafts ?? new Dictionary<int, IReadOnlyList<Card>>(),
            visited ?? new Dictionary<int, IReadOnlyCollection<string>>(),
            regions ?? new Dictionary<string, int>(),
            used ?? new Dictionary<int, IReadOnlyCollection<string>>(),
            selected ?? new Dictionary<int, IReadOnlyCollection<string>>(),
            history ?? Array.Empty<ScoreResult>());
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
