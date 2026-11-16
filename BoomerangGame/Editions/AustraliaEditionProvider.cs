
using BoomerangGame.Configuration;
using BoomerangGame.Data;
using BoomerangGame.Models;
using BoomerangGame.Scoring;
using BoomerangGame.Scoring.Rules.Australia;
using BoomerangGame.Scoring.Rules.Shared;

namespace BoomerangGame.Editions;

/// <summary>
/// Creates and validates the game setup for Boomerang Australia.
/// </summary>
public sealed class AustraliaEditionProvider : IGameEditionProvider
{
    private const int DeckSize = 28;
    private const int RegionCount = 7;
    private const int SitesPerRegion = 4;
    private const int FeaturesPerCard = 2;
    private const int RegionBonusPoints = 3;

    private const int MinPlayers = 2;
    private const int MaxPlayers = 4;
    private const int RoundCount = 4;
    private const int CardsPerPlayer = 7;

    private readonly string _cardFilePath;
    private readonly Random _random;

    public GameEdition Edition => GameEdition.Australia;

    public AustraliaEditionProvider(string cardFilePath, Random? random = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cardFilePath);

        _cardFilePath = cardFilePath;
        _random = random ?? Random.Shared;
    }

    /// <summary>
    /// Loads the Australian cards and creates the game configuration.
    /// </summary>
    public GameSetup CreateGameSetup()
    {
        var loader = new CardLoader();
        var cards = loader.Load(_cardFilePath);

        var collectionValues = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Leaves"] = 1,
            ["Wildflowers"] = 2,
            ["Shells"] = 3,
            ["Souvenirs"] = 5
        };

        var animalPoints = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Kangaroos"] = 3,
            ["Emus"] = 4,
            ["Wombats"] = 5,
            ["Koalas"] = 7,
            ["Platypuses"] = 9
        };

        var activities = new[]
        {
            "Swimming",
            "Bushwalking",
            "Indigenous Culture",
            "Sightseeing"
        };

        var activityPoints = new Dictionary<int, int>
        {
            [0] = 0,
            [1] = 0,
            [2] = 2,
            [3] = 4,
            [4] = 7,
            [5] = 10,
            [6] = 15
        };

        var validFeatures = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["Collection"] = new HashSet<string>(collectionValues.Keys, StringComparer.Ordinal),
            ["Animal"] = new HashSet<string>(animalPoints.Keys, StringComparer.Ordinal),
            ["Activity"] = new HashSet<string>(activities, StringComparer.Ordinal)
        };

        ValidateCards(cards, validFeatures);

        var regionBonuses = cards
            .Select(card => card.RegionId!)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(region => region, _ => RegionBonusPoints, StringComparer.Ordinal);

        IScoringRule[] scoringRules =
        {
            new ThrowCatchDifferenceRule(),
            new MatchingPairsRule("Animals", "Animal", animalPoints),
            new CollectionRule(collectionValues),
            new ActivityRule(activities, activityPoints),
            new RegionBonusRule(cards, regionBonuses),
            new TouristSiteRule()
        };

        var rules = new GameRules(
            edition: Edition,
            minPlayers: MinPlayers,
            maxPlayers: MaxPlayers,
            roundCount: RoundCount,
            cardsPerPlayer: CardsPerPlayer,
            initialPassDirection: PassDirection.Left,
            alternatePassDirection: false,
            scoringRules: scoringRules,
            tieBreakCategories: new[] { ThrowCatchDifferenceRule.CategoryName });

        var deck = new Deck(cards, _random);

        return new GameSetup(rules, deck);
    }

    /// <summary>
    /// Validates the cards against the Australia edition requirements.
    /// </summary>
    private static void ValidateCards(
        IReadOnlyList<Card> cards,
        IReadOnlyDictionary<string, HashSet<string>> validFeatures)
    {
        if (cards.Count != DeckSize)
        {
            throw new InvalidDataException($"Australia requires exactly {DeckSize} cards.");
        }

        foreach (var card in cards)
        {
            if (string.IsNullOrWhiteSpace(card.RegionId))
            {
                throw new InvalidDataException($"Card {card.Id} must belong to a region.");
            }

            if (card.Features.Count != FeaturesPerCard)
            {
                throw new InvalidDataException($"Card {card.Id} must contain exactly {FeaturesPerCard} features.");
            }

            var categories = new HashSet<string>(StringComparer.Ordinal);

            foreach (var feature in card.Features)
            {
                if (!validFeatures.TryGetValue(feature.Category, out var allowedValues))
                {
                    throw new InvalidDataException($"Card {card.Id} has unknown feature category '{feature.Category}'.");
                }

                if (!allowedValues.Contains(feature.Value))
                {
                    throw new InvalidDataException($"Card {card.Id} has invalid feature value '{feature.Value}'.");
                }

                if (!categories.Add(feature.Category))
                {
                    throw new InvalidDataException($"Card {card.Id} contains duplicate feature category '{feature.Category}'.");
                }
            }
        }

        var regions = cards
            .GroupBy(card => card.RegionId!, StringComparer.Ordinal)
            .ToArray();

        if (regions.Length != RegionCount)
        {
            throw new InvalidDataException($"Australia requires exactly {RegionCount} regions.");
        }

        foreach (var region in regions)
        {
            if (region.Count() != SitesPerRegion)
            {
                throw new InvalidDataException($"Region '{region.Key}' must contain exactly {SitesPerRegion} cards.");
            }
        }
    }
}
