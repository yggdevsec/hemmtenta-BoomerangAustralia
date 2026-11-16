
namespace BoomerangGame.Scoring;

/// <summary>
/// Coordinates scoring rules and combines their results.
/// </summary>
public sealed class ScoringEngine
{
    private readonly IReadOnlyList<IScoringRule> _rules;

    public ScoringEngine(IEnumerable<IScoringRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var ruleList = rules.ToArray();
        var registeredCategories = new HashSet<(ScoringPhase Phase, bool IsBonus, string Category)>();

        foreach (var rule in ruleList)
        {
            if (rule is null)
            {
                throw new ArgumentException("Scoring rules cannot contain null values.", nameof(rules));
            }

            if (string.IsNullOrWhiteSpace(rule.Category))
            {
                throw new ArgumentException("Scoring categories cannot be empty.", nameof(rules));
            }

            if (!Enum.IsDefined(rule.Phase))
            {
                throw new ArgumentException("A scoring rule has an invalid phase.", nameof(rules));
            }

            if (!registeredCategories.Add((rule.Phase, rule.IsBonus, rule.Category)))
            {
                throw new ArgumentException("Duplicate scoring rules are not allowed.", nameof(rules));
            }
        }

        _rules = Array.AsReadOnly(ruleList);
    }

    /// <summary>
    /// Calculates round scores or cumulative final scores.
    /// </summary>
    public ScoreResult CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var playerIds = context.DraftsByPlayer.Keys.ToHashSet();

        if (playerIds.Count == 0)
        {
            throw new InvalidOperationException("Scoring requires at least one player.");
        }

        var categoryScores = playerIds.ToDictionary(
            playerId => playerId,
            playerId => new Dictionary<string, int>(StringComparer.Ordinal));

        var bonusScores = playerIds.ToDictionary(
            playerId => playerId,
            playerId => new Dictionary<string, int>(StringComparer.Ordinal));

        if (context.Phase == ScoringPhase.Final)
        {
            foreach (var previousResult in context.ScoreHistory)
            {
                if (previousResult is null)
                {
                    throw new InvalidOperationException("Score history cannot contain null results.");
                }

                if (previousResult.Phase != ScoringPhase.Round)
                {
                    continue;
                }

                AddPreviousScores(categoryScores, previousResult.CategoryScores);
                AddPreviousScores(bonusScores, previousResult.AwardedBonuses);
            }
        }

        foreach (var rule in _rules)
        {
            if (rule.Phase != context.Phase)
            {
                continue;
            }

            var scores = rule.CalculateScores(context);

            if (scores is null)
            {
                throw new InvalidOperationException($"Scoring rule '{rule.Category}' returned null.");
            }

            foreach (var (playerId, points) in scores)
            {
                if (!playerIds.Contains(playerId))
                {
                    throw new InvalidOperationException($"Scoring rule '{rule.Category}' returned an unknown player.");
                }

                var target = rule.IsBonus
                    ? bonusScores[playerId]
                    : categoryScores[playerId];

                target[rule.Category] = checked(target.GetValueOrDefault(rule.Category) + points);
            }
        }

        var categories = categoryScores.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyDictionary<string, int>)entry.Value);

        var bonuses = bonusScores.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyDictionary<string, int>)entry.Value);

        return new ScoreResult(context.RoundNumber, context.Phase, categories, bonuses);
    }

    private static void AddPreviousScores(
        Dictionary<int, Dictionary<string, int>> target,
        IReadOnlyDictionary<int, IReadOnlyDictionary<string, int>> previousScores)
    {
        foreach (var (playerId, scores) in previousScores)
        {
            if (!target.TryGetValue(playerId, out var playerScores))
            {
                throw new InvalidOperationException("Score history contains an unknown player.");
            }

            foreach (var (category, points) in scores)
            {
                playerScores[category] = checked(playerScores.GetValueOrDefault(category) + points);
            }
        }
    }
}
