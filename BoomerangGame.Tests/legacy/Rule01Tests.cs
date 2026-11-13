using System;
using System.IO;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule01Tests
{
    [Fact]
    public void Rule1_RejectsMoreThanFourPlayers()
    {
        var originalOutput = Console.Out;
        using var output = new StringWriter();
        BoomerangAustralia game;

        try
        {
            Console.SetOut(output);
            game = new BoomerangAustralia(new[] { "5", "0" });
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        Assert.Empty(game.ArrayDeck);
        Assert.Empty(game.Players);
        Assert.Contains(
            "This game is for a total of 2-4 players/bots",
            output.ToString());
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("1", "0")]
    [InlineData("1", "4")]
    [InlineData("-2", "0")]
    [InlineData("invalid", "2")]
    public void Rule1_StartupRejectsInvalidPlayerCounts(string humans, string bots)
    {
        var game = new BoomerangAustralia(new[] { humans, bots });

        Assert.Empty(game.ArrayDeck);
        Assert.Empty(game.Players);
    }

    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(1, 2, 3)]
    [InlineData(1, 3, 4)]
    public void Rule1_ServerCreatesTwoToFourPlayers(
        int humans,
        int bots,
        int expectedCount)
    {
        var game = new BoomerangAustralia(Array.Empty<string>());

        game.Server(humans, bots);

        Assert.Equal(expectedCount, game.Players.Count);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 4)]
    [InlineData(-1, 3)]
    public void Rule1_ServerRejectsInvalidPlayerCounts(int humans, int bots)
    {
        var game = new BoomerangAustralia(Array.Empty<string>());

        Assert.Throws<ArgumentOutOfRangeException>(() => game.Server(humans, bots));
    }

    [Fact]
    public void Rule1_ServerDoesNotCreateExtraPlayerForBotOnlyGame()
    {
        var game = new BoomerangAustralia(Array.Empty<string>());

        game.Server(0, 2);

        Assert.Equal(2, game.Players.Count);
    }
}
