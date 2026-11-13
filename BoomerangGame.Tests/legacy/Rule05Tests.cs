using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BoomerangGame.Tests.legacy.Helpers;
using Xunit;

namespace BoomerangGame.Tests.legacy;

[CollectionDefinition("Rule05ConsoleTests", DisableParallelization = true)]
public sealed class Rule05ConsoleCollection
{
}

[Collection("Rule05ConsoleTests")]
public sealed class Rule05Tests
{
    [Fact]
    public void Rule5_FirstDraftedCardIsKeptAndNotPassedToTheNextPlayer()
    {
        var player = TestDataFactory.CreateBot(playerId: 1);
        var nextPlayer = TestDataFactory.CreateBot(playerId: 2);

        player.Hand.AddRange(
            Enumerable.Range(0, 7).Select(index => TestDataFactory.CreateCard(index)));

        player.AddCardToDraft(nextPlayer);

        var throwCard = Assert.Single(player.Draft);

        Assert.Equal(6, player.Hand.Count);
        Assert.Equal(6, nextPlayer.NextHand.Count);
        Assert.DoesNotContain(throwCard, player.Hand);
        Assert.DoesNotContain(throwCard, nextPlayer.NextHand);
    }

    [Fact]
    public void Rule5_ThrowCardIsNotShownInPublicDraftMessagesBeforeRoundEnds()
    {
        var game = new BoomerangAustralia(Array.Empty<string>());
        var input = new FirstCardInput(game);
        using var output = new StringWriter();

        var originalInput = Console.In;
        var originalOutput = Console.Out;

        try
        {
            Console.SetIn(input);
            Console.SetOut(output);
            game.InitGame(numPlayers: 1, numBots: 1);
        }
        finally
        {
            Console.SetIn(originalInput);
            Console.SetOut(originalOutput);
        }

        Assert.Equal(4, input.ThrowLetters.Count);
        Assert.All(game.Players, player => Assert.Equal(4, player.RScore.Count));

        var publicDraftMessages = Regex.Matches(
            output.ToString(),
            @"Player 0 has drafted\r?\n(?<cards>.*?)(?=\r?\nPlayer 1 has drafted\r?\n)",
            RegexOptions.Singleline);

        Assert.Equal(20, publicDraftMessages.Count);

        for (int round = 0; round < 4; round++)
        {
            for (int message = 0; message < 5; message++)
            {
                var visibleCards = publicDraftMessages[round * 5 + message]
                    .Groups["cards"].Value;

                Assert.DoesNotContain(
                    $"[{input.ThrowLetters[round]}]",
                    visibleCards);
            }
        }
    }

    private sealed class FirstCardInput : TextReader
    {
        private readonly BoomerangAustralia _game;

        public List<string> ThrowLetters { get; } = new();

        public FirstCardInput(BoomerangAustralia game)
        {
            _game = game;
        }

        public override string? ReadLine()
        {
            var player = _game.Players[0];

            if (player.Hand.Count == 0)
            {
                return "N";
            }

            var selectedCard = player.Hand[0];

            if (player.Draft.Count == 0)
            {
                ThrowLetters.Add(selectedCard.Letter);
            }

            return selectedCard.Letter;
        }
    }
}
