
using BoomerangGame.Configuration;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Engine;

public sealed class GameEngineTests
{
    [Fact]
    public void Constructor_NullSetup_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameEngine(null!, CreatePlayers()));
    }

    [Fact]
    public void Constructor_NullRules_Throws()
    {
        var setup = new GameSetup(
            null!,
            CreateSetup().Deck);

        Assert.Throws<ArgumentNullException>(
            () => new GameEngine(setup, CreatePlayers()));
    }

    [Fact]
    public void Constructor_NullDeck_Throws()
    {
        var setup = new GameSetup(
            CreateSetup().Rules,
            null!);

        Assert.Throws<ArgumentNullException>(
            () => new GameEngine(setup, CreatePlayers()));
    }

    [Fact]
    public void Constructor_NullPlayers_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameEngine(CreateSetup(), null!));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Constructor_InvalidPlayerCount_Throws(int count)
    {
        var players = Enumerable.Range(1, count)
            .Select(id => new Player(id, $"Player {id}"));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new GameEngine(CreateSetup(), players));
    }

    [Fact]
    public void Constructor_InsufficientCards_Throws()
    {
        var setup = CreateSetup(cardCount: 13);

        Assert.Throws<ArgumentException>(
            () => new GameEngine(setup, CreatePlayers()));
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
            () => new GameEngine(CreateSetup(), players));
    }

    [Fact]
    public void Constructor_InitializesGameState()
    {
        var engine = CreateEngine();

        Assert.Equal(GamePhase.NotStarted, engine.State.Phase);
        Assert.Equal(0, engine.State.CurrentRound);
        Assert.Null(engine.FinalResult);
        Assert.False(engine.IsThrowSelection);
        Assert.False(engine.IsDraftComplete);
    }

    [Fact]
    public void StartGame_DealsSevenCardsToEachPlayer()
    {
        var engine = CreateEngine();

        engine.StartGame();

        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
        Assert.Equal(1, engine.State.CurrentRound);
        Assert.True(engine.IsThrowSelection);
        Assert.False(engine.IsDraftComplete);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Equal(7, player.Hand.Count);
            Assert.Empty(player.Draft);
        });

        var ids = engine.State.Players
            .SelectMany(player => player.Hand)
            .Select(card => card.Id)
            .ToArray();

        Assert.Equal(14, ids.Distinct().Count());
    }

    [Fact]
    public void StartGame_CannotStartTwice()
    {
        var engine = CreateEngine();

        engine.StartGame();

        Assert.Throws<InvalidOperationException>(
            () => engine.StartGame());
    }

    [Fact]
    public void SelectCard_BeforeStart_Throws()
    {
        var engine = CreateEngine();

        Assert.Throws<InvalidOperationException>(
            () => engine.SelectCard(1, 1));
    }

    [Fact]
    public void PassHands_BeforeStart_Throws()
    {
        var engine = CreateEngine();

        Assert.Throws<InvalidOperationException>(
            () => engine.PassHands());
    }

    [Fact]
    public void CompleteDraft_BeforeStart_Throws()
    {
        var engine = CreateEngine();

        Assert.Throws<InvalidOperationException>(
            () => engine.CompleteDraft());
    }

    [Fact]
    public void CompleteRound_BeforeStart_Throws()
    {
        var engine = CreateEngine();

        Assert.Throws<InvalidOperationException>(
            () => engine.CompleteRound());
    }

    [Fact]
    public void StartNextRound_BeforeStart_Throws()
    {
        var engine = CreateEngine();

        Assert.Throws<InvalidOperationException>(
            () => engine.StartNextRound());
    }

    [Fact]
    public void SelectCard_MovesSelectedCardToDraft()
    {
        var engine = CreateEngine();
        engine.StartGame();

        var player = engine.State.Players[0];
        var cardId = player.Hand[0].Id;

        engine.SelectCard(player.Id, cardId);

        Assert.Equal(6, player.Hand.Count);
        Assert.Single(player.Draft);
        Assert.Equal(cardId, player.Draft[0].Id);
    }

    [Fact]
    public void PassHands_ExchangesRemainingCards()
    {
        var engine = CreateEngine();
        engine.StartGame();

        var first = engine.State.Players[0];
        var second = engine.State.Players[1];

        var firstRemaining = first.Hand
            .Skip(1).Select(card => card.Id).ToArray();

        var secondRemaining = second.Hand
            .Skip(1).Select(card => card.Id).ToArray();

        engine.SelectCard(first.Id, first.Hand[0].Id);
        engine.SelectCard(second.Id, second.Hand[0].Id);

        engine.PassHands();

        Assert.Equal(
            secondRemaining,
            first.Hand.Select(card => card.Id));

        Assert.Equal(
            firstRemaining,
            second.Hand.Select(card => card.Id));

        Assert.False(engine.IsThrowSelection);
    }

    [Fact]
    public void PassHands_RequiresAllPlayersToSelect()
    {
        var engine = CreateEngine();
        engine.StartGame();

        var player = engine.State.Players[0];

        engine.SelectCard(player.Id, player.Hand[0].Id);

        Assert.Throws<InvalidOperationException>(
            () => engine.PassHands());
    }

    [Fact]
    public void CompleteDraft_RequiresAllPlayersToSelect()
    {
        var engine = CreateEngine();
        engine.StartGame();

        Assert.Throws<InvalidOperationException>(
            () => engine.CompleteDraft());
    }

    [Fact]
    public void CompleteDraft_AssignsFinalCatchCards()
    {
        var engine = CreateEngine();
        engine.StartGame();

        PlayDraft(engine);

        Assert.True(engine.IsDraftComplete);
        Assert.False(engine.IsThrowSelection);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Empty(player.Hand);
            Assert.Equal(7, player.Draft.Count);
        });
    }

    [Fact]
    public void CompleteRound_RequiresCompletedDraft()
    {
        var engine = CreateEngine();
        engine.StartGame();

        Assert.Throws<InvalidOperationException>(
            () => engine.CompleteRound());

        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
    }

    [Fact]
    public void CompleteRound_RecordsScoresAndVisitedSites()
    {
        var engine = CreateEngine();
        engine.StartGame();

        PlayDraft(engine);

        var result = engine.CompleteRound();

        Assert.Equal(ScoringPhase.Round, result.Phase);
        Assert.Equal(1, result.RoundNumber);
        Assert.Equal(GamePhase.Scoring, engine.State.Phase);
        Assert.Single(engine.State.ScoreHistory);
        Assert.Same(result, engine.State.ScoreHistory[0]);
        Assert.Null(engine.FinalResult);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Equal(7, player.VisitedSites.Count);
        });

        Assert.Equal(5, result.GetTotalScore(1));
        Assert.Equal(3, result.GetTotalScore(2));
    }

    [Fact]
    public void CompleteRound_UnknownActivityPlayer_Throws()
    {
        var engine = CreateEngine();
        engine.StartGame();
        PlayDraft(engine);

        var selected = new Dictionary<int, string?>
        {
            [999] = "Swimming"
        };

        Assert.Throws<ArgumentException>(
            () => engine.CompleteRound(selected));

        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
        Assert.Empty(engine.State.ScoreHistory);
    }

    [Fact]
    public void CompleteRound_EmptyActivityId_Throws()
    {
        var engine = CreateEngine();
        engine.StartGame();
        PlayDraft(engine);

        var selected = new Dictionary<int, string?>
        {
            [1] = " "
        };

        Assert.Throws<ArgumentException>(
            () => engine.CompleteRound(selected));
    }

    [Fact]
    public void CompleteRound_UnavailableActivity_Throws()
    {
        var engine = CreateEngine();
        engine.StartGame();
        PlayDraft(engine);

        var selected = new Dictionary<int, string?>
        {
            [1] = "Swimming"
        };

        Assert.Throws<ArgumentException>(
            () => engine.CompleteRound(selected));

        Assert.Empty(engine.State.ScoreHistory);
    }

    [Fact]
    public void CompleteRound_ValidActivity_RecordsPointsAndUsage()
    {
        var rules = new IScoringRule[]
        {
            new FixedScoreRule("Base", ScoringPhase.Round, 5, 3),
            new ActivityRule(
                new[] { "Swimming" },
                new Dictionary<int, int>
                {
                    [0] = 0,
                    [7] = 14
                })
        };

        var engine = CreateEngine(
            CreateSetup(
                cardCount: 14,
                includeSwimming: true,
                scoringRules: rules));

        engine.StartGame();
        PlayDraft(engine);

        var result = engine.CompleteRound(
            new Dictionary<int, string?>
            {
                [1] = "Swimming",
                [2] = null
            });

        Assert.Equal(
            14,
            result.CategoryScores[1]["Activities"]);

        Assert.Equal(
            0,
            result.CategoryScores[2]["Activities"]);

        Assert.Contains(
            "Swimming",
            engine.State.Players[0].UsedActivities);

        Assert.Empty(engine.State.Players[1].UsedActivities);
    }

    [Fact]
    public void CompleteRound_PreviouslyUsedActivity_Throws()
    {
        var engine = CreateEngine(
            CreateSetup(
                cardCount: 14,
                includeSwimming: true));

        engine.StartGame();
        PlayDraft(engine);

        var selected = new Dictionary<int, string?>
        {
            [1] = "Swimming"
        };

        engine.CompleteRound(selected);
        engine.StartNextRound();

        PlayDraft(engine);

        Assert.Throws<ArgumentException>(
            () => engine.CompleteRound(selected));

        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
        Assert.Single(engine.State.ScoreHistory);
    }

    [Fact]
    public void StartNextRound_BeforeScoring_Throws()
    {
        var engine = CreateEngine();
        engine.StartGame();

        Assert.Throws<InvalidOperationException>(
            () => engine.StartNextRound());
    }

    [Fact]
    public void StartNextRound_UsesRemainingCardsBeforeRecycling()
    {
        var engine = CreateEngine();
        engine.StartGame();

        var firstRoundCardIds = engine.State.Players
            .SelectMany(player => player.Hand)
            .Select(card => card.Id)
            .ToHashSet();

        PlayDraft(engine);
        engine.CompleteRound();
        engine.StartNextRound();

        var secondRoundCardIds = engine.State.Players
            .SelectMany(player => player.Hand)
            .Select(card => card.Id)
            .ToHashSet();

        Assert.Equal(2, engine.State.CurrentRound);
        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
        Assert.Equal(14, secondRoundCardIds.Count);
        Assert.False(firstRoundCardIds.Overlaps(secondRoundCardIds));
        Assert.Single(engine.State.ScoreHistory);
        Assert.False(engine.IsDraftComplete);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Empty(player.Draft);
            Assert.Equal(7, player.Hand.Count);
            Assert.Equal(7, player.VisitedSites.Count);
        });
    }

    [Fact]
    public void LastRound_CreatesFinalResultAndRanking()
    {
        var engine = CreateEngine(
            CreateSetup(roundCount: 1));

        engine.StartGame();
        PlayDraft(engine);

        var roundResult = engine.CompleteRound();

        Assert.Equal(ScoringPhase.Round, roundResult.Phase);
        Assert.Equal(GamePhase.Finished, engine.State.Phase);
        Assert.NotNull(engine.FinalResult);
        Assert.Equal(ScoringPhase.Final, engine.FinalResult.Phase);

        Assert.Equal(5, engine.FinalResult.GetTotalScore(1));
        Assert.Equal(3, engine.FinalResult.GetTotalScore(2));

        Assert.Equal(1, engine.FinalResult.Ranking[1]);
        Assert.Equal(2, engine.FinalResult.Ranking[2]);

        Assert.Equal(2, engine.State.ScoreHistory.Count);
        Assert.Same(
            engine.FinalResult,
            engine.State.ScoreHistory[^1]);
    }

    [Fact]
    public void LastRound_AccumulatesScoresAcrossRounds()
    {
        var engine = CreateEngine(
            CreateSetup(roundCount: 2));

        engine.StartGame();
        PlayDraft(engine);
        engine.CompleteRound();

        engine.StartNextRound();
        PlayDraft(engine);
        engine.CompleteRound();

        Assert.Equal(GamePhase.Finished, engine.State.Phase);
        Assert.NotNull(engine.FinalResult);

        Assert.Equal(10, engine.FinalResult.GetTotalScore(1));
        Assert.Equal(6, engine.FinalResult.GetTotalScore(2));

        Assert.Equal(3, engine.State.ScoreHistory.Count);
        Assert.Equal(
            2,
            engine.State.ScoreHistory.Count(
                result => result.Phase == ScoringPhase.Round));
    }

    [Fact]
    public void LastRound_EqualScores_ProducesSharedFirstPlace()
    {
        var rules = new IScoringRule[]
        {
            new FixedScoreRule(
                "Base",
                ScoringPhase.Round,
                5,
                5)
        };

        var engine = CreateEngine(
            CreateSetup(
                roundCount: 1,
                scoringRules: rules));

        engine.StartGame();
        PlayDraft(engine);
        engine.CompleteRound();

        Assert.NotNull(engine.FinalResult);
        Assert.Equal(1, engine.FinalResult.Ranking[1]);
        Assert.Equal(1, engine.FinalResult.Ranking[2]);
    }

    [Fact]
    public void LastRound_TieBreakCategory_DeterminesWinner()
    {
        var rules = new IScoringRule[]
        {
            new FixedScoreRule(
                "CategoryA",
                ScoringPhase.Round,
                5,
                3),

            new FixedScoreRule(
                "CategoryB",
                ScoringPhase.Round,
                1,
                3)
        };

        var engine = CreateEngine(
            CreateSetup(
                roundCount: 1,
                scoringRules: rules,
                tieBreakCategories: new[] { "CategoryA" }));

        engine.StartGame();
        PlayDraft(engine);
        engine.CompleteRound();

        Assert.NotNull(engine.FinalResult);

        Assert.Equal(6, engine.FinalResult.GetTotalScore(1));
        Assert.Equal(6, engine.FinalResult.GetTotalScore(2));

        Assert.Equal(1, engine.FinalResult.Ranking[1]);
        Assert.Equal(2, engine.FinalResult.Ranking[2]);
    }

    [Fact]
    public void GameFinished_RejectsFurtherRounds()
    {
        var engine = CreateEngine(
            CreateSetup(roundCount: 1));

        engine.StartGame();
        PlayDraft(engine);
        engine.CompleteRound();

        Assert.Throws<InvalidOperationException>(
            () => engine.StartNextRound());

        Assert.Throws<InvalidOperationException>(
            () => engine.CompleteRound());

        Assert.Throws<InvalidOperationException>(
            () => engine.PassHands());
    }

    [Fact]
    public void CompleteRound_RegistersCompletedRegion()
    {
        var engine = CreateEngine(
            CreateSetup(
                roundCount: 1,
                cardCount: 14,
                singleSiteRegion: true));

        engine.StartGame();
        PlayDraft(engine);

        var owner = engine.State.Players.Single(
            player => player.Draft.Any(card => card.Id == 1));

        engine.CompleteRound();

        Assert.True(
            engine.State.ClaimedRegions.TryGetValue(
                "Coast",
                out var claimingPlayerId));

        Assert.Equal(owner.Id, claimingPlayerId);
    }

    private static GameEngine CreateEngine(GameSetup? setup = null)
    {
        return new GameEngine(
            setup ?? CreateSetup(),
            CreatePlayers());
    }

    private static Player[] CreatePlayers()
    {
        return new[]
        {
            new Player(1, "Player 1"),
            new Player(2, "Player 2")
        };
    }

    private static GameSetup CreateSetup(
        int roundCount = 2,
        int cardCount = 28,
        bool includeSwimming = false,
        bool singleSiteRegion = false,
        IEnumerable<IScoringRule>? scoringRules = null,
        IEnumerable<string>? tieBreakCategories = null)
    {
        var rules = new GameRules(
            edition: GameEdition.Australia,
            minPlayers: 2,
            maxPlayers: 4,
            roundCount: roundCount,
            cardsPerPlayer: 7,
            initialPassDirection: PassDirection.Left,
            alternatePassDirection: true,
            scoringRules: scoringRules ?? new IScoringRule[]
            {
                new FixedScoreRule(
                    "Base",
                    ScoringPhase.Round,
                    5,
                    3)
            },
            tieBreakCategories:
                tieBreakCategories ?? Array.Empty<string>());

        var cards = Enumerable.Range(1, cardCount)
            .Select(id => new Card(
                id,
                $"Test Site {id}",
                1,
                $"Site{id}",
                singleSiteRegion && id == 1 ? "Coast" : null,
                includeSwimming
                    ? new[]
                    {
                        new CardFeature("Activity", "Swimming")
                    }
                    : Array.Empty<CardFeature>()))
            .ToArray();

        var deck = new Deck(cards, new Random(12345));

        return new GameSetup(rules, deck);
    }

    private static void PlayDraft(GameEngine engine)
    {
        for (var turn = 0; turn < 6; turn++)
        {
            foreach (var player in engine.State.Players)
            {
                engine.SelectCard(
                    player.Id,
                    player.Hand[0].Id);
            }

            if (turn < 5)
            {
                engine.PassHands();
            }
        }

        engine.CompleteDraft();
    }

    private sealed class FixedScoreRule : IScoringRule
    {
        private readonly int _firstPlayerPoints;
        private readonly int _secondPlayerPoints;

        public string Category { get; }
        public ScoringPhase Phase { get; }
        public bool IsBonus => false;

        public FixedScoreRule(
            string category,
            ScoringPhase phase,
            int firstPlayerPoints,
            int secondPlayerPoints)
        {
            Category = category;
            Phase = phase;
            _firstPlayerPoints = firstPlayerPoints;
            _secondPlayerPoints = secondPlayerPoints;
        }

        public IReadOnlyDictionary<int, int> CalculateScores(
            ScoringContext context)
        {
            return context.DraftsByPlayer.Keys.ToDictionary(
                playerId => playerId,
                playerId => playerId switch
                {
                    1 => _firstPlayerPoints,
                    2 => _secondPlayerPoints,
                    _ => 0
                });
        }
    }
}
