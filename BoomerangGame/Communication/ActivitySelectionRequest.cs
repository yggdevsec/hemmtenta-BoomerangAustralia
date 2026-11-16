
using System.Collections.ObjectModel;

namespace BoomerangGame.Communication;

/// <summary>
/// Describes the activities available for scoring after drafting.
/// </summary>
public sealed class ActivitySelectionRequest
{
    public int PlayerId { get; }
    public int RoundNumber { get; }
    public IReadOnlyDictionary<string, int> AvailableActivities { get; }

    public ActivitySelectionRequest(
        int playerId,
        int roundNumber,
        IReadOnlyDictionary<string, int> availableActivities)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "Player ID cannot be negative.");
        }

        if (roundNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Round number must be positive.");
        }

        ArgumentNullException.ThrowIfNull(availableActivities);

        var activities = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var (activityId, count) in availableActivities)
        {
            if (string.IsNullOrWhiteSpace(activityId) || count <= 0)
            {
                throw new ArgumentException("Activity IDs and icon counts must be valid.", nameof(availableActivities));
            }

            activities.Add(activityId, count);
        }

        PlayerId = playerId;
        RoundNumber = roundNumber;
        AvailableActivities = new ReadOnlyDictionary<string, int>(activities);
    }
}
