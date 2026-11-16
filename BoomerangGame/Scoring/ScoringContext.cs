
using System.Collections.ObjectModel;
using BoomerangGame.Models;

namespace BoomerangGame.Scoring;

/// <summary>
/// Provides an immutable snapshot of the data needed for scoring.
/// </summary>
public sealed class ScoringContext
{
    public int RoundNumber { get; }
    public ScoringPhase Phase { get; }

    public IReadOnlyDictionary<int, IReadOnlyList<Card>> DraftsByPlayer { get; }
    public IReadOnlyDictionary<int, IReadOnlyCollection<string>> VisitedSitesByPlayer { get; }
    public IReadOnlyDictionary<string, int> ClaimedRegions { get; }
    public IReadOnlyDictionary<int, IReadOnlyCollection<string>> UsedActivitiesByPlayer { get; }
    public IReadOnlyDictionary<int, IReadOnlyCollection<string>> SelectedActivitiesByPlayer { get; }
    public IReadOnlyList<ScoreResult> ScoreHistory { get; }

    public ScoringContext(
        int roundNumber,
        ScoringPhase phase,
        IReadOnlyDictionary<int, IReadOnlyList<Card>> draftsByPlayer,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>> visitedSitesByPlayer,
        IReadOnlyDictionary<string, int> claimedRegions,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>> usedActivitiesByPlayer,
        IReadOnlyDictionary<int, IReadOnlyCollection<string>> selectedActivitiesByPlayer,
        IEnumerable<ScoreResult> scoreHistory)
    {
        if (roundNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundNumber), "Round number must be positive.");
        }

        ArgumentNullException.ThrowIfNull(draftsByPlayer);
        ArgumentNullException.ThrowIfNull(visitedSitesByPlayer);
        ArgumentNullException.ThrowIfNull(claimedRegions);
        ArgumentNullException.ThrowIfNull(usedActivitiesByPlayer);
        ArgumentNullException.ThrowIfNull(selectedActivitiesByPlayer);
        ArgumentNullException.ThrowIfNull(scoreHistory);

        if (draftsByPlayer.Any(entry => entry.Value is null))
        {
            throw new ArgumentException("Player drafts cannot be null.", nameof(draftsByPlayer));
        }

        RoundNumber = roundNumber;
        Phase = phase;

        DraftsByPlayer = new ReadOnlyDictionary<int, IReadOnlyList<Card>>(
            draftsByPlayer.ToDictionary(
                entry => entry.Key,
                entry => (IReadOnlyList<Card>)Array.AsReadOnly(entry.Value.ToArray())));

        VisitedSitesByPlayer = CopyPlayerCollections(visitedSitesByPlayer);

        ClaimedRegions = new ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(claimedRegions, StringComparer.Ordinal));

        UsedActivitiesByPlayer = CopyPlayerCollections(usedActivitiesByPlayer);
        SelectedActivitiesByPlayer = CopyPlayerCollections(selectedActivitiesByPlayer);

        ScoreHistory = Array.AsReadOnly(scoreHistory.ToArray());
    }

    private static IReadOnlyDictionary<int, IReadOnlyCollection<string>> CopyPlayerCollections(
        IReadOnlyDictionary<int, IReadOnlyCollection<string>> source)
    {
        if (source.Any(entry => entry.Value is null))
        {
            throw new ArgumentException("Player collections cannot be null.", nameof(source));
        }

        var copy = source.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyCollection<string>)Array.AsReadOnly(entry.Value.ToArray()));

        return new ReadOnlyDictionary<int, IReadOnlyCollection<string>>(copy);
    }
}
