using System.Linq;
using Xunit;

namespace BoomerangGame.Tests.legacy.Helpers;

public class Rule10dTests
{
    [Fact]
    public void Rule10d_Animals_FourMatchingAnimalsScoreTwoPairs()
    {
        var player = TestDataFactory.CreateBot();
        player.Draft.AddRange(Enumerable.Range(0, 7)
            .Select(i => TestDataFactory.CreateCard(
                i,
                animal: i < 4 ? "Kangaroos" : "")));

        player.RoundScore(0);

        Assert.Equal(6, player.RScore[0]["Animals score"]);
    }
}
