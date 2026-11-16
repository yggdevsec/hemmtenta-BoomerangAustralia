
using System.Collections.ObjectModel;
using BoomerangGame.Models;
using BoomerangGame.Scoring;

namespace BoomerangGame.Communication;

/// <summary>
/// Contains the game information visible to a specific player.
/// </summary>
public sealed class PlayerUpdate
{
    public int PlayerId { get; }
    public int RoundNumber { get; }
    public GamePhase Phase { get; }

    public IReadOnlyList<Card> Hand { get; }
    public IReadOnlyList<Card> OwnDraft { get; }
    public IReadOnlyDictionary<int, IReadOnlyList<Card>> FaceUpCardsByPlayer { get; }

    public ScoreResult? LatestScore { get; }

    public PlayerUpdate(
        int playerId,
        int roundNumber,
        GamePhase phase,
        IEnumerable<Card> hand,
        IEnumerable<Card> ownDraft,
        IReadOnlyDictionary<int, IReadOnlyList<Card>> faceUpCardsByPlayer,
        ScoreResult? latestScore = null)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "Player ID cannot be negative.");
        }

        if (!Enum.IsDefined(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), "Invalid game phase.");
        }

        if (roundNumber < 0 || (roundNumber == 0 && phase != GamePhase.NotStarted))
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Invalid round number.");
        }

        ArgumentNullException.ThrowIfNull(hand);
        ArgumentNullException.ThrowIfNull(ownDraft);
        ArgumentNullException.ThrowIfNull(faceUpCardsByPlayer);

        PlayerId = playerId;
        RoundNumber = roundNumber;
        Phase = phase;

        Hand = CopyCards(hand);
        OwnDraft = CopyCards(ownDraft);

        var visibleCards = new Dictionary<int, IReadOnlyList<Card>>();

        foreach (var (visiblePlayerId, cards) in faceUpCardsByPlayer)
        {
            if (visiblePlayerId < 0)
            {
                throw new ArgumentException("Visible player IDs cannot be negative.", nameof(faceUpCardsByPlayer));
            }

            visibleCards.Add(visiblePlayerId, CopyCards(cards));
        }

        FaceUpCardsByPlayer = new ReadOnlyDictionary<int, IReadOnlyList<Card>>(visibleCards);
        LatestScore = latestScore;
    }

    private static IReadOnlyList<Card> CopyCards(IEnumerable<Card> cards)
    {
        ArgumentNullException.ThrowIfNull(cards);

        var cardArray = cards.ToArray();

        if (cardArray.Any(card => card is null))
        {
            throw new ArgumentException("Card collections cannot contain null values.", nameof(cards));
        }

        if (cardArray.Select(card => card.Id).Distinct().Count() != cardArray.Length)
        {
            throw new ArgumentException("Card collections cannot contain duplicate card IDs.", nameof(cards));
        }

        return Array.AsReadOnly(cardArray);
    }
}
