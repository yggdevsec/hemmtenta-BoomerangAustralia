
namespace BoomerangGame.Models;

/// <summary>
/// Represents a player and the cards and progress owned by that player.
/// Game rules and turn validation belong to the game engine and draft service.
/// </summary>
public sealed class Player
{
    private readonly List<Card> _hand = new();
    private readonly List<Card> _draft = new();
    private readonly HashSet<string> _visitedSites = new(StringComparer.Ordinal);
    private readonly HashSet<string> _usedActivities = new(StringComparer.Ordinal);

    public int Id { get; }
    public string Name { get; }
    public IReadOnlyList<Card> Hand { get; }
    public IReadOnlyList<Card> Draft { get; }
    public IReadOnlyCollection<string> VisitedSites => Array.AsReadOnly(_visitedSites.ToArray());
    public IReadOnlyCollection<string> UsedActivities => Array.AsReadOnly(_usedActivities.ToArray());

    public Player(int id, string name)
    {
        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Player ID cannot be negative.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = id;
        Name = name;
        Hand = _hand.AsReadOnly();
        Draft = _draft.AsReadOnly();
    }

    /// <summary>
    /// Replaces the hand after dealing or passing cards.
    /// </summary>
    public void SetHand(IEnumerable<Card> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        var newHand = cards.ToList();

        if (newHand.Any(card => card is null))
        {
            throw new ArgumentException("Hand cannot contain null cards.", nameof(cards));
        }

        if (newHand.Select(card => card.Id).Distinct().Count() != newHand.Count)
        {
            throw new ArgumentException("Hand cannot contain duplicate card IDs.", nameof(cards));
        }

        if (newHand.Any(card => _draft.Any(draftedCard => draftedCard.Id == card.Id)))
        {
            throw new ArgumentException("A drafted card cannot also be in the hand.", nameof(cards));
        }

        _hand.Clear();
        _hand.AddRange(newHand);
    }

    /// <summary>
    /// Moves a card from the current hand into the player's draft.
    /// </summary>
    public Card DraftCard(int cardId)
    {
        var index = _hand.FindIndex(card => card.Id == cardId);

        if (index < 0)
        {
            throw new InvalidOperationException("The selected card is not in the player's hand.");
        }

        var card = _hand[index];
        _hand.RemoveAt(index);
        _draft.Add(card);

        return card;
    }

    public bool MarkSiteVisited(string siteId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(siteId);
        return _visitedSites.Add(siteId);
    }

    public bool MarkActivityUsed(string activityId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activityId);
        return _usedActivities.Add(activityId);
    }

    /// <summary>
    /// Clears round-specific cards while preserving progress across rounds.
    /// </summary>
    public void StartNewRound()
    {
        _hand.Clear();
        _draft.Clear();
    }
}
