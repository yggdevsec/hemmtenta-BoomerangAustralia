
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Models;

public sealed class CardTests
{
    [Fact]
    public void Constructor_StoresValidProperties()
    {
        var features = new[]
        {
            new CardFeature("Animal", "Kangaroos"),
            new CardFeature("Collection", "Leaves")
        };

        var card = CreateCard(features: features);

        Assert.Equal(1, card.Id);
        Assert.Equal("Test Site", card.Name);
        Assert.Equal(4, card.Number);
        Assert.Equal("A", card.SiteId);
        Assert.Equal("Western Australia", card.RegionId);
        Assert.Equal(2, card.Features.Count);
    }

    [Fact]
    public void Constructor_AllowsNullRegion()
    {
        var card = CreateCard(regionId: null);

        Assert.Null(card.RegionId);
    }

    [Fact]
    public void Constructor_AllowsEmptyFeatures()
    {
        var card = CreateCard();

        Assert.Empty(card.Features);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Constructor_InvalidId_Throws(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateCard(id: id));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Constructor_InvalidNumber_Throws(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateCard(number: number));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidName_Throws(string? name)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => CreateCard(name: name!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidSiteId_Throws(string? siteId)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => CreateCard(siteId: siteId!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidRegionId_Throws(string regionId)
    {
        Assert.Throws<ArgumentException>(
            () => CreateCard(regionId: regionId));
    }

    [Fact]
    public void Constructor_NullFeatures_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Card(
                1,
                "Test Site",
                4,
                "A",
                "Western Australia",
                null!));
    }

    [Fact]
    public void Constructor_NullFeatureItem_Throws()
    {
        var features = new CardFeature[]
        {
            new CardFeature("Animal", "Kangaroos"),
            null!
        };

        Assert.Throws<ArgumentException>(
            () => CreateCard(features: features));
    }

    [Fact]
    public void Constructor_CopiesFeatureCollection()
    {
        var features = new List<CardFeature>
        {
            new CardFeature("Animal", "Kangaroos")
        };

        var card = CreateCard(features: features);

        features.Add(
            new CardFeature("Collection", "Leaves"));

        Assert.Single(card.Features);
        Assert.Equal("Animal", card.Features[0].Category);
    }

    [Fact]
    public void Features_CannotBeModified()
    {
        var card = CreateCard(
            features: new[]
            {
                new CardFeature("Animal", "Kangaroos")
            });

        var features =
            Assert.IsAssignableFrom<IList<CardFeature>>(
                card.Features);

        Assert.Throws<NotSupportedException>(
            () => features.Add(
                new CardFeature("Collection", "Leaves")));
    }

    [Fact]
    public void Constructor_PreservesFeatureOrder()
    {
        var card = CreateCard(
            features: new[]
            {
                new CardFeature("Collection", "Leaves"),
                new CardFeature("Animal", "Kangaroos")
            });

        Assert.Equal("Collection", card.Features[0].Category);
        Assert.Equal("Animal", card.Features[1].Category);
    }

    private static Card CreateCard(
        int id = 1,
        string name = "Test Site",
        int number = 4,
        string siteId = "A",
        string? regionId = "Western Australia",
        IEnumerable<CardFeature>? features = null)
    {
        return new Card(
            id,
            name,
            number,
            siteId,
            regionId,
            features ?? Array.Empty<CardFeature>());
    }
}
