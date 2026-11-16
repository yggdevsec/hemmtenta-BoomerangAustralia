
using System.Collections.ObjectModel;

namespace BoomerangGame.Scoring.Rules.Shared;

/// <summary>
/// Calculates the absolute difference between a player's
/// first drafted card (Throw) and last drafted card (Catch).
/// </summary>
public sealed class ThrowCatchDifferenceRule : IScoringRule
{
    public const string CategoryName = "ThrowCatch";

    public string Category => CategoryName;
    public ScoringPhase Phase => ScoringPhase.Round;
    public bool IsBonus => false;

    public IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var scores = new Dictionary<int, int>();

        foreach (var (playerId, cards) in context.DraftsByPlayer)
        {
            if (cards.Count < 2)
            {
                throw new InvalidOperationException($"Player {playerId} must have both a Throw and a Catch card.");
            }

            var throwCard = cards[0];
            var catchCard = cards[^1];

            if (throwCard is null || catchCard is null)
            {
                throw new InvalidOperationException($"Player {playerId} has an invalid Throw or Catch card.");
            }

            scores[playerId] = Math.Abs(throwCard.Number - catchCard.Number);
        }

        return new ReadOnlyDictionary<int, int>(scores);
    }
}
