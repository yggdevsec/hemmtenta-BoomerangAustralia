
using System.Text;
using BoomerangGame.Configuration;
using BoomerangGame.Editions;
using BoomerangGame.Scoring.Rules.Australia;
using BoomerangGame.Scoring.Rules.Shared;
using Xunit;

namespace BoomerangGame.Tests.Editions;

public sealed class AustraliaEditionProviderTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_InvalidFilePath_Throws(string? path)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new AustraliaEditionProvider(path!));
    }

    [Fact]
    public void Edition_ReturnsAustralia()
    {
        var provider = new AustraliaEditionProvider(
            "cards.csv");

        Assert.Equal(GameEdition.Australia, provider.Edition);
    }

    [Fact]
    public void CreateGameSetup_ValidData_CreatesCorrectDeck()
    {
        var setup = LoadSetup(CreateValidLines());

        Assert.Equal(28, setup.Deck.TotalCount);
        Assert.Equal(28, setup.Deck.RemainingCount);
        Assert.Equal(28, setup.Deck.Cards.Count);

        Assert.Equal(
            28,
            setup.Deck.Cards.Select(card => card.Id)
                .Distinct().Count());

        Assert.Equal(
            28,
            setup.Deck.Cards.Select(card => card.SiteId)
                .Distinct().Count());
    }

    [Fact]
    public void CreateGameSetup_ConfiguresAustraliaRules()
    {
        var setup = LoadSetup(CreateValidLines());
        var rules = setup.Rules;

        Assert.Equal(GameEdition.Australia, rules.Edition);
        Assert.Equal(2, rules.MinPlayers);
        Assert.Equal(4, rules.MaxPlayers);
        Assert.Equal(4, rules.RoundCount);
        Assert.Equal(7, rules.CardsPerPlayer);
        Assert.Equal(
            PassDirection.Left,
            rules.InitialPassDirection);
        Assert.False(rules.AlternatePassDirection);

        Assert.Equal(
            new[] { ThrowCatchDifferenceRule.CategoryName },
            rules.TieBreakCategories);
    }

    [Fact]
    public void CreateGameSetup_RegistersExpectedScoringRules()
    {
        var setup = LoadSetup(CreateValidLines());

        Assert.Collection(
            setup.Rules.ScoringRules,
            rule => Assert.IsType<ThrowCatchDifferenceRule>(rule),
            rule => Assert.IsType<MatchingPairsRule>(rule),
            rule => Assert.IsType<CollectionRule>(rule),
            rule => Assert.IsType<ActivityRule>(rule),
            rule => Assert.IsType<RegionBonusRule>(rule),
            rule => Assert.IsType<TouristSiteRule>(rule));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void CreateGameSetup_AcceptsValidPlayerCounts(
        int playerCount)
    {
        var setup = LoadSetup(CreateValidLines());

        var exception = Record.Exception(
            () => setup.Rules.ValidatePlayerCount(playerCount));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void CreateGameSetup_RejectsInvalidPlayerCounts(
        int playerCount)
    {
        var setup = LoadSetup(CreateValidLines());

        Assert.Throws<ArgumentOutOfRangeException>(
            () => setup.Rules.ValidatePlayerCount(playerCount));
    }

    [Fact]
    public void CreateGameSetup_RequiresSevenRegionsWithFourSitesEach()
    {
        var setup = LoadSetup(CreateValidLines());

        var regions = setup.Deck.Cards
            .GroupBy(card => card.RegionId)
            .ToArray();

        Assert.Equal(7, regions.Length);

        Assert.All(regions, region =>
            Assert.Equal(4, region.Count()));
    }

    [Fact]
    public void CreateGameSetup_StoresCardFeatures()
    {
        var setup = LoadSetup(CreateValidLines());

        Assert.All(setup.Deck.Cards, card =>
        {
            Assert.Equal(2, card.Features.Count);

            Assert.Contains(card.Features, feature =>
                feature.Category == "Collection" &&
                feature.Value == "Leaves");

            Assert.Contains(card.Features, feature =>
                feature.Category == "Animal" &&
                feature.Value == "Kangaroos");
        });
    }

    [Fact]
    public void CreateGameSetup_AcceptsCollectionAndActivity()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R1,1,Leaves,,Swimming";

        var setup = LoadSetup(lines);

        var card = setup.Deck.Cards[0];

        Assert.Equal(2, card.Features.Count);

        Assert.Contains(card.Features, feature =>
            feature.Category == "Activity" &&
            feature.Value == "Swimming");
    }

    [Fact]
    public void CreateGameSetup_CreatesIndependentSetups()
    {
        using var file = new TemporaryCardFile(
            CreateValidLines());

        var provider = new AustraliaEditionProvider(
            file.FilePath,
            new Random(12345));

        var first = provider.CreateGameSetup();
        var second = provider.CreateGameSetup();

        Assert.NotSame(first, second);
        Assert.NotSame(first.Deck, second.Deck);
        Assert.NotSame(first.Rules, second.Rules);
    }

    [Fact]
    public void CreateGameSetup_SameRandomSeed_ProducesSameShuffle()
    {
        using var file = new TemporaryCardFile(
            CreateValidLines());

        var first = new AustraliaEditionProvider(
            file.FilePath,
            new Random(12345)).CreateGameSetup();

        var second = new AustraliaEditionProvider(
            file.FilePath,
            new Random(12345)).CreateGameSetup();

        first.Deck.Shuffle();
        second.Deck.Shuffle();

        var firstIds = first.Deck.Deal(28)
            .Select(card => card.Id).ToArray();

        var secondIds = second.Deck.Deal(28)
            .Select(card => card.Id).ToArray();

        Assert.Equal(firstIds, secondIds);
    }

    [Fact]
    public void CreateGameSetup_MissingFile_Throws()
    {
        var path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"missing-{Guid.NewGuid():N}.csv");

        var provider = new AustraliaEditionProvider(path);

        Assert.Throws<FileNotFoundException>(
            () => provider.CreateGameSetup());
    }

    [Theory]
    [InlineData(27)]
    [InlineData(29)]
    public void CreateGameSetup_IncorrectCardCount_Throws(
        int cardCount)
    {
        var lines = CreateValidLines();

        if (cardCount == 27)
        {
            lines.RemoveAt(lines.Count - 1);
        }
        else
        {
            lines.Add("Site 29,S29,R7,29,Leaves,Kangaroos,");
        }

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_MissingRegion_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,,1,Leaves,Kangaroos,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_IncorrectRegionCount_Throws()
    {
        var lines = CreateValidLines();

        for (var index = 25; index <= 28; index++)
        {
            lines[index] = lines[index].Replace(
                ",R7,",
                ",R6,",
                StringComparison.Ordinal);
        }

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_IncorrectSitesPerRegion_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R2,1,Leaves,Kangaroos,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_OneFeature_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R1,1,Leaves,,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_ThreeFeatures_Throws()
    {
        var lines = CreateValidLines();

        lines[1] =
            "Site 1,S1,R1,1,Leaves,Kangaroos,Swimming";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_UnknownFeatureCategory_Throws()
    {
        var lines = CreateValidLines();

        lines[0] =
            "Name,Site,Region,Number,Unknown,Animal,Activity";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_InvalidCollectionValue_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R1,1,Stones,Kangaroos,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_InvalidAnimalValue_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R1,1,Leaves,Tigers,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_InvalidActivityValue_Throws()
    {
        var lines = CreateValidLines();

        lines[1] = "Site 1,S1,R1,1,Leaves,,Running";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    [Fact]
    public void CreateGameSetup_DuplicateSiteId_Throws()
    {
        var lines = CreateValidLines();

        lines[2] = "Site 2,S1,R1,2,Leaves,Kangaroos,";

        Assert.Throws<InvalidDataException>(
            () => LoadSetup(lines));
    }

    private static GameSetup LoadSetup(
        IEnumerable<string> lines)
    {
        using var file = new TemporaryCardFile(lines);

        var provider = new AustraliaEditionProvider(
            file.FilePath,
            new Random(12345));

        return provider.CreateGameSetup();
    }

    private static List<string> CreateValidLines()
    {
        var lines = new List<string>
        {
            "Name,Site,Region,Number,Collection,Animal,Activity"
        };

        for (var id = 1; id <= 28; id++)
        {
            var region = ((id - 1) / 4) + 1;

            lines.Add(
                $"Site {id},S{id},R{region},{id},Leaves,Kangaroos,");
        }

        return lines;
    }

    private sealed class TemporaryCardFile : IDisposable
    {
        public string FilePath { get; }

        public TemporaryCardFile(IEnumerable<string> lines)
        {
            FilePath = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"boomerang-test-{Guid.NewGuid():N}.csv");

            File.WriteAllLines(
                FilePath,
                lines,
                new UTF8Encoding(false));
        }

        public void Dispose()
        {
            File.Delete(FilePath);
        }
    }
}
