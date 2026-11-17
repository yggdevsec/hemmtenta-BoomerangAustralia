
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Models;

public sealed class CardFeatureTests
{
    [Fact]
    public void Constructor_StoresValidProperties()
    {
        var feature = new CardFeature(
            "Animal",
            "Kangaroos");

        Assert.Equal("Animal", feature.Category);
        Assert.Equal("Kangaroos", feature.Value);
    }

    [Fact]
    public void Constructor_NullCategory_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CardFeature(null!, "Kangaroos"));
    }

    [Fact]
    public void Constructor_NullValue_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CardFeature("Animal", null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyOrWhitespaceCategory_Throws(
        string category)
    {
        Assert.Throws<ArgumentException>(
            () => new CardFeature(category, "Kangaroos"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyOrWhitespaceValue_Throws(
        string value)
    {
        Assert.Throws<ArgumentException>(
            () => new CardFeature("Animal", value));
    }

    [Fact]
    public void Equality_SameProperties_AreEqual()
    {
        var first = new CardFeature("Animal", "Kangaroos");
        var second = new CardFeature("Animal", "Kangaroos");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Equality_DifferentCategories_AreNotEqual()
    {
        var first = new CardFeature("Animal", "Kangaroos");
        var second = new CardFeature("Collection", "Kangaroos");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equality_DifferentValues_AreNotEqual()
    {
        var first = new CardFeature("Animal", "Kangaroos");
        var second = new CardFeature("Animal", "Koalas");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equality_IsCaseSensitive()
    {
        var first = new CardFeature("Animal", "Kangaroos");
        var second = new CardFeature("animal", "Kangaroos");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equality_EqualRecordsHaveSameHashCode()
    {
        var first = new CardFeature("Activity", "Swimming");
        var second = new CardFeature("Activity", "Swimming");

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }
}
