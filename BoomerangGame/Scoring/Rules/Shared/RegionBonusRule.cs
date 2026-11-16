
using System.Collections.ObjectModel;
using BoomerangGame.Models;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Awards bonus points to players who complete an unclaimed region.
/// Multiple players can receive the bonus in the same round.
/// </summary>
public sealed class RegionBonusRule : IScoringRule
{
    public const string CategoryName = "RegionBonus";

    private readonly IReadOnlyDictionary<string, string[]> _sitesByRegion;
    private readonly IReadOnlyDictionary<string, int> _bonusPointsByRegion;

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => true;

    public RegionBonusRule(
        IEnumerable<Card> cards,
        IReadOnlyDictionary<string, int> bonusPointsByRegion)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(bonusPointsByRegion);

        var cardList = cards.ToArray();

        if (cardList.Any(card => card is null))
        {
            throw new ArgumentException("Cards cannot contain null values.", nameof(cards));
        }

        var regionCards = cardList
            .Where(card => card.RegionId is not null)
            .ToArray();

        if (regionCards.Length == 0)
        {
            throw new ArgumentException("No regions were found.", nameof(cards));
        }

        if (regionCards.GroupBy(card => card.SiteId, StringComparer.Ordinal).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("Tourist site IDs must be unique.", nameof(cards));
        }

        _sitesByRegion = regionCards
            .GroupBy(card => card.RegionId!, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(card => card.SiteId).ToArray(),
                StringComparer.Ordinal);

        if (_sitesByRegion.Count != bonusPointsByRegion.Count)
        {
            throw new ArgumentException("Bonus points must be configured for every region.", nameof(bonusPointsByRegion));
        }

        foreach (var regionId in _sitesByRegion.Keys)
        {
            if (!bonusPointsByRegion.TryGetValue(regionId, out var points))
            {
                throw new ArgumentException($"Missing bonus points for region '{regionId}'.", nameof(bonusPointsByRegion));
            }

            if (points <= 0)
            {
                throw new ArgumentException("Region bonus points must be positive.", nameof(bonusPointsByRegion));
            }
        }

        _bonusPointsByRegion = new ReadOnlyDictionary<string, int>(
            new Dictionary<string, int>(bonusPointsByRegion, StringComparer.Ordinal));
    }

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

            var visited = new HashSet<string>(visitedSites, StringComparer.Ordinal);

            foreach (var card in cards)
            {
                visited.Add(card.SiteId);
            }

            var totalPoints = 0;

            foreach (var (regionId, requiredSites) in _sitesByRegion)
            {
                if (context.ClaimedRegions.ContainsKey(regionId))
                {
                    continue;
                }

                if (requiredSites.All(visited.Contains))
                {
                    totalPoints = checked(totalPoints + _bonusPointsByRegion[regionId]);
                }
            }

            scores.Add(playerId, totalPoints);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
