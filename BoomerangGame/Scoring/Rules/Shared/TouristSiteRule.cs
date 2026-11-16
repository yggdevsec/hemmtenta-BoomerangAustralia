
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Awards one point for each newly visited tourist site per round.
/// </summary>
public sealed class TouristSiteRule : IScoringRule
{
    public const string CategoryName = "TouristSites";

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => false;

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var (playerId, cards) in context.DraftsByPlayer)
        {
            if (!context.VisitedSitesByPlayer.TryGetValue(playerId, out var visitedSites))
            {
                throw new InvalidOperationException($"Missing visited sites for player {playerId}.");
            }

            var previousSites = new HashSet<string>(
                visitedSites,
                StringComparer.Ordinal);

            var newSites = cards
                .Select(card => card.SiteId)
                .Distinct(StringComparer.Ordinal)
                .Count(siteId => !previousSites.Contains(siteId));

            scores.Add(playerId, newSites);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
