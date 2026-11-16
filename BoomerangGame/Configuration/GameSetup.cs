
using BoomerangGame.Models;

namespace BoomerangGame.Configuration;

/// <summary>
/// Contains the rules and deck required to start a game.
/// </summary>
public sealed record GameSetup(GameRules Rules, Deck Deck);
