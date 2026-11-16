
using System.ComponentModel.Design;
using BoomerangGame.Models;

namespace BoomerangGame.Communication;

/// <summary>
/// Contains the information needed to request a card selection
/// from a human player or a bot.
/// </summary>
public sealed class CardSelectionRequest
{
    public int PlayerId { get; }
    public int RoundNumber { get; }
    public SelectionType SelectionType { get; }
    public IReadOnlyList<Card> AvailableCards { get; }

    public CardSelectionRequest(
        int playerId,
        int roundNumber,
        SelectionType selectionType,
        IEnumerable<Card> availableCards)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "Player ID cannot be negative.");
        }

        if (roundNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Round number must be positive.");
        }

        if (!Enum.IsDefined(selectionType))
        {
            throw new ArgumentOutOfRangeException(nameof(selectionType), "Invalid selection type.");
        }

        ArgumentNullException.ThrowIfNull(availableCards);

        var cards = availableCards.ToArray();

        if (cards.Length < 2)
        {
            throw new ArgumentException("At least two cards are required for a selection.", nameof(availableCards));
        }

        if (cards.Any(card => card is null))
        {
            throw new ArgumentException("Available cards cannot contain null values.", nameof(availableCards));
        }

        if (cards.Select(card => card.Id).Distinct().Count() != cards.Length)
        {
            throw new ArgumentException("Available cards cannot contain duplicate card IDs.", nameof(availableCards));
        }

        PlayerId = playerId;
        RoundNumber = roundNumber;
        SelectionType = selectionType;
        AvailableCards = Array.AsReadOnly(cards);
    }
}
