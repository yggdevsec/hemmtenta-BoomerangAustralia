
using static BoomerangAustralia;

namespace BoomerangGame.Models;

/// <summary>
/// Manages the cards available for dealing in a game.
/// </summary>
public sealed class Deck
{
    private readonly List<Card> _remainingCards;
    private readonly List<Card> _dealtCards = new();
    private readonly Random _random;

    public int TotalCount { get; }
    public int RemainingCount => _remainingCards.Count;
    public IReadOnlyList<Card> Cards { get; }

    public Deck(IEnumerable<Card> cards, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(cards);

        var cardList = cards.ToList();

        if (cardList.Count == 0)
        {
            throw new ArgumentException("Deck must contain at least one card.", nameof(cards));
        }

        if (cardList.Any(card => card is null))
        {
            throw new ArgumentException("Deck cannot contain null cards.", nameof(cards));
        }

        if (cardList.Select(card => card.Id).Distinct().Count() != cardList.Count)
        {
            throw new ArgumentException("Deck cannot contain duplicate card IDs.", nameof(cards));
        }

        _remainingCards = cardList;
        Cards = Array.AsReadOnly(cardList.ToArray());
        _random = random ?? Random.Shared;
        TotalCount = cardList.Count;
    }

    /// <summary>
    /// Shuffles the available cards. Call this before the first deal.
    /// </summary>
    public void Shuffle()
    {
        if (_dealtCards.Count > 0)
        {
            throw new InvalidOperationException("Cannot shuffle while cards are dealt. Reset the deck first.");
        }

        ShuffleCards(_remainingCards);
    }

    /// <summary>
    /// Deals cards from the top of the deck without replacing them.
    /// </summary>
    public IReadOnlyList<Card> Deal(int count)
    {
        if (count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "The number of cards must be positive.");
        }

        if (count > _remainingCards.Count)
        {
            throw new InvalidOperationException("Not enough cards remain in the deck.");
        }

        var cards = _remainingCards.GetRange(0, count);
        _remainingCards.RemoveRange(0, count);
        _dealtCards.AddRange(cards);

        return cards.AsReadOnly();
    }

    /// <summary>
    /// Prepares the next round by shuffling dealt cards and placing them
    /// below any cards that were not dealt in the previous round.
    /// </summary>
    public void Reset()
    {
        if (_dealtCards.Count == 0)
        {
            return;
        }

        ShuffleCards(_dealtCards);
        _remainingCards.AddRange(_dealtCards);
        _dealtCards.Clear();
    }

    private void ShuffleCards(List<Card> cards)
    {
        for (var i = cards.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (cards[i], cards[j]) = (cards[j], cards[i]);
        }
    }
}
