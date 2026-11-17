
using BoomerangGame.Configuration;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Configuration;

public sealed class GameSetupTests
{
    [Fact]
    public void Constructor_StoresRulesAndDeck()
    {
        var rules = CreateRules();
        var deck = CreateDeck();

        var setup = new GameSetup(rules, deck);

        Assert.Same(rules, setup.Rules);
        Assert.Same(deck, setup.Deck);
    }

    [Fact]
    public void Deconstruct_ReturnsOriginalReferences()
    {
        var rules = CreateRules();
        var deck = CreateDeck();

        var setup = new GameSetup(rules, deck);

        var (actualRules, actualDeck) = setup;

        Assert.Same(rules, actualRules);
        Assert.Same(deck, actualDeck);
    }

    [Fact]
    public void Equality_SameReferences_AreEqual()
    {
        var rules = CreateRules();
        var deck = CreateDeck();

        var first = new GameSetup(rules, deck);
        var second = new GameSetup(rules, deck);

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.False(first != second);
    }

    [Fact]
    public void Equality_DifferentRules_AreNotEqual()
    {
        var deck = CreateDeck();

        var first = new GameSetup(CreateRules(), deck);
        var second = new GameSetup(CreateRules(), deck);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equality_DifferentDecks_AreNotEqual()
    {
        var rules = CreateRules();

        var first = new GameSetup(rules, CreateDeck());
        var second = new GameSetup(rules, CreateDeck());

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equality_EqualRecords_HaveSameHashCode()
    {
        var rules = CreateRules();
        var deck = CreateDeck();

        var first = new GameSetup(rules, deck);
        var second = new GameSetup(rules, deck);

        Assert.Equal(
            first.GetHashCode(),
            second.GetHashCode());
    }

    [Fact]
    public void WithExpression_WithoutChanges_CreatesEqualCopy()
    {
        var original = new GameSetup(
            CreateRules(),
            CreateDeck());

        var copy = original with { };

        Assert.NotSame(original, copy);
        Assert.Equal(original, copy);
        Assert.Same(original.Rules, copy.Rules);
        Assert.Same(original.Deck, copy.Deck);
    }

    [Fact]
    public void WithExpression_ReplacingRules_PreservesOriginal()
    {
        var originalRules = CreateRules();
        var newRules = CreateRules();

        var original = new GameSetup(
            originalRules,
            CreateDeck());

        var copy = original with
        {
            Rules = newRules
        };

        Assert.Same(originalRules, original.Rules);
        Assert.Same(newRules, copy.Rules);
        Assert.Same(original.Deck, copy.Deck);
        Assert.NotEqual(original, copy);
    }

    [Fact]
    public void WithExpression_ReplacingDeck_PreservesOriginal()
    {
        var originalDeck = CreateDeck();
        var newDeck = CreateDeck();

        var original = new GameSetup(
            CreateRules(),
            originalDeck);

        var copy = original with
        {
            Deck = newDeck
        };

        Assert.Same(originalDeck, original.Deck);
        Assert.Same(newDeck, copy.Deck);
        Assert.Same(original.Rules, copy.Rules);
        Assert.NotEqual(original, copy);
    }

    [Fact]
    public void Constructor_NullRules_StoresNull()
    {
        var setup = new GameSetup(
            null!,
            CreateDeck());

        Assert.Null(setup.Rules);
    }

    [Fact]
    public void Constructor_NullDeck_StoresNull()
    {
        var setup = new GameSetup(
            CreateRules(),
            null!);

        Assert.Null(setup.Deck);
    }

    private static GameRules CreateRules()
    {
        return new GameRules(
            edition: GameEdition.Australia,
            minPlayers: 2,
            maxPlayers: 4,
            roundCount: 4,
            cardsPerPlayer: 7,
            initialPassDirection: PassDirection.Left,
            alternatePassDirection: false,
            scoringRules: new IScoringRule[]
            {
                new ThrowCatchDifferenceRule()
            },
            tieBreakCategories: Array.Empty<string>());
    }

    private static Deck CreateDeck()
    {
        var cards = Enumerable.Range(1, 28)
            .Select(id => new Card(
                id,
                $"Test Site {id}",
                id,
                $"Site{id}",
                $"Region{((id - 1) / 4) + 1}",
                Array.Empty<CardFeature>()))
            .ToArray();

        return new Deck(cards, new Random(12345));
    }
}
