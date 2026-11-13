using Xunit;

namespace BoomerangGame.Tests.legacy.Helpers;

public class Rule10bTests
{
    [Fact]
    public void Rule10b_RegionComplete_RecognizesFourUniqueSites()
    {
        var player = TestDataFactory.CreateBot();
        player.Sites["A"] = "Western Australia";
        player.Sites["B"] = "Western Australia";
        player.Sites["C"] = "Western Australia";
        player.Draft.Add(TestDataFactory.CreateCard(3));

        Assert.True(player.CheckRegionComplete("Western Australia"));
    }
}
