
using BoomerangGame.Configuration;
using BoomerangGame.Models;
using BoomerangGame.Scoring;

namespace BoomerangGame.Engine;

/// <summary>
/// Coordinates game rounds, drafting, scoring and game completion.
/// </summary>
public sealed class GameEngine
{
    private readonly GameSetup _setup;
    private readonly ScoringEngine _scoringEngine;
    private readonly IReadOnlyDictionary<string, IReadOnlyCollection<string>> _sitesByRegion;

    private DraftService? _draftService;

    public GameState State { get; }
    public ScoreResult? FinalResult { get; private set; }

    public bool IsThrowSelection => _draftService?.IsThrowSelection ?? false;

    public bool IsDraftComplete => _draftService?.IsComplete ?? false;

    public GameEngine(GameSetup setup, IEnumerable<Player> players)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(setup.Rules);
        ArgumentNullException.ThrowIfNull(setup.Deck);
        ArgumentNullException.ThrowIfNull(players);

        var playerList = players.ToArray();

        setup.Rules.ValidatePlayerCount(playerList.Length);

        if (setup.Deck.TotalCount < playerList.Length * setup.Rules.CardsPerPlayer)
        {
            throw new ArgumentException("The deck does not contain enough cards for all players.", nameof(setup));
        }

        _setup = setup;
        _scoringEngine = new ScoringEngine(setup.Rules.ScoringRules);

