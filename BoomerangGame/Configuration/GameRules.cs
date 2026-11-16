
using BoomerangGame.Scoring;

namespace BoomerangGame.Configuration;

/// <summary>
/// Defines the rules and configuration for a game edition.
/// </summary>
public sealed class GameRules
{
    public GameEdition Edition { get; }
    public int MinPlayers { get; }
    public int MaxPlayers { get; }
    public int RoundCount { get; }
    public int CardsPerPlayer { get; }
    public PassDirection InitialPassDirection { get; }
    public bool AlternatePassDirection { get; }
    public IReadOnlyList<IScoringRule> ScoringRules { get; }
    public IReadOnlyList<string> TieBreakCategories { get; }

    public GameRules(
        GameEdition edition,
        int minPlayers,
        int maxPlayers,
        int roundCount,
        int cardsPerPlayer,
        PassDirection initialPassDirection,
        bool alternatePassDirection,
        IEnumerable<IScoringRule> scoringRules,
        IEnumerable<string> tieBreakCategories)
    {
        if (!Enum.IsDefined(edition))
        {
            throw new ArgumentOutOfRangeException(nameof(edition), "Invalid game edition.");
        }

        if (minPlayers < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(minPlayers), "At least two players are required.");
        }

        if (maxPlayers < minPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(maxPlayers), "Maximum players cannot be less than minimum players.");
        }

        if (roundCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundCount), "Round count must be positive.");
        }

        if (cardsPerPlayer < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(cardsPerPlayer), "At least two cards per player are required.");
        }

        if (!Enum.IsDefined(initialPassDirection))
        {
            throw new ArgumentOutOfRangeException(nameof(initialPassDirection), "Invalid pass direction.");
        }

        ArgumentNullException.ThrowIfNull(scoringRules);
        ArgumentNullException.ThrowIfNull(tieBreakCategories);

        var rules = scoringRules.ToArray();
        var categories = tieBreakCategories.ToArray();

        if (rules.Length == 0 || rules.Any(rule => rule is null))
        {
            throw new ArgumentException("At least one valid scoring rule is required.", nameof(scoringRules));
        }

        if (categories.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Tie-break categories cannot be empty.", nameof(tieBreakCategories));
        }

        if (categories.Distinct(StringComparer.Ordinal).Count() != categories.Length)
        {
            throw new ArgumentException("Tie-break categories must be unique.", nameof(tieBreakCategories));
        }

        Edition = edition;
        MinPlayers = minPlayers;
        MaxPlayers = maxPlayers;
        RoundCount = roundCount;
        CardsPerPlayer = cardsPerPlayer;
        InitialPassDirection = initialPassDirection;
        AlternatePassDirection = alternatePassDirection;
        ScoringRules = Array.AsReadOnly(rules);
        TieBreakCategories = Array.AsReadOnly(categories);
    }

    /// <summary>
    /// Validates the number of players for this edition.
    /// </summary>
    public void ValidatePlayerCount(int playerCount)
    {
        if (playerCount < MinPlayers || playerCount > MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCount), $"Player count must be between {MinPlayers} and {MaxPlayers}.");
        }
    }

    /// <summary>
    /// Returns the card passing direction for a given round.
    /// </summary>
    public PassDirection GetPassDirection(int roundNumber)
    {
        if (roundNumber < 1 || roundNumber > RoundCount)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Invalid round number.");
        }

        if (!AlternatePassDirection || roundNumber % 2 == 1)
        {
            return InitialPassDirection;
        }

        return InitialPassDirection == PassDirection.Left
            ? PassDirection.Right
            : PassDirection.Left;
    }
}
