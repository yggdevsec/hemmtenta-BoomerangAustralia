using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring;

/// <summary>
/// Stores calculated points and optional rankings without performing scoring rules.
/// </summary>
public sealed class ScoreResult
{
    public int RoundNumber { get; }
    public ScoringPhase Phase { get; }
    public IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> CategoryScores { get; }
    public IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> AwardedBonuses { get; }
    public IReadOnlyDictionary<int, int> Ranking { get; }

    public ScoreResult(
        int roundNumber,
        ScoringPhase phase,
        IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> categoryScores,
        IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>>? awardedBonuses = null,
        IReadOnlyDictionary<int, int>? ranking = null)
    {
        if (roundNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Round number must be positive.");
        }

        if (!Enum.IsDefined(phase))
        {
            throw new ArgumentOutOfRangeException(nameof(phase), "Unknown scoring phase.");
        }

        ArgumentNullException.ThrowIfNull(categoryScores);

        if (categoryScores.Count == 0)
        {
            throw new ArgumentException("Scores must contain at least one player.", nameof(categoryScores));
        }

        CategoryScores = CopyScores(categoryScores, nameof(categoryScores));
        AwardedBonuses = CopyScores(awardedBonuses ?? new Dictionary<int, IReadOnlyDictionary<string, int>>(), nameof(awardedBonuses));

        foreach (var playerId in AwardedBonuses.Keys)
        {
            if (!CategoryScores.ContainsKey(playerId))
            {
                throw new ArgumentException("Bonus scores reference an unknown player.", nameof(awardedBonuses));
            }
        }

        var copiedRanking = new Dictionary<int, int>();

        if (ranking is not null)
        {
            foreach (var (playerId, rank) in ranking)
            {
                if (!CategoryScores.ContainsKey(playerId))
                {
                    throw new ArgumentException("Ranking references an unknown player.", nameof(ranking));
                }

                if (rank <= 0)
                {
                    throw new ArgumentException("Ranking positions must be positive.", nameof(ranking));
                }

                copiedRanking.Add(playerId, rank);
            }
        }

        Ranking = new ReadOnlyDictionary<int, int>(copiedRanking);
        RoundNumber = roundNumber;
        Phase = phase;
    }

    /// <summary>
    /// Returns a player's category points plus awarded bonuses.
    /// </summary>
    public int GetTotalScore(int playerId)
    {
        if (!CategoryScores.TryGetValue(playerId, out var categoryPoints))
        {
            throw new ArgumentException("Player does not exist in this score result.", nameof(playerId));
        }

        var total = 0;

        foreach (var points in categoryPoints.Values)
        {
            total = checked(total + points);
        }

        if (AwardedBonuses.TryGetValue(playerId, out var bonusPoints))
        {
            foreach (var points in bonusPoints.Values)
            {
                total = checked(total + points);
            }
        }

        return total;
    }

    private static IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> CopyScores(
        IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> source,
        string parameterName)
    {
        var copy = new Dictionary<int, IReadOnlyDictionary<string, int>>();

        foreach (var (playerId, scores) in source)
        {
            if (playerId < 0)
            {
                throw new ArgumentException("Player IDs cannot be negative.", parameterName);
            }

            if (scores is null)
            {
                throw new ArgumentException("A player's score collection cannot be null.", parameterName);
            }

            var playerScores = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var (category, points) in scores)
            {
                if (string.IsNullOrWhiteSpace(category))
                {
                    throw new ArgumentException("Score categories cannot be empty.", parameterName);
                }

                playerScores.Add(category, points);
            }

            copy.Add(playerId, new ReadOnlyDictionary<string, int>(playerScores));
        }

        return new ReadOnlyDictionary<int, IReadOnlyDictionary<string, int>>(copy);
    }
}