        _sitesByRegion = setup.Deck.Cards
            .Where(card => !string.IsNullOrWhiteSpace(card.RegionId))
            .GroupBy(card => card.RegionId!, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<string>)group
                    .Select(card => card.SiteId)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray(),
                StringComparer.Ordinal);

        State = new GameState(playerList);
    }

    /// <summary>
    /// Starts a new game and deals the first round.
    /// </summary>
    public void StartGame()
    {
        if (State.Phase != GamePhase.NotStarted)
        {
            throw new InvalidOperationException("The game has already started.");
        }

        _setup.Deck.Shuffle();
        State.StartNextRound();
        DealCards();
    }

    /// <summary>
    /// Selects a card for the specified player.
    /// </summary>
    public void SelectCard(int playerId, int cardId)
    {
        EnsureDrafting();
        _draftService!.SelectCard(playerId, cardId);
    }

    /// <summary>
    /// Passes hands after all players have selected a card.
    /// </summary>
    public void PassHands()
    {
        EnsureDrafting();
        _draftService!.PassHands();
    }

    /// <summary>
    /// Completes drafting, scores the round and updates game progress.
    /// </summary>
    public ScoreResult CompleteRound(
        IReadOnlyDictionary<int, string?>? selectedActivities = null)
    {
        EnsureDrafting();

        if (!IsDraftComplete)
        {
            throw new InvalidOperationException("Drafting must be completed before scoring.");
        }

        ValidateActivitySelections(selectedActivities);

        var context = CreateScoringContext(
            ScoringPhase.Round,
            selectedActivities);

        var roundResult = _scoringEngine.CalculateScores(context);

        State.BeginScoring();

        foreach (var player in State.Players)
        {
            foreach (var card in player.Draft)
            {
                player.MarkSiteVisited(card.SiteId);
            }

            if (selectedActivities is not null &&
                selectedActivities.TryGetValue(player.Id, out var activityId) &&
                activityId is not null)
            {
                player.MarkActivityUsed(activityId);
            }
        }

        RegisterCompletedRegions();
        State.RecordScoreResult(roundResult);

        if (State.CurrentRound == _setup.Rules.RoundCount)
        {
            FinishGame();
        }

        return roundResult;
    }

    /// <summary>
    /// Prepares the deck and players for the next round.
    /// </summary>
    public void StartNextRound()
    {
        if (State.Phase != GamePhase.Scoring)
        {
            throw new InvalidOperationException("The previous round must be scored first.");
        }

        if (State.CurrentRound >= _setup.Rules.RoundCount)
        {
            throw new InvalidOperationException("All game rounds have been completed.");
        }

        _setup.Deck.Reset();
        State.StartNextRound();
        DealCards();
    }

    private void DealCards()
    {
        foreach (var player in State.Players)
        {
            player.SetHand(_setup.Deck.Deal(_setup.Rules.CardsPerPlayer));
        }

        _draftService = new DraftService(
            State.Players,
            _setup.Rules,
            State.CurrentRound);
    }

    private ScoringContext CreateScoringContext(
        ScoringPhase phase,
        IReadOnlyDictionary<int, string?>? selectedActivities = null)
    {
        var drafts = State.Players.ToDictionary(
            player => player.Id,
            player => (IReadOnlyList<Card>)player.Draft);

        var visitedSites = State.Players.ToDictionary(
            player => player.Id,
            player => (IReadOnlyCollection<string>)player.VisitedSites.ToArray());

        var usedActivities = State.Players.ToDictionary(
            player => player.Id,
            player => player.UsedActivities);

        var selected = State.Players.ToDictionary(
            player => player.Id,
            player => (IReadOnlyCollection<string>)(
                selectedActivities is not null &&
                selectedActivities.TryGetValue(player.Id, out var activityId) &&
                activityId is not null
                    ? new[] { activityId }
                    : Array.Empty<string>()));

        return new ScoringContext(
            State.CurrentRound,
            phase,
            drafts,
            visitedSites,
            State.ClaimedRegions,
            usedActivities,
            selected,
            State.ScoreHistory);
    }

    private void RegisterCompletedRegions()
    {
        foreach (var (regionId, requiredSites) in _sitesByRegion)
        {
            if (State.ClaimedRegions.ContainsKey(regionId))
            {
                continue;
            }

            foreach (var player in State.Players)
            {
                if (requiredSites.All(player.VisitedSites.Contains))
                {
                    State.TryClaimRegion(regionId, player.Id);
                    break;
                }
            }
        }
    }

    private void ValidateActivitySelections(
        IReadOnlyDictionary<int, string?>? selectedActivities)
    {
        if (selectedActivities is null)
        {
            return;
        }

        var playerIds = State.Players
            .Select(player => player.Id)
            .ToHashSet();

        foreach (var (playerId, activityId) in selectedActivities)
        {
            if (!playerIds.Contains(playerId))
            {
                throw new ArgumentException($"Unknown player ID: {playerId}.", nameof(selectedActivities));
            }

            if (activityId is not null && string.IsNullOrWhiteSpace(activityId))
            {
                throw new ArgumentException("Activity ID cannot be empty.", nameof(selectedActivities));
            }

            if (activityId is null)
            {
                continue;
            }

            var player = State.Players.First(player => player.Id == playerId);

            if (player.UsedActivities.Contains(activityId, StringComparer.Ordinal))
            {
                throw new ArgumentException("The activity has already been used.", nameof(selectedActivities));
            }

            if (!player.Draft.Any(card => card.Features.Any(feature =>
                feature.Category == "Activity" &&
                feature.Value == activityId)))
            {
                throw new ArgumentException("The selected activity is not available.", nameof(selectedActivities));
            }
        }
    }

    private void FinishGame()
    {
        var context = CreateScoringContext(ScoringPhase.Final);
        var result = _scoringEngine.CalculateScores(context);

        FinalResult = AddRanking(result);

        State.RecordScoreResult(FinalResult);
        State.FinishGame();
    }

    private ScoreResult AddRanking(ScoreResult result)
    {
        var orderedPlayers = State.Players
            .Select(player => player.Id)
            .OrderByDescending(result.GetTotalScore);

        foreach (var category in _setup.Rules.TieBreakCategories)
        {
            orderedPlayers = orderedPlayers.ThenByDescending(
                playerId => GetCategoryScore(result, playerId, category));
        }

        var ranking = new Dictionary<int, int>();
        int? previousPlayerId = null;
        var position = 0;
        var currentRank = 0;

        foreach (var playerId in orderedPlayers)
        {
            position++;

            if (previousPlayerId is null ||
                result.GetTotalScore(playerId) != result.GetTotalScore(previousPlayerId.Value) ||
                _setup.Rules.TieBreakCategories.Any(category =>
                    GetCategoryScore(result, playerId, category) !=
                    GetCategoryScore(result, previousPlayerId.Value, category)))
            {
                currentRank = position;
            }

            ranking.Add(playerId, currentRank);
            previousPlayerId = playerId;
        }

        return new ScoreResult(
            result.RoundNumber,
            result.Phase,
            result.CategoryScores,
            result.AwardedBonuses,
            ranking);
    }

    private static int GetCategoryScore(
        ScoreResult result,
        int playerId,
        string category)
    {
        return result.CategoryScores[playerId].TryGetValue(category, out var points)
            ? points
            : 0;
    }

    private void EnsureDrafting()
    {
        if (State.Phase != GamePhase.Drafting || _draftService is null)
        {
            throw new InvalidOperationException("The game is not in the drafting phase.");
        }
    }

    /// <summary>
    /// Assigns the final Catch cards and completes drafting.
    /// </summary>
    public void CompleteDraft()
    {
        EnsureDrafting();
        _draftService!.CompleteRound();
    }
}
