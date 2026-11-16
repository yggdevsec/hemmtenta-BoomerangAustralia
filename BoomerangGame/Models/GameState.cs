using System.Collections.ObjectModel;
using BoomerangGame.Scoring;

namespace BoomerangGame.Models;

/// <summary>
/// Tracks the current game state without handling drafting or scoring rules.
/// </summary>
public sealed class GameState
{
    private readonly List<Player> _players;
    private readonly Dictionary<string, int> _claimedRegions = new(StringComparer.Ordinal);
    private readonly List<ScoreResult> _scoreHistory = new();

    public int CurrentRound { get; private set; }
    public GamePhase Phase { get; private set; } = GamePhase.NotStarted;
    public IReadOnlyList<Player> Players { get; }
    public IReadOnlyDictionary<string, int> ClaimedRegions { get; }
    public IReadOnlyList<ScoreResult> ScoreHistory { get; }

    public GameState(IEnumerable<Player> players)
    {
        ArgumentNullException.ThrowIfNull(players);

        _players = players.ToList();

        if (_players.Count == 0)
        {
            throw new ArgumentException("A game must have at least one player.", nameof(players));
        }

        if (_players.Any(player => player is null))
        {
            throw new ArgumentException("Players cannot contain null values.", nameof(players));
        }

        if (_players.Select(player => player.Id).Distinct().Count() != _players.Count)
        {
            throw new ArgumentException("Player IDs must be unique.", nameof(players));
        }

        Players = _players.AsReadOnly();
        ClaimedRegions = new ReadOnlyDictionary<string, int>(_claimedRegions);
        ScoreHistory = _scoreHistory.AsReadOnly();
    }

    /// <summary>
    /// Starts the next round and clears each player's round-specific cards.
    /// </summary>
    public void StartNextRound()
    {
        if (Phase == GamePhase.Drafting || Phase == GamePhase.Finished)
        {
            throw new InvalidOperationException("Cannot start a new round in the current game phase.");
        }

        foreach (var player in _players)
        {
            player.StartNewRound();
        }

        CurrentRound++;
        Phase = GamePhase.Drafting;
    }

    /// <summary>
    /// Changes the game phase after all drafting decisions are complete.
    /// </summary>
    public void BeginScoring()
    {
        if (Phase != GamePhase.Drafting)
        {
            throw new InvalidOperationException("Scoring can only begin during the drafting phase.");
        }

        Phase = GamePhase.Scoring;
    }

    /// <summary>
    /// Records a region claim after the scoring engine has resolved the winner.
    /// Returns false when the region has already been claimed.
    /// </summary>
    public bool TryClaimRegion(string regionId, int playerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(regionId);

        if (Phase != GamePhase.Scoring)
        {
            throw new InvalidOperationException("Regions can only be claimed during scoring.");
        }

        if (!_players.Any(player => player.Id == playerId))
        {
            throw new ArgumentException("The player does not belong to this game.", nameof(playerId));
        }

        return _claimedRegions.TryAdd(regionId, playerId);
    }

    /// <summary>
    /// Saves a scoring result without recalculating or changing its scores.
    /// </summary>
    public void RecordScoreResult(ScoreResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (Phase != GamePhase.Scoring)
        {
            throw new InvalidOperationException("Score results can only be recorded during scoring.");
        }

        _scoreHistory.Add(result);
    }

    public void FinishGame()
    {
        if (Phase != GamePhase.Scoring)
        {
            throw new InvalidOperationException("The game can only finish after entering the scoring phase.");
        }

        Phase = GamePhase.Finished;
    }
}
