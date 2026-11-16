
using BoomerangGame.Configuration;
using BoomerangGame.Models;

namespace BoomerangGame.Engine;

/// <summary>
/// Manages card selections and passing during a drafting round.
/// </summary>
public sealed class DraftService
{
    private readonly Player[] _players;
    private readonly Dictionary<int, Player> _playersById;
    private readonly PassDirection _passDirection;
    private readonly HashSet<int> _selectedPlayerIds = new();

    private int _completedPasses;

    public bool IsThrowSelection => !IsComplete && _completedPasses == 0;
    public bool IsComplete { get; private set; }

    public DraftService(
        IEnumerable<Player> players,
        GameRules rules,
        int roundNumber)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(rules);

        _players = players.ToArray();

        if (_players.Any(player => player is null))
        {
            throw new ArgumentException("Players cannot contain null values.", nameof(players));
        }

        rules.ValidatePlayerCount(_players.Length);

        _playersById = new Dictionary<int, Player>();

        foreach (var player in _players)
        {
            if (!_playersById.TryAdd(player.Id, player))
            {
                throw new ArgumentException("Player IDs must be unique.", nameof(players));
            }

            if (player.Hand.Count != rules.CardsPerPlayer)
            {
                throw new ArgumentException($"Player {player.Id} must start with {rules.CardsPerPlayer} cards.", nameof(players));
            }

            if (player.Draft.Count != 0)
            {
                throw new ArgumentException($"Player {player.Id} must start with an empty draft.", nameof(players));
            }
        }

        var allCardIds = _players
            .SelectMany(player => player.Hand)
            .Select(card => card.Id)
            .ToArray();

        if (allCardIds.Distinct().Count() != allCardIds.Length)
        {
            throw new ArgumentException("A card cannot belong to multiple players.", nameof(players));
        }

        _passDirection = rules.GetPassDirection(roundNumber);
    }

    /// <summary>
    /// Selects one card from the player's current hand.
    /// </summary>
    public void SelectCard(int playerId, int cardId)
    {
        EnsureNotComplete();

        if (!_playersById.TryGetValue(playerId, out var player))
        {
            throw new ArgumentException($"Unknown player ID: {playerId}.", nameof(playerId));
        }

        if (_selectedPlayerIds.Contains(playerId))
        {
            throw new InvalidOperationException($"Player {playerId} has already selected a card this turn.");
        }

        if (player.Hand.Count <= 1)
        {
            throw new InvalidOperationException("The final card must be assigned as Catch.");
        }

        player.DraftCard(cardId);
        _selectedPlayerIds.Add(playerId);
    }

    /// <summary>
    /// Passes remaining hands after all players have selected a card.
    /// </summary>
    public void PassHands()
    {
        EnsureNotComplete();
        EnsureAllPlayersSelected();

        var remainingCount = GetRemainingHandCount();

        if (remainingCount <= 1)
        {
            throw new InvalidOperationException("Use CompleteRound to assign the final Catch cards.");
        }

        var hands = _players
            .Select(player => player.Hand.ToArray())
            .ToArray();

        for (var sourceIndex = 0; sourceIndex < _players.Length; sourceIndex++)
        {
            var destinationIndex = _passDirection == PassDirection.Left
                ? (sourceIndex + 1) % _players.Length
                : (sourceIndex - 1 + _players.Length) % _players.Length;

            _players[destinationIndex].SetHand(hands[sourceIndex]);
        }

        _selectedPlayerIds.Clear();
        _completedPasses++;
    }

    /// <summary>
    /// Passes the final card to the previous player and records it as Catch.
    /// </summary>
    public void CompleteRound()
    {
        EnsureNotComplete();
        EnsureAllPlayersSelected();

        if (GetRemainingHandCount() != 1)
        {
            throw new InvalidOperationException("Each player must have exactly one card remaining.");
        }

        var finalCards = _players
            .Select(player => player.Hand[0])
            .ToArray();

        for (var sourceIndex = 0; sourceIndex < _players.Length; sourceIndex++)
        {
            var destinationIndex = (sourceIndex - 1 + _players.Length) % _players.Length;
            var catchCard = finalCards[sourceIndex];

            _players[destinationIndex].SetHand(new[] { catchCard });
            _players[destinationIndex].DraftCard(catchCard.Id);
        }

        _selectedPlayerIds.Clear();
        IsComplete = true;
    }

    private void EnsureNotComplete()
    {
        if (IsComplete)
        {
            throw new InvalidOperationException("The drafting round is already complete.");
        }
    }

    private void EnsureAllPlayersSelected()
    {
        if (_selectedPlayerIds.Count != _players.Length)
        {
            throw new InvalidOperationException("All players must select a card before passing.");
        }
    }

    private int GetRemainingHandCount()
    {
        var count = _players[0].Hand.Count;

        if (_players.Any(player => player.Hand.Count != count))
        {
            throw new InvalidOperationException("Players must have the same number of cards remaining.");
        }

        return count;
    }
}
