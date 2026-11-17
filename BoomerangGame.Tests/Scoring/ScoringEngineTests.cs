
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class ScoringEngineTests
{
    [Fact]
    public void Constructor_RejectsNullRules()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ScoringEngine(null!));
    }

    [Fact]
    public void Constructor_RejectsNullRuleInCollection()
    {
        IScoringRule[] rules = { null! };

        Assert.Throws<ArgumentException>(
            () => new ScoringEngine(rules));
    }

    [Fact]
    public void Constructor_RejectsEmptyCategory()
    {
        var rule = new TestScoringRule("");

        Assert.Throws<ArgumentException>(
            () => new ScoringEngine(new[] { rule }));
    }

    [Fact]
    public void Constructor_RejectsInvalidPhase()
    {
        var rule = new TestScoringRule(
            "Test",
            phase: (ScoringPhase)999);

        Assert.Throws<ArgumentException>(
            () => new ScoringEngine(new[] { rule }));
    }

    [Fact]
    public void Constructor_RejectsDuplicateScoringRules()
    {
        var rules = new IScoringRule[]
        {
            new TestScoringRule("Collections"),
            new TestScoringRule("Collections")
        };

        Assert.Throws<ArgumentException>(
            () => new ScoringEngine(rules));
    }

    [Fact]
    public void Constructor_AllowsSameCategoryForDifferentPhases()
    {
        var rules = new IScoringRule[]
        {
            new TestScoringRule("Test", ScoringPhase.Round),
            new TestScoringRule("Test", ScoringPhase.Final)
        };

        var exception = Record.Exception(
            () => new ScoringEngine(rules));

        Assert.Null(exception);
    }

    [Fact]
    public void Constructor_AllowsSameCategoryForBonusAndRegularScore()
    {
        var rules = new IScoringRule[]
        {
            new TestScoringRule("Test", isBonus: false),
            new TestScoringRule("Test", isBonus: true)
        };

        var exception = Record.Exception(
            () => new ScoringEngine(rules));

        Assert.Null(exception);
    }

    [Fact]
    public void CalculateScores_CombinesCategoryScoresAndBonuses()
    {
        var rules = new IScoringRule[]
        {
            new TestScoringRule(
                "Collections",
                scores: CreateScores(12, 8)),

            new TestScoringRule(
                "Animals",
                scores: CreateScores(6, 3)),

            new TestScoringRule(
                "RegionBonus",
                isBonus: true,
                scores: CreateScores(3, 0))
        };

        var engine = new ScoringEngine(rules);

        var result = engine.CalculateScores(CreateContext());

        Assert.Equal(12, result.CategoryScores[1]["Collections"]);
        Assert.Equal(6, result.CategoryScores[1]["Animals"]);
        Assert.Equal(3, result.AwardedBonuses[1]["RegionBonus"]);

        Assert.Equal(21, result.GetTotalScore(1));
        Assert.Equal(11, result.GetTotalScore(2));
    }

    [Fact]
    public void CalculateScores_ExecutesOnlyRulesForCurrentPhase()
    {
        var roundRule = new TestScoringRule(
            "RoundPoints",
            ScoringPhase.Round,
            scores: CreateScores(5, 2));

        var finalRule = new TestScoringRule(
            "FinalPoints",
            ScoringPhase.Final,
            scores: CreateScores(10, 10));

        var engine = new ScoringEngine(
            new IScoringRule[] { roundRule, finalRule });

        var result = engine.CalculateScores(CreateContext());

        Assert.Equal(1, roundRule.CallCount);
        Assert.Equal(0, finalRule.CallCount);

        Assert.Equal(5, result.GetTotalScore(1));
        Assert.False(result.CategoryScores[1].ContainsKey("FinalPoints"));
    }

    [Fact]
    public void CalculateScores_FinalPhase_AggregatesPreviousRounds()
    {
        var history = new[]
        {
            CreateRoundResult(1, 4, 2, 3),
            CreateRoundResult(2, 6, 1, 0)
        };

        var finalRule = new TestScoringRule(
            "FinalBonus",
            phase: ScoringPhase.Final,
            isBonus: true,
            scores: CreateScores(5, 0));

        var engine = new ScoringEngine(
            new IScoringRule[] { finalRule });

        var context = CreateContext(
            phase: ScoringPhase.Final,
            history: history);

        var result = engine.CalculateScores(context);

        Assert.Equal(10, result.CategoryScores[1]["Collections"]);
        Assert.Equal(3, result.AwardedBonuses[1]["RegionBonus"]);
        Assert.Equal(5, result.AwardedBonuses[1]["FinalBonus"]);

        Assert.Equal(18, result.GetTotalScore(1));
        Assert.Equal(3, result.GetTotalScore(2));
        Assert.Equal(ScoringPhase.Final, result.Phase);
    }

    [Fact]
    public void CalculateScores_FinalPhase_IgnoresFinalResultsInHistory()
    {
        var previousFinal = new ScoreResult(
            3,
            ScoringPhase.Final,
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = 100
                },
                [2] = new Dictionary<string, int>
                {
                    ["Collections"] = 100
                }
            });

        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        var context = CreateContext(
            phase: ScoringPhase.Final,
            history: new[] { previousFinal });

        var result = engine.CalculateScores(context);

        Assert.Equal(0, result.GetTotalScore(1));
        Assert.Equal(0, result.GetTotalScore(2));
    }

    [Fact]
    public void CalculateScores_NoRules_ReturnsZeroPoints()
    {
        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        var result = engine.CalculateScores(CreateContext());

        Assert.Equal(0, result.GetTotalScore(1));
        Assert.Equal(0, result.GetTotalScore(2));
    }

    [Fact]
    public void CalculateScores_RejectsNullContext()
    {
        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        Assert.Throws<ArgumentNullException>(
            () => engine.CalculateScores(null!));
    }

    [Fact]
    public void CalculateScores_RejectsEmptyPlayerCollection()
    {
        var context = CreateContext(
            drafts: new Dictionary<int, IReadOnlyList<Card>>());

        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        Assert.Throws<InvalidOperationException>(
            () => engine.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_RejectsUnknownPlayerFromRule()
    {
        var rule = new TestScoringRule(
            "Collections",
            scores: new Dictionary<int, int>
            {
                [999] = 10
            });

        var engine = new ScoringEngine(
            new[] { rule });

        Assert.Throws<InvalidOperationException>(
            () => engine.CalculateScores(CreateContext()));
    }

    [Fact]
    public void CalculateScores_RejectsNullRuleResult()
    {
        var rule = new TestScoringRule(
            "Collections",
            returnsNull: true);

        var engine = new ScoringEngine(
            new[] { rule });

        Assert.Throws<InvalidOperationException>(
            () => engine.CalculateScores(CreateContext()));
    }

    [Fact]
    public void CalculateScores_FinalPhase_RejectsUnknownHistoryPlayer()
    {
        var previousResult = new ScoreResult(
            1,
            ScoringPhase.Round,
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [999] = new Dictionary<string, int>
                {
                    ["Collections"] = 10
                }
            });

        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        var context = CreateContext(
            phase: ScoringPhase.Final,
            history: new[] { previousResult });

        Assert.Throws<InvalidOperationException>(
            () => engine.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_FinalPhase_RejectsNullHistoryResult()
    {
        var engine = new ScoringEngine(
            Array.Empty<IScoringRule>());

        var context = CreateContext(
            phase: ScoringPhase.Final,
            history: new ScoreResult[] { null! });

        Assert.Throws<InvalidOperationException>(
            () => engine.CalculateScores(context));
    }

    [Fact]
    public void CalculateScores_FinalPhase_ThrowsOnIntegerOverflow()
    {
        var previousResult = CreateRoundResult(
            1,
            int.MaxValue,
            0,
            0);

        var rule = new TestScoringRule(
            "Collections",
            phase: ScoringPhase.Final,
            scores: CreateScores(1, 0));

        var engine = new ScoringEngine(
            new[] { rule });

        var context = CreateContext(
            phase: ScoringPhase.Final,
            history: new[] { previousResult });

        Assert.Throws<OverflowException>(
            () => engine.CalculateScores(context));
    }

    private static ScoringContext CreateContext(
        ScoringPhase phase = ScoringPhase.Round,
        IEnumerable<ScoreResult>? history = null,
        IReadOnlyDictionary<int, IReadOnlyList<Card>>? drafts = null)
    {
        drafts ??= new Dictionary<int, IReadOnlyList<Card>>
        {
            [1] = Array.Empty<Card>(),
            [2] = Array.Empty<Card>()
        };

        return new ScoringContext(
            roundNumber: phase == ScoringPhase.Final ? 4 : 1,
            phase: phase,
            draftsByPlayer: drafts,
            visitedSitesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            claimedRegions:
                new Dictionary<string, int>(),
            usedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            selectedActivitiesByPlayer:
                new Dictionary<int, IReadOnlyCollection<string>>(),
            scoreHistory: history ?? Array.Empty<ScoreResult>());
    }

    private static IReadOnlyDictionary<int, int> CreateScores(
        int player1,
        int player2)
    {
        return new Dictionary<int, int>
        {
            [1] = player1,
            [2] = player2
        };
    }

    private static ScoreResult CreateRoundResult(
        int roundNumber,
        int player1Points,
        int player2Points,
        int player1Bonus)
    {
        var categories =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = player1Points
                },
                [2] = new Dictionary<string, int>
                {
                    ["Collections"] = player2Points
                }
            };

        var bonuses =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["RegionBonus"] = player1Bonus
                }
            };

        return new ScoreResult(
            roundNumber,
            ScoringPhase.Round,
            categories,
            bonuses);
    }

    private sealed class TestScoringRule : IScoringRule
    {
        private readonly IReadOnlyDictionary<int, int> _scores;
        private readonly bool _returnsNull;

        public string Category { get; }
        public ScoringPhase Phase { get; }
        public bool IsBonus { get; }
        public int CallCount { get; private set; }

        public TestScoringRule(
            string category,
            ScoringPhase phase = ScoringPhase.Round,
            bool isBonus = false,
            IReadOnlyDictionary<int, int>? scores = null,
            bool returnsNull = false)
        {
            Category = category;
            Phase = phase;
            IsBonus = isBonus;
            _scores = scores ?? CreateScores(0, 0);
            _returnsNull = returnsNull;
        }

        public IReadOnlyDictionary<int, int> CalculateScores(
            ScoringContext context)
        {
            CallCount++;

            if (_returnsNull)
            {
                return null!;
            }

            return _scores;
        }
    }
}
