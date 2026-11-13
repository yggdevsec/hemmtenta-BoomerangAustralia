using System;
using System.Linq;
using Xunit;

namespace BoomerangGame.Tests.legacy;

public class Rule02Tests
{
    [Theory]
    [InlineData("The Bungle Bungles", "A", "Western Australia", 1)]
    [InlineData("Uluru", "E", "Northern Territory", 4)]
    [InlineData("Richmond", "-", "Tasmania", 7)]
    [InlineData("Port Arthur", "*", "Tasmania", 7)]
    public void Rule2_CardStoresSiteInformation(
        string name,
        string letter,
        string region,
        int number)
    {
        var card = new BoomerangAustralia.Card(
            name,
            letter,
            region,
            number,
            collections: "Leaves",
            animals: "",
            activities: "Sightseeing");

        Assert.Equal(name, card.Name);
        Assert.Equal(letter, card.Letter);
        Assert.Equal(region, card.Region);
        Assert.Equal(number, card.Number);
    }

    [Theory]
    [InlineData("Leaves", "", "Indigenous Culture")]
    [InlineData("", "Kangaroos", "Sightseeing")]
    [InlineData("Shells", "Kangaroos", "")]
    public void Rule2_CardStoresTwoScoringSymbols(
        string collection,
        string animal,
        string activity)
    {
        var card = new BoomerangAustralia.Card(
            name: "Test site",
            letter: "A",
            region: "Western Australia",
            number: 1,
            collections: collection,
            animals: animal,
            activities: activity);

        Assert.Equal(collection, card.Collections);
        Assert.Equal(animal, card.Animals);
        Assert.Equal(activity, card.Activities);

        var symbols = new[] { card.Collections, card.Animals, card.Activities };
        Assert.Equal(2, symbols.Count(symbol => !string.IsNullOrEmpty(symbol)));
    }

    [Fact]
    public void Rule2_CardsWithSameSiteLetterAreEqual()
    {
        var first = new BoomerangAustralia.Card(
            "The Bungle Bungles", "A", "Western Australia", 1,
            "Leaves", "", "Indigenous Culture");
        var second = new BoomerangAustralia.Card(
            "The Bungle Bungles", "A", "Western Australia", 1,
            "Leaves", "", "Indigenous Culture");

        Assert.Equal(first, second);
    }
}
