
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Calculates points for one selected activity per player.
/// Each activity can only be scored once per game.
/// </summary>
public sealed class ActivityRule : IScoringRule
{
    public const string CategoryName = "Activities";
    public const string FeatureCategory = "Activity";

    private readonly HashSet<string> _validActivities;
    private readonly IReadOnlyDictionary<int, int> _pointsByCount;

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => false;

    public ActivityRule(
        IEnumerable<string> validActivities,
        IReadOnlyDictionary<int, int> pointsByCount)
    {
        ArgumentNullException.ThrowIfNull(validActivities);
        ArgumentNullException.ThrowIfNull(pointsByCount);

        var activities = validActivities.ToArray();

        if (activities.Length == 0 || activities.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("At least one valid activity is required.", nameof(validActivities));
        }

        _validActivities = new HashSet<string>(activities, StringComparer.Ordinal);

        if (_validActivities.Count != activities.Length)
        {
            throw new ArgumentException("Activity IDs must be unique.", nameof(validActivities));
        }

        if (!pointsByCount.TryGetValue(0, out var zeroPoints) || zeroPoints != 0)
        {
            throw new ArgumentException("Zero icons must award zero points.", nameof(pointsByCount));
        }

        if (pointsByCount.Any(entry => entry.Key < 0 || entry.Value < 0))
        {
            throw new ArgumentException("Icon counts and points cannot be negative.", nameof(pointsByCount));
        }

        _pointsByCount = new ReadOnlyDictionary<int, int>(
            new Dictionary<int, int>(pointsByCount));
    }

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var (playerId, cards) in context.DraftsByPlayer)
        {
            if (!context.SelectedActivitiesByPlayer.TryGetValue(playerId, out var selectedActivities))
            {
                throw new InvalidOperationException($"Missing activity selection for player {playerId}.");
            }

            if (!context.UsedActivitiesByPlayer.TryGetValue(playerId, out var usedActivities))
            {
                throw new InvalidOperationException($"Missing used activities for player {playerId}.");
            }

            if (selectedActivities.Count > 1)
            {
                throw new InvalidOperationException($"Player {playerId} can select only one activity per round.");
            }

            if (selectedActivities.Count == 0)
            {
                scores.Add(playerId, 0);
                continue;
            }

            var activityId = selectedActivities.Single();

            if (string.IsNullOrWhiteSpace(activityId) || !_validActivities.Contains(activityId))
            {
                throw new InvalidOperationException($"Player {playerId} selected an invalid activity.");
            }

            if (usedActivities.Contains(activityId, StringComparer.Ordinal))
            {
                throw new InvalidOperationException($"Player {playerId} has already scored activity '{activityId}'.");
            }

            var iconCount = cards
                .SelectMany(card => card.Features)
                .Count(feature =>
                    string.Equals(feature.Category, FeatureCategory, StringComparison.Ordinal) &&
                    string.Equals(feature.Value, activityId, StringComparison.Ordinal));

            if (!_pointsByCount.TryGetValue(iconCount, out var points))
            {
                throw new InvalidOperationException($"No activity points configured for {iconCount} icons.");
            }

            scores.Add(playerId, points);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
