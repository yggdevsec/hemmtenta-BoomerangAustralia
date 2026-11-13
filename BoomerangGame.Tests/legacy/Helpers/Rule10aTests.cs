using System.Linq;
using Xunit;

namespace BoomerangGame.Tests.legacy.Helpers;

public class Rule10aTests
{
    [Fact]
    public void Rule10a_ThrowAndCatch_UsesAbsoluteDifference()
    {
        var player = TestDataFactory.CreateBot();
        player.Draft.AddRange(Enumerable.Range(0, 7)
            .Select(i => TestDataFactory.CreateCard(
                i,
                number: i == 0 ? 1 : i == 6 ? 7 : 1)));

        player.RoundScore(0);

        Assert.Equal(6, player.RScore[0]["Throw and Catch score"]);
    }
}
