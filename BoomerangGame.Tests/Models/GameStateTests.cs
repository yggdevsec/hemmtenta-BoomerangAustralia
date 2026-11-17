
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Models;

public sealed class GameStateTests
{
    [Fact]
    public void Constructor_InitializesGameState()
    {
        var state = CreateGameState();

        Assert.Equal(0, state.CurrentRound);
        Assert.Equal(GamePhase.NotStarted, state.Phase);
        Assert.Equal(2, state.Players.Count);
        Assert.Empty(state.ClaimedRegions);
        Assert.Empty(state.ScoreHistory);
    }

    [Fact]
    public void Constructor_NullPlayers_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameState(null!));
    }

    [Fact]
    public void Constructor_EmptyPlayers_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => new GameState(Array.Empty<Player>()));
    }

    [Fact]
    public void Constructor_NullPlayerItem_Throws()
    {
        var players = new Player[]
        {
            new Player(1, "Player 1"),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => new GameState(players));
    }

    [Fact]
    public void Constructor_DuplicatePlayerIds_Throws()
    {
        var players = new[]
        {
            new Player(1, "Player 1"),
            new Player(1, "Player 2")
        };

        Assert.Throws<ArgumentException>(
            () => new GameState(players));
    }

    [Fact]
    public void Constructor_CopiesPlayerCollection()
    {
        var players = CreatePlayers().ToList();

        var state = new GameState(players);

        players.Clear();

        Assert.Equal(2, state.Players.Count);
    }

    [Fact]
    public void Players_CannotBeModifiedExternally()
    {
        var state = CreateGameState();

        var players =
            Assert.IsAssignableFrom<IList<Player>>(
                state.Players);

        Assert.Throws<NotSupportedException>(
            () => players.Add(new Player(3, "Player 3")));
    }

    [Fact]
    public void StartNextRound_StartsFirstRound()
    {
        var state = CreateGameState();

        state.StartNextRound();

        Assert.Equal(1, state.CurrentRound);
        Assert.Equal(GamePhase.Drafting, state.Phase);
    }

    [Fact]
    public void StartNextRound_ClearsRoundSpecificCards()
    {
        var state = CreateGameState();
        var player = state.Players[0];

        player.SetHand(CreateCards(3));
        player.DraftCard(1);

        state.StartNextRound();

        Assert.Empty(player.Hand);
        Assert.Empty(player.Draft);
    }

    [Fact]
    public void StartNextRound_PreservesPlayerProgress()
    {
        var state = CreateGameState();
        var player = state.Players[0];

        player.MarkSiteVisited("A");
        player.MarkActivityUsed("Swimming");

        state.StartNextRound();

        Assert.Contains("A", player.VisitedSites);
        Assert.Contains("Swimming", player.UsedActivities);
    }

    [Fact]
    public void StartNextRound_AfterScoring_IncrementsRound()
    {
        var state = CreateGameState();

        state.StartNextRound();
        state.BeginScoring();
        state.StartNextRound();

        Assert.Equal(2, state.CurrentRound);
        Assert.Equal(GamePhase.Drafting, state.Phase);
    }

    [Fact]
    public void StartNextRound_DuringDrafting_Throws()
    {
        var state = CreateGameState();

        state.StartNextRound();

        Assert.Throws<InvalidOperationException>(
            () => state.StartNextRound());

        Assert.Equal(1, state.CurrentRound);
    }

    [Fact]
    public void StartNextRound_AfterFinished_Throws()
    {
        var state = CreateScoringState();

        state.FinishGame();

        Assert.Throws<InvalidOperationException>(
            () => state.StartNextRound());
    }

    [Fact]
    public void BeginScoring_DuringDrafting_ChangesPhase()
    {
        var state = CreateGameState();

        state.StartNextRound();
        state.BeginScoring();

        Assert.Equal(GamePhase.Scoring, state.Phase);
        Assert.Equal(1, state.CurrentRound);
    }

    [Fact]
    public void BeginScoring_BeforeGameStarts_Throws()
    {
        var state = CreateGameState();

        Assert.Throws<InvalidOperationException>(
            () => state.BeginScoring());
    }

    [Fact]
    public void BeginScoring_AlreadyScoring_Throws()
    {
        var state = CreateScoringState();

        Assert.Throws<InvalidOperationException>(
            () => state.BeginScoring());
    }

    [Fact]
    public void TryClaimRegion_FirstClaim_ReturnsTrue()
    {
        var state = CreateScoringState();

        var claimed = state.TryClaimRegion(
            "Western Australia",
            1);

        Assert.True(claimed);
        Assert.Equal(
            1,
            state.ClaimedRegions["Western Australia"]);
    }

    [Fact]
    public void TryClaimRegion_AlreadyClaimed_ReturnsFalse()
    {
        var state = CreateScoringState();

        state.TryClaimRegion("Western Australia", 1);

        var claimed = state.TryClaimRegion(
            "Western Australia",
            2);

        Assert.False(claimed);
        Assert.Equal(
            1,
            state.ClaimedRegions["Western Australia"]);
    }

    [Fact]
    public void TryClaimRegion_DifferentRegions_CanBeClaimed()
    {
        var state = CreateScoringState();

        var first = state.TryClaimRegion(
            "Western Australia", 1);

        var second = state.TryClaimRegion(
            "Queensland", 2);

        Assert.True(first);
        Assert.True(second);
        Assert.Equal(2, state.ClaimedRegions.Count);
    }

    [Fact]
    public void TryClaimRegion_UnknownPlayer_Throws()
    {
        var state = CreateScoringState();

        Assert.Throws<ArgumentException>(
            () => state.TryClaimRegion(
                "Western Australia", 999));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void TryClaimRegion_InvalidRegion_Throws(
        string? regionId)
    {
        var state = CreateScoringState();

        Assert.ThrowsAny<ArgumentException>(
            () => state.TryClaimRegion(regionId!, 1));
    }

    [Fact]
    public void TryClaimRegion_OutsideScoringPhase_Throws()
    {
        var state = CreateGameState();

        state.StartNextRound();

        Assert.Throws<InvalidOperationException>(
            () => state.TryClaimRegion(
                "Western Australia", 1));
    }

    [Fact]
    public void ClaimedRegions_CannotBeModifiedExternally()
    {
        var state = CreateScoringState();

        state.TryClaimRegion("Western Australia", 1);

        var regions =
            Assert.IsAssignableFrom<IDictionary<string, int>>(
                state.ClaimedRegions);

        Assert.Throws<NotSupportedException>(
            () => regions["Western Australia"] = 2);
    }

    [Fact]
    public void RecordScoreResult_StoresResult()
    {
        var state = CreateScoringState();
        var result = CreateScoreResult();

        state.RecordScoreResult(result);

        Assert.Single(state.ScoreHistory);
        Assert.Same(result, state.ScoreHistory[0]);
    }

    [Fact]
    public void RecordScoreResult_MultipleRounds_PreservesHistory()
    {
        var state = CreateScoringState();

        var first = CreateScoreResult(1);

        state.RecordScoreResult(first);

        state.StartNextRound();
        state.BeginScoring();

        var second = CreateScoreResult(2);

        state.RecordScoreResult(second);

        Assert.Equal(2, state.ScoreHistory.Count);
        Assert.Same(first, state.ScoreHistory[0]);
        Assert.Same(second, state.ScoreHistory[1]);
    }

    [Fact]
    public void RecordScoreResult_NullResult_Throws()
    {
        var state = CreateScoringState();

        Assert.Throws<ArgumentNullException>(
            () => state.RecordScoreResult(null!));
    }

    [Fact]
    public void RecordScoreResult_OutsideScoringPhase_Throws()
    {
        var state = CreateGameState();

        state.StartNextRound();

        Assert.Throws<InvalidOperationException>(
            () => state.RecordScoreResult(
                CreateScoreResult()));
    }

    [Fact]
    public void ScoreHistory_CannotBeModifiedExternally()
    {
        var state = CreateScoringState();

        state.RecordScoreResult(CreateScoreResult());

        var history =
            Assert.IsAssignableFrom<IList<ScoreResult>>(
                state.ScoreHistory);

        Assert.Throws<NotSupportedException>(
            () => history.Clear());
    }

    [Fact]
    public void FinishGame_DuringScoring_ChangesPhase()
    {
        var state = CreateScoringState();

        state.FinishGame();

        Assert.Equal(GamePhase.Finished, state.Phase);
    }

    [Fact]
    public void FinishGame_BeforeScoring_Throws()
    {
        var state = CreateGameState();

        state.StartNextRound();

        Assert.Throws<InvalidOperationException>(
            () => state.FinishGame());
    }

    [Fact]
    public void FinishGame_AlreadyFinished_Throws()
    {
        var state = CreateScoringState();

        state.FinishGame();

        Assert.Throws<InvalidOperationException>(
            () => state.FinishGame());
    }

    [Fact]
    public void RecordScoreResult_AfterFinished_Throws()
    {
        var state = CreateScoringState();

        state.FinishGame();

        Assert.Throws<InvalidOperationException>(
            () => state.RecordScoreResult(
                CreateScoreResult()));
    }

    private static GameState CreateGameState()
    {
        return new GameState(CreatePlayers());
    }

    private static GameState CreateScoringState()
    {
        var state = CreateGameState();

        state.StartNextRound();
        state.BeginScoring();

        return state;
    }

    private static IReadOnlyList<Player> CreatePlayers()
    {
        return new[]
        {
            new Player(1, "Player 1"),
            new Player(2, "Player 2")
        };
    }

    private static IReadOnlyList<Card> CreateCards(int count)
    {
        return Enumerable.Range(1, count)
            .Select(id => new Card(
                id,
                $"Test Site {id}",
                1,
                $"Site{id}",
                "Western Australia",
                Array.Empty<CardFeature>()))
            .ToArray();
    }

    private static ScoreResult CreateScoreResult(
        int roundNumber = 1)
    {
        var scores =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = 12
                },
                [2] = new Dictionary<string, int>
                {
                    ["Collections"] = 8
                }
            };

        return new ScoreResult(
            roundNumber,
            ScoringPhase.Round,
            scores);
    }
}
