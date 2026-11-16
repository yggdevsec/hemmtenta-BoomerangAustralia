
namespace BoomerangGame.Configuration;

/// <summary>
/// Defines how a game edition provides its rules and deck.
/// </summary>
public interface IGameEditionProvider
{
    GameEdition Edition { get; }

    GameSetup CreateGameSetup();
}
