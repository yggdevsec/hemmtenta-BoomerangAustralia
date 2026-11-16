
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Calculates points for matching pairs of card features.
/// Each pair scores the configured value once.
/// </summary>
public sealed class MatchingPairsRule : IScoringRule
{
    private readonly string _featureCategory;
    private readonly IReadOnlyDictionary<string, int> _pointsPerPair;

    public string Category { get; }
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => false;

    public MatchingPairsRule(
        string category,
        string featureCategory,
        IReadOnlyDictionary<string, int> pointsPerPair)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(featureCategory);
        ArgumentNullException.ThrowIfNull(pointsPerPair);

        if (pointsPerPair.Count == 0)
        {
            throw new ArgumentException("At least one pair value must be configured.", nameof(pointsPerPair));
        }

        var values = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (name, points) in pointsPerPair)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Feature names cannot be empty.", nameof(pointsPerPair));
            }

            if (points <= 0)
            {
                throw new ArgumentException("Pair points must be positive.", nameof(pointsPerPair));
            }

            values.Add(name, points);
        }

        Category = category;
        _featureCategory = featureCategory;
        _pointsPerPair = new ReadOnlyDictionary<string, int>(values);
    }

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var (playerId, cards) in context.DraftsByPlayer)
        {
            var matchingFeatures = cards
                .SelectMany(card => card.Features)
                .Where(feature => string.Equals(feature.Category, _featureCategory, StringComparison.Ordinal))
                .GroupBy(feature => feature.Value, StringComparer.Ordinal);

            var totalPoints = 0;

            foreach (var group in matchingFeatures)
            {
                if (!_pointsPerPair.TryGetValue(group.Key, out var pairPoints))
                {
                    throw new InvalidOperationException($"No pair points configured for '{group.Key}'.");
                }

                var pairCount = group.Count() / 2;
                totalPoints = checked(totalPoints + pairCount * pairPoints);
            }

            scores.Add(playerId, totalPoints);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
