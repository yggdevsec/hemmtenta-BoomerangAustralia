using System.Linq;
using Xunit;

namespace BoomerangGame.Tests.legacy.Helpers;

public class Rule10cTests
{
    [Fact]
    public void Rule10c_Collections_SumsValuesBeforeApplyingDoublePoints()
    {
        var player = TestDataFactory.CreateBot();
        player.Draft.AddRange(Enumerable.Range(0, 7)
            .Select(i => TestDataFactory.CreateCard(
                i,
                collection: i < 3 ? "Leaves" : i == 3 ? "Shells" : "")));

        player.RoundScore(0);

        Assert.Equal(12, player.RScore[0]["Collections score"]);
    }
}
