
namespace BoomerangGame.Scoring;

/// <summary>
/// Defines a scoring rule for a game edition.
/// </summary>
public interface IScoringRule
{
    string Category { get; }

    ScoringPhase Phase { get; }

    bool IsBonus { get; }

    IReadOnlyDictionary<int, int> CalculateScores(ScoringContext context);
}
