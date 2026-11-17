using System;
using System.Collections.Generic;

using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Scoring;

public sealed class ScoreResultTests
{
    private const int PlayerId = 1;

    [Fact]
    public void GetTotalScore_AddsCategoryScoresAndBonuses()
    {
        var categories = new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [PlayerId] = new Dictionary<string, int>
            {
                ["ThrowCatch"] = 6,
                ["TouristSites"] = 4,
                ["Collections"] = 12
            }
        };

        var bonuses = new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [PlayerId] = new Dictionary<string, int>
            {
                ["RegionBonus"] = 3
            }
        };

        var result = new ScoreResult(
            1,
            ScoringPhase.Round,
            categories,
            bonuses);

        Assert.Equal(25, result.GetTotalScore(PlayerId));
    }

    [Fact]
    public void GetTotalScore_WithoutBonuses_ReturnsCategoryTotal()
    {
        var result = CreateResult(10);

        Assert.Equal(10, result.GetTotalScore(PlayerId));
    }

    [Fact]
    public void GetTotalScore_UnknownPlayer_ThrowsArgumentException()
    {
        var result = CreateResult(10);

        Assert.Throws<ArgumentException>(
            () => result.GetTotalScore(999));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Constructor_InvalidRoundNumber_Throws(int roundNumber)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ScoreResult(
                roundNumber,
                ScoringPhase.Round,
                CreateCategories(10)));
    }

    [Fact]
    public void Constructor_EmptyCategoryScores_ThrowsArgumentException()
    {
        var categories =
            new Dictionary<int, IReadOnlyDictionary<string, int>>();

        Assert.Throws<ArgumentException>(
            () => new ScoreResult(
                1,
                ScoringPhase.Round,
                categories));
    }

    [Fact]
    public void Constructor_BonusForUnknownPlayer_ThrowsArgumentException()
    {
        var bonuses = new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [2] = new Dictionary<string, int>
            {
                ["RegionBonus"] = 3
            }
        };

        Assert.Throws<ArgumentException>(
            () => new ScoreResult(
                1,
                ScoringPhase.Round,
                CreateCategories(10),
                bonuses));
    }

    [Fact]
    public void Constructor_InvalidRanking_ThrowsArgumentException()
    {
        var ranking = new Dictionary<int, int>
        {
            [PlayerId] = 0
        };

        Assert.Throws<ArgumentException>(
            () => new ScoreResult(
                1,
                ScoringPhase.Final,
                CreateCategories(10),
                ranking: ranking));
    }

    [Fact]
    public void Constructor_PreservesValidRanking()
    {
        var ranking = new Dictionary<int, int>
        {
            [PlayerId] = 1
        };

        var result = new ScoreResult(
            4,
            ScoringPhase.Final,
            CreateCategories(10),
            ranking: ranking);

        Assert.Equal(1, result.Ranking[PlayerId]);
        Assert.Equal(ScoringPhase.Final, result.Phase);
        Assert.Equal(4, result.RoundNumber);
    }

    [Fact]
    public void Constructor_CopiesCategoryScores()
    {
        var playerScores = new Dictionary<string, int>
        {
            ["Collections"] = 10
        };

        var categories = new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [PlayerId] = playerScores
        };

        var result = new ScoreResult(
            1,
            ScoringPhase.Round,
            categories);

        playerScores["Collections"] = 99;

        Assert.Equal(10, result.GetTotalScore(PlayerId));
    }

    [Fact]
    public void GetTotalScore_IntegerOverflow_Throws()
    {
        var categories = new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [PlayerId] = new Dictionary<string, int>
            {
                ["Collections"] = int.MaxValue,
                ["Animals"] = 1
            }
        };

        var result = new ScoreResult(
            1,
            ScoringPhase.Round,
            categories);

        Assert.Throws<OverflowException>(
            () => result.GetTotalScore(PlayerId));
    }

    private static ScoreResult CreateResult(int points)
    {
        return new ScoreResult(
            1,
            ScoringPhase.Round,
            CreateCategories(points));
    }

    private static IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>>
        CreateCategories(int points)
    {
        return new Dictionary<int, IReadOnlyDictionary<string, int>>
        {
            [PlayerId] = new Dictionary<string, int>
            {
                ["Collections"] = points
            }
        };
    }
}
