
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Australia;

/// <summary>
/// Calculates collection scores using the Australia edition rules.
/// Collection totals up to seven are doubled.
/// </summary>
public sealed class CollectionRule : IScoringRule
{
    public const string CategoryName = "Collections";
    public const string FeatureCategory = "Collection";

    private const int DoubleScoreThreshold = 7;
    private const int ScoreMultiplier = 2;

    private readonly IReadOnlyDictionary<string, int> _collectionValues;

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => false;

    public CollectionRule(IReadOnlyDictionary<string, int> collectionValues)
    {
        ArgumentNullException.ThrowIfNull(collectionValues);

        if (collectionValues.Count == 0)
        {
            throw new ArgumentException("At least one collection value must be configured.", nameof(collectionValues));
        }

        var values = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (name, points) in collectionValues)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Collection names cannot be empty.", nameof(collectionValues));
            }

            if (points <= 0)
            {
                throw new ArgumentException("Collection values must be positive.", nameof(collectionValues));
            }

            values.Add(name, points);
        }

        _collectionValues = new ReadOnlyDictionary<string, int>(values);
    }

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var (playerId, cards) in context.DraftsByPlayer)
        {
            var total = 0;

            foreach (var card in cards)
            {
                foreach (var feature in card.Features)
                {
                    if (!string.Equals(feature.Category, FeatureCategory, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!_collectionValues.TryGetValue(feature.Value, out var points))
                    {
                        throw new InvalidOperationException($"Unknown collection '{feature.Value}'.");
                    }

                    total = checked(total + points);
                }
            }

            if (total <= DoubleScoreThreshold)
            {
                total = checked(total * ScoreMultiplier);
            }

            scores.Add(playerId, total);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
