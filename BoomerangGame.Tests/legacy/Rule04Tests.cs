using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace BoomerangGame.Tests.legacy;

[CollectionDefinition("Rule04ConsoleTests", DisableParallelization = true)]
public sealed class Rule04ConsoleCollection
{
}

[Collection("Rule04ConsoleTests")]
public sealed class Rule04Tests
{
    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(1, 2, 3)]
    [InlineData(1, 3, 4)]
    public void Rule4_DealsSevenCardsAtTheStartOfEachRound(
        int humanPlayers,
        int bots,
        int expectedPlayers)
    {
        var game = new BoomerangAustralia(Array.Empty<string>());
        var input = new AutomatedPlayerInput(game);
        TextReader originalInput = Console.In;
        TextWriter originalOutput = Console.Out;

        try
        {
            Console.SetIn(input);
            Console.SetOut(TextWriter.Null);

            game.InitGame(humanPlayers, bots);
        }
        finally
        {
            Console.SetIn(originalInput);
            Console.SetOut(originalOutput);
        }

        Assert.Equal(expectedPlayers, game.Players.Count);
        Assert.Equal(4, input.StartOfRoundSnapshots.Count);

        foreach (var snapshot in input.StartOfRoundSnapshots)
        {
            Assert.Equal(7, snapshot.PlayerHandCount);
            Assert.Equal(28 - (expectedPlayers * 7), snapshot.RemainingDeckCount);
        }

        Assert.All(game.Players, player => Assert.Equal(4, player.RScore.Count));
    }

    private sealed class AutomatedPlayerInput : TextReader
    {
        private readonly BoomerangAustralia _game;

        public List<(int Round, int PlayerHandCount, int RemainingDeckCount)>
            StartOfRoundSnapshots
        { get; } = new();

        public AutomatedPlayerInput(BoomerangAustralia game)
        {
            _game = game;
        }

        public override string? ReadLine()
        {
            var localPlayer = _game.Players[0];

            if (localPlayer.Hand.Count == 0)
            {
                return "N";
            }

            int round = localPlayer.RScore.Count;

            if (localPlayer.Draft.Count == 0 &&
                StartOfRoundSnapshots.All(snapshot => snapshot.Round != round))
            {
                StartOfRoundSnapshots.Add((
                    round,
                    localPlayer.Hand.Count,
                    _game.Deck.Count));
            }

            return localPlayer.Hand[0].Letter;
        }
    }
}
