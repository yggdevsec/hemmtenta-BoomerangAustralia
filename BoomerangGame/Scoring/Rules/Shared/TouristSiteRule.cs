
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Awards one point for each unique tourist site visited
/// during the game.
/// </summary>
public sealed class TouristSiteRule : IScoringRule
{
    public const string CategoryName = "TouristSites";

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Final;
    public bool IsBonus => false;

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var playerId in context.DraftsByPlayer.Keys)
        {
            if (!context.VisitedSitesByPlayer.TryGetValue(playerId, out var visitedSites))
            {
                throw new InvalidOperationException($"Missing visited sites for player {playerId}.");
            }

            if (visitedSites.Any(string.IsNullOrWhiteSpace))
            {
                throw new InvalidOperationException($"Player {playerId} contains an invalid tourist site.");
            }

            scores[playerId] = visitedSites.Distinct(StringComparer.Ordinal).Count();
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
