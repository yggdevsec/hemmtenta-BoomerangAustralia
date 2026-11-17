
using BoomerangGame.Configuration;
using BoomerangGame.Editions;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Integration;

public sealed class GameIntegrationTests
{
    private const int RoundCount = 4;
    private const int CardsPerPlayer = 7;
    private const int DeckSize = 28;
    private const int RandomSeed = 12345;

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void StartGame_DealsCorrectNumberOfCards(
        int playerCount)
    {
        var (engine, setup) = CreateGame(playerCount);

        engine.StartGame();

        Assert.Equal(GamePhase.Drafting, engine.State.Phase);
        Assert.Equal(1, engine.State.CurrentRound);
        Assert.True(engine.IsThrowSelection);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Equal(CardsPerPlayer, player.Hand.Count);
            Assert.Empty(player.Draft);
        });

        Assert.Equal(
            DeckSize - playerCount * CardsPerPlayer,
            setup.Deck.RemainingCount);

        var dealtCardIds = engine.State.Players
            .SelectMany(player => player.Hand)
            .Select(card => card.Id)
            .ToArray();

        Assert.Equal(
            dealtCardIds.Length,
            dealtCardIds.Distinct().Count());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void CompleteGame_FinishesAllFourRounds(
        int playerCount)
    {
        var (engine, _) = CreateGame(playerCount);

        engine.StartGame();

        for (var round = 1; round <= RoundCount; round++)
        {
            if (round > 1)
            {
                engine.StartNextRound();
            }

            Assert.Equal(round, engine.State.CurrentRound);
            Assert.Equal(GamePhase.Drafting, engine.State.Phase);
            Assert.True(engine.IsThrowSelection);

            PlayDraft(engine);

            Assert.True(engine.IsDraftComplete);

            var result = engine.CompleteRound();

            Assert.Equal(round, result.RoundNumber);
            Assert.Equal(ScoringPhase.Round, result.Phase);

            Assert.All(engine.State.Players, player =>
            {
                Assert.Empty(player.Hand);
                Assert.Equal(CardsPerPlayer, player.Draft.Count);
            });

            if (round < RoundCount)
            {
                Assert.Equal(
                    GamePhase.Scoring,
                    engine.State.Phase);
            }
        }

        Assert.Equal(GamePhase.Finished, engine.State.Phase);
        Assert.Equal(RoundCount, engine.State.CurrentRound);
        Assert.NotNull(engine.FinalResult);

        Assert.Equal(
            RoundCount + 1,
            engine.State.ScoreHistory.Count);

        Assert.Equal(
            ScoringPhase.Final,
            engine.FinalResult.Phase);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EachRound_PreservesUniqueCardIds(
        int playerCount)
    {
        var (engine, _) = CreateGame(playerCount);

        engine.StartGame();

        for (var round = 1; round <= RoundCount; round++)
        {
            if (round > 1)
            {
                engine.StartNextRound();
            }

            var initialCardIds = engine.State.Players
                .SelectMany(player => player.Hand)
                .Select(card => card.Id)
                .OrderBy(id => id)
                .ToArray();

            PlayDraft(engine);

            var draftedCardIds = engine.State.Players
                .SelectMany(player => player.Draft)
                .Select(card => card.Id)
                .OrderBy(id => id)
                .ToArray();

            Assert.Equal(
                playerCount * CardsPerPlayer,
                draftedCardIds.Length);

            Assert.Equal(
                draftedCardIds.Length,
                draftedCardIds.Distinct().Count());

            Assert.Equal(initialCardIds, draftedCardIds);

            engine.CompleteRound();
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FinalScore_EqualsSumOfRoundScores(
        int playerCount)
    {
        var (engine, _) = CreateGame(playerCount);

        PlayCompleteGame(engine);

        var finalResult = Assert.IsType<ScoreResult>(
            engine.FinalResult);

        var roundResults = engine.State.ScoreHistory
            .Where(result => result.Phase == ScoringPhase.Round)
            .ToArray();

        Assert.Equal(RoundCount, roundResults.Length);

        foreach (var player in engine.State.Players)
        {
            var expectedTotal = roundResults.Sum(
                result => result.GetTotalScore(player.Id));

            Assert.Equal(
                expectedTotal,
                finalResult.GetTotalScore(player.Id));

            Assert.True(
                finalResult.Ranking.ContainsKey(player.Id));

            Assert.InRange(
                finalResult.Ranking[player.Id],
                1,
                playerCount);
        }
    }

    [Fact]
    public void CompleteGame_WithoutActivitySelections_ScoresZeroActivities()
    {
        var (engine, _) = CreateGame(4);

        PlayCompleteGame(engine);

        var roundResults = engine.State.ScoreHistory
            .Where(result => result.Phase == ScoringPhase.Round);

        foreach (var result in roundResults)
        {
            foreach (var player in engine.State.Players)
            {
                Assert.Equal(
                    0,
                    result.CategoryScores[player.Id]["Activities"]);
            }
        }

        Assert.All(
            engine.State.Players,
            player => Assert.Empty(player.UsedActivities));
    }

    [Fact]
    public void CompleteGame_ValidActivitySelections_AreTracked()
    {
        var (engine, _) = CreateGame(4);

        engine.StartGame();

        var selectedActivityCount = 0;

        for (var round = 1; round <= RoundCount; round++)
        {
            if (round > 1)
            {
                engine.StartNextRound();
            }

            PlayDraft(engine);

            var selectedActivities = SelectAvailableActivities(engine);

            selectedActivityCount += selectedActivities.Values
                .Count(activity => activity is not null);

            var result = engine.CompleteRound(selectedActivities);

            Assert.Equal(ScoringPhase.Round, result.Phase);

            foreach (var player in engine.State.Players)
            {
                Assert.True(
                    result.CategoryScores[player.Id]
                        .ContainsKey("Activities"));

                if (selectedActivities[player.Id] is not null)
                {
                    Assert.Contains(
                        selectedActivities[player.Id]!,
                        player.UsedActivities);
                }
            }
        }

        Assert.True(selectedActivityCount > 0);

        Assert.All(engine.State.Players, player =>
        {
            Assert.Equal(
                player.UsedActivities.Count,
                player.UsedActivities
                    .Distinct(StringComparer.Ordinal)
                    .Count());

            Assert.InRange(
                player.UsedActivities.Count,
                0,
                4);
        });

        Assert.Equal(GamePhase.Finished, engine.State.Phase);
    }

    [Fact]
    public void CompleteGame_TracksVisitedSitesAndRegionClaims()
    {
        var (engine, setup) = CreateGame(4);

        PlayCompleteGame(engine);

        var knownSiteIds = setup.Deck.Cards
            .Select(card => card.SiteId)
            .ToHashSet(StringComparer.Ordinal);

        var knownRegionIds = setup.Deck.Cards
            .Select(card => card.RegionId!)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(DeckSize, knownSiteIds.Count);
        Assert.Equal(7, knownRegionIds.Count);

        foreach (var player in engine.State.Players)
        {
            Assert.InRange(
                player.VisitedSites.Count,
                CardsPerPlayer,
                DeckSize);

            Assert.All(player.VisitedSites, siteId =>
            {
                Assert.Contains(siteId, knownSiteIds);
            });
        }

        Assert.InRange(
            engine.State.ClaimedRegions.Count,
            0,
            knownRegionIds.Count);

        foreach (var claim in engine.State.ClaimedRegions)
        {
            Assert.Contains(claim.Key, knownRegionIds);

            Assert.Contains(
                engine.State.Players,
                player => player.Id == claim.Value);

            var requiredSites = setup.Deck.Cards
                .Where(card => card.RegionId == claim.Key)
                .Select(card => card.SiteId);

            var owner = engine.State.Players.Single(
                player => player.Id == claim.Value);

            Assert.All(requiredSites, siteId =>
            {
                Assert.Contains(siteId, owner.VisitedSites);
            });
        }
    }

    [Fact]
    public void CompleteGame_SameRandomSeed_ProducesSameResults()
    {
        var (firstEngine, _) = CreateGame(4, RandomSeed);
        var (secondEngine, _) = CreateGame(4, RandomSeed);

        firstEngine.StartGame();
        secondEngine.StartGame();

        for (var round = 1; round <= RoundCount; round++)
        {
            if (round > 1)
            {
                firstEngine.StartNextRound();
                secondEngine.StartNextRound();
            }

            PlayDraft(firstEngine);
            PlayDraft(secondEngine);

            foreach (var firstPlayer in firstEngine.State.Players)
            {
                var secondPlayer = secondEngine.State.Players
                    .Single(player => player.Id == firstPlayer.Id);

                Assert.Equal(
                    firstPlayer.Draft.Select(card => card.Id),
                    secondPlayer.Draft.Select(card => card.Id));
            }

            var firstActivities =
                SelectAvailableActivities(firstEngine);

            var secondActivities =
                SelectAvailableActivities(secondEngine);

            Assert.Equal(
                firstActivities.OrderBy(entry => entry.Key),
                secondActivities.OrderBy(entry => entry.Key));

            var firstResult =
                firstEngine.CompleteRound(firstActivities);

            var secondResult =
                secondEngine.CompleteRound(secondActivities);

            foreach (var player in firstEngine.State.Players)
            {
                Assert.Equal(
                    firstResult.GetTotalScore(player.Id),
                    secondResult.GetTotalScore(player.Id));
            }
        }

        Assert.NotNull(firstEngine.FinalResult);
        Assert.NotNull(secondEngine.FinalResult);

        foreach (var player in firstEngine.State.Players)
        {
            Assert.Equal(
                firstEngine.FinalResult.GetTotalScore(player.Id),
                secondEngine.FinalResult.GetTotalScore(player.Id));

            Assert.Equal(
                firstEngine.FinalResult.Ranking[player.Id],
                secondEngine.FinalResult.Ranking[player.Id]);
        }
    }

    private static void PlayCompleteGame(GameEngine engine)
    {
        engine.StartGame();

        for (var round = 1; round <= RoundCount; round++)
        {
            if (round > 1)
            {
                engine.StartNextRound();
            }

            PlayDraft(engine);
            engine.CompleteRound();
        }
    }

    private static void PlayDraft(GameEngine engine)
    {
        for (var selection = 0;
             selection < CardsPerPlayer - 1;
             selection++)
        {
            foreach (var player in engine.State.Players)
            {
                Assert.True(player.Hand.Count > 1);

                engine.SelectCard(
                    player.Id,
                    player.Hand[0].Id);
            }

            if (selection < CardsPerPlayer - 2)
            {
                engine.PassHands();
            }
        }

        engine.CompleteDraft();

        Assert.True(engine.IsDraftComplete);
    }

    private static Dictionary<int, string?> SelectAvailableActivities(
        GameEngine engine)
    {
        return engine.State.Players.ToDictionary(
            player => player.Id,
            player => player.Draft
                .SelectMany(card => card.Features)
                .Where(feature =>
                    feature.Category == "Activity" &&
                    !player.UsedActivities.Contains(
                        feature.Value,
                        StringComparer.Ordinal))
                .Select(feature => feature.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(activity => activity, StringComparer.Ordinal)
                .FirstOrDefault());
    }

    private static (GameEngine Engine, GameSetup Setup) CreateGame(
        int playerCount,
        int randomSeed = RandomSeed)
    {
        var provider = new AustraliaEditionProvider(
            FindCardFile(),
            new Random(randomSeed));

        var setup = provider.CreateGameSetup();

        var players = Enumerable.Range(1, playerCount)
            .Select(id => new Player(id, $"Player {id}"))
            .ToArray();

        var engine = new GameEngine(setup, players);

        return (engine, setup);
    }

    private static string FindCardFile()
    {
        var outputPath = Path.Combine(
            AppContext.BaseDirectory,
            "Data",
            "Cards",
            "australia.csv");

        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        DirectoryInfo? directory =
            new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var sourcePath = Path.Combine(
                directory.FullName,
                "BoomerangGame",
                "Data",
                "Cards",
                "australia.csv");

            if (File.Exists(sourcePath))
            {
                return sourcePath;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            "Could not locate the Australia card data file.");
    }
}
