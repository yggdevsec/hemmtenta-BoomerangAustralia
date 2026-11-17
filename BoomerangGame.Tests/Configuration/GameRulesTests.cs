
using BoomerangGame.Configuration;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Configuration;

public sealed class GameRulesTests
{
    [Fact]
    public void Constructor_ValidConfiguration_StoresProperties()
    {
        var rules = CreateRules();

        Assert.Equal(GameEdition.Australia, rules.Edition);
        Assert.Equal(2, rules.MinPlayers);
        Assert.Equal(4, rules.MaxPlayers);
        Assert.Equal(4, rules.RoundCount);
        Assert.Equal(7, rules.CardsPerPlayer);
        Assert.Equal(PassDirection.Left, rules.InitialPassDirection);
        Assert.False(rules.AlternatePassDirection);
        Assert.Single(rules.ScoringRules);
        Assert.Empty(rules.TieBreakCategories);
    }

    [Theory]
    [InlineData(GameEdition.Australia)]
    [InlineData(GameEdition.USA)]
    [InlineData(GameEdition.Europe)]
    public void Constructor_ValidEdition_IsAccepted(
        GameEdition edition)
    {
        var rules = CreateRules(edition: edition);

        Assert.Equal(edition, rules.Edition);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Constructor_InvalidEdition_Throws(int edition)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(edition: (GameEdition)edition));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void Constructor_MinPlayersBelowTwo_Throws(
        int minPlayers)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(minPlayers: minPlayers));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Constructor_MaxPlayersBelowMinPlayers_Throws(
        int maxPlayers)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(
                minPlayers: 3,
                maxPlayers: maxPlayers));
    }

    [Fact]
    public void Constructor_MinPlayersEqualsMaxPlayers_IsAccepted()
    {
        var rules = CreateRules(
            minPlayers: 3,
            maxPlayers: 3);

        Assert.Equal(3, rules.MinPlayers);
        Assert.Equal(3, rules.MaxPlayers);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_InvalidRoundCount_Throws(int roundCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(roundCount: roundCount));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void Constructor_CardsPerPlayerBelowTwo_Throws(
        int cardsPerPlayer)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(cardsPerPlayer: cardsPerPlayer));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Constructor_InvalidPassDirection_Throws(
        int direction)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRules(
                direction: (PassDirection)direction));
    }

    [Fact]
    public void Constructor_NullScoringRules_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameRules(
                GameEdition.Australia,
                2,
                4,
                4,
                7,
                PassDirection.Left,
                false,
                null!,
                Array.Empty<string>()));
    }

    [Fact]
    public void Constructor_EmptyScoringRules_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CreateRules(
                scoringRules: Array.Empty<IScoringRule>()));
    }

    [Fact]
    public void Constructor_NullScoringRuleItem_Throws()
    {
        var scoringRules = new IScoringRule[]
        {
            new ThrowCatchDifferenceRule(),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateRules(scoringRules: scoringRules));
    }

    [Fact]
    public void Constructor_NullTieBreakCategories_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameRules(
                GameEdition.Australia,
                2,
                4,
                4,
                7,
                PassDirection.Left,
                false,
                new IScoringRule[]
                {
                    new ThrowCatchDifferenceRule()
                },
                null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Constructor_InvalidTieBreakCategory_Throws(
        string? category)
    {
        Assert.Throws<ArgumentException>(
            () => CreateRules(
                tieBreakCategories: new[] { category! }));
    }

    [Fact]
    public void Constructor_DuplicateTieBreakCategories_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => CreateRules(
                tieBreakCategories: new[]
                {
                    "ThrowCatch",
                    "ThrowCatch"
                }));
    }

    [Fact]
    public void Constructor_TieBreakCategories_AreCaseSensitive()
    {
        var rules = CreateRules(
            tieBreakCategories: new[]
            {
                "ThrowCatch",
                "throwcatch"
            });

        Assert.Equal(2, rules.TieBreakCategories.Count);
    }

    [Fact]
    public void Constructor_CopiesScoringRules()
    {
        var originalRule = new ThrowCatchDifferenceRule();
        var replacementRule = new ThrowCatchDifferenceRule();

        var source = new List<IScoringRule>
        {
            originalRule
        };

        var rules = CreateRules(scoringRules: source);

        source[0] = replacementRule;
        source.Add(replacementRule);

        Assert.Single(rules.ScoringRules);
        Assert.Same(originalRule, rules.ScoringRules[0]);
    }

    [Fact]
    public void Constructor_ScoringRules_AreReadOnly()
    {
        var rules = CreateRules();

        var scoringRules =
            Assert.IsAssignableFrom<IList<IScoringRule>>(
                rules.ScoringRules);

        Assert.Throws<NotSupportedException>(
            () => scoringRules.Add(
                new ThrowCatchDifferenceRule()));
    }

    [Fact]
    public void Constructor_CopiesTieBreakCategories()
    {
        var categories = new List<string>
        {
            "ThrowCatch"
        };

        var rules = CreateRules(
            tieBreakCategories: categories);

        categories[0] = "Animals";
        categories.Add("Collections");

        Assert.Single(rules.TieBreakCategories);
        Assert.Equal(
            "ThrowCatch",
            rules.TieBreakCategories[0]);
    }

    [Fact]
    public void Constructor_TieBreakCategories_AreReadOnly()
    {
        var rules = CreateRules(
            tieBreakCategories: new[] { "ThrowCatch" });

        var categories =
            Assert.IsAssignableFrom<IList<string>>(
                rules.TieBreakCategories);

        Assert.Throws<NotSupportedException>(
            () => categories.Add("Animals"));
    }

    [Fact]
    public void Constructor_EmptyTieBreakCategories_AreAccepted()
    {
        var rules = CreateRules(
            tieBreakCategories: Array.Empty<string>());

        Assert.Empty(rules.TieBreakCategories);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ValidatePlayerCount_ValidCount_DoesNotThrow(
        int playerCount)
    {
        var rules = CreateRules();

        var exception = Record.Exception(
            () => rules.ValidatePlayerCount(playerCount));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    public void ValidatePlayerCount_InvalidCount_Throws(
        int playerCount)
    {
        var rules = CreateRules();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rules.ValidatePlayerCount(playerCount));
    }

    [Fact]
    public void ValidatePlayerCount_CustomPlayerLimits_AreEnforced()
    {
        var rules = CreateRules(
            minPlayers: 3,
            maxPlayers: 3);

        rules.ValidatePlayerCount(3);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rules.ValidatePlayerCount(2));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rules.ValidatePlayerCount(4));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void GetPassDirection_NoAlternation_LeftEveryRound(
        int roundNumber)
    {
        var rules = CreateRules(
            direction: PassDirection.Left,
            alternateDirection: false);

        Assert.Equal(
            PassDirection.Left,
            rules.GetPassDirection(roundNumber));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void GetPassDirection_NoAlternation_RightEveryRound(
        int roundNumber)
    {
        var rules = CreateRules(
            direction: PassDirection.Right,
            alternateDirection: false);

        Assert.Equal(
            PassDirection.Right,
            rules.GetPassDirection(roundNumber));
    }

    [Theory]
    [InlineData(1, PassDirection.Left)]
    [InlineData(2, PassDirection.Right)]
    [InlineData(3, PassDirection.Left)]
    [InlineData(4, PassDirection.Right)]
    public void GetPassDirection_AlternatingLeft_ChangesEveryRound(
        int roundNumber,
        PassDirection expected)
    {
        var rules = CreateRules(
            direction: PassDirection.Left,
            alternateDirection: true);

        Assert.Equal(
            expected,
            rules.GetPassDirection(roundNumber));
    }

    [Theory]
    [InlineData(1, PassDirection.Right)]
    [InlineData(2, PassDirection.Left)]
    [InlineData(3, PassDirection.Right)]
    [InlineData(4, PassDirection.Left)]
    public void GetPassDirection_AlternatingRight_ChangesEveryRound(
        int roundNumber,
        PassDirection expected)
    {
        var rules = CreateRules(
            direction: PassDirection.Right,
            alternateDirection: true);

        Assert.Equal(
            expected,
            rules.GetPassDirection(roundNumber));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void GetPassDirection_InvalidRoundNumber_Throws(
        int roundNumber)
    {
        var rules = CreateRules();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => rules.GetPassDirection(roundNumber));
    }

    private static GameRules CreateRules(
        GameEdition edition = GameEdition.Australia,
        int minPlayers = 2,
        int maxPlayers = 4,
        int roundCount = 4,
        int cardsPerPlayer = 7,
        PassDirection direction = PassDirection.Left,
        bool alternateDirection = false,
        IEnumerable<IScoringRule>? scoringRules = null,
        IEnumerable<string>? tieBreakCategories = null)
    {
        return new GameRules(
            edition,
            minPlayers,
            maxPlayers,
            roundCount,
            cardsPerPlayer,
            direction,
            alternateDirection,
            scoringRules ?? new IScoringRule[]
            {
                new ThrowCatchDifferenceRule()
            },
            tieBreakCategories ?? Array.Empty<string>());
    }
}
