
using System.Text;
using BoomerangGame.Data;
using BoomerangGame.Models;
using Xunit;

namespace BoomerangGame.Tests.Data;

public sealed class CardLoaderTests
{
    private const string Header =
        "Name,Site,Region,Number,Animal";

    [Fact]
    public void Load_ValidCsv_ReturnsCards()
    {
        var cards = Load(
            Header,
            "Sydney Opera House,A,NSW,3,Koalas",
            "Bondi Beach,B,NSW,5,Kangaroos");

        Assert.Equal(2, cards.Count);

        Assert.Equal(1, cards[0].Id);
        Assert.Equal("Sydney Opera House", cards[0].Name);
        Assert.Equal("A", cards[0].SiteId);
        Assert.Equal("NSW", cards[0].RegionId);
        Assert.Equal(3, cards[0].Number);

        Assert.Equal(2, cards[1].Id);
        Assert.Equal("Bondi Beach", cards[1].Name);
        Assert.Equal(5, cards[1].Number);
    }

    [Fact]
    public void Load_ValidCsv_LoadsFeatures()
    {
        var cards = Load(
            "Name,Site,Region,Number,Collection,Animal,Activity",
            "Test Site,A,R1,4,Leaves,Kangaroos,Swimming");

        var card = Assert.Single(cards);

        Assert.Equal(3, card.Features.Count);

        Assert.Contains(
            new CardFeature("Collection", "Leaves"),
            card.Features);

        Assert.Contains(
            new CardFeature("Animal", "Kangaroos"),
            card.Features);

        Assert.Contains(
            new CardFeature("Activity", "Swimming"),
            card.Features);
    }

    [Fact]
    public void Load_EmptyFeatureFields_AreIgnored()
    {
        var cards = Load(
            "Name,Site,Region,Number,Collection,Animal,Activity",
            "Test Site,A,R1,4,Leaves,, ");

        var card = Assert.Single(cards);

        Assert.Single(card.Features);
        Assert.Equal("Collection", card.Features[0].Category);
        Assert.Equal("Leaves", card.Features[0].Value);
    }

    [Fact]
    public void Load_OnlyRequiredColumns_AllowsNoFeatures()
    {
        var cards = Load(
            "Name,Site,Region,Number",
            "Test Site,A,R1,4");

        Assert.Empty(Assert.Single(cards).Features);
    }

    [Fact]
    public void Load_EmptyRegion_BecomesNull()
    {
        var cards = Load(
            Header,
            "Test Site,A,,4,Koalas");

        Assert.Null(Assert.Single(cards).RegionId);
    }

    [Fact]
    public void Load_SemicolonDelimiter_IsSupported()
    {
        var cards = Load(
            "Name;Site;Region;Number;Animal",
            "Test Site;A;R1;4;Koalas");

        var card = Assert.Single(cards);

        Assert.Equal("Test Site", card.Name);
        Assert.Equal("A", card.SiteId);
        Assert.Equal("R1", card.RegionId);
        Assert.Equal(4, card.Number);
    }

    [Fact]
    public void Load_CommaInsideQuotedField_IsPreserved()
    {
        var cards = Load(
            Header,
            "\"Great, Ocean Road\",A,R1,4,Koalas");

        Assert.Equal(
            "Great, Ocean Road",
            Assert.Single(cards).Name);
    }

    [Fact]
    public void Load_SemicolonInsideQuotedField_IsPreserved()
    {
        var cards = Load(
            "Name;Site;Region;Number;Animal",
            "\"Great; Ocean Road\";A;R1;4;Koalas");

        Assert.Equal(
            "Great; Ocean Road",
            Assert.Single(cards).Name);
    }

    [Fact]
    public void Load_EscapedQuotes_AreParsed()
    {
        var cards = Load(
            Header,
            "\"Lake \"\"Blue\"\"\",A,R1,4,Koalas");

        Assert.Equal(
            "Lake \"Blue\"",
            Assert.Single(cards).Name);
    }

    [Fact]
    public void Load_TrimsWhitespace()
    {
        var cards = Load(
            Header,
            "  Test Site  , A , R1 , 4 , Koalas ");

        var card = Assert.Single(cards);

        Assert.Equal("Test Site", card.Name);
        Assert.Equal("A", card.SiteId);
        Assert.Equal("R1", card.RegionId);
        Assert.Equal("Koalas", card.Features[0].Value);
    }

    [Fact]
    public void Load_SkipsBlankLinesAndAssignsSequentialIds()
    {
        var cards = Load(
            Header,
            "",
            "First,A,R1,4,Koalas",
            "   ",
            "Second,B,R1,5,Kangaroos");

        Assert.Equal(2, cards.Count);
        Assert.Equal(1, cards[0].Id);
        Assert.Equal(2, cards[1].Id);
    }

    [Fact]
    public void Load_AlternativeColumnNames_AreSupported()
    {
        var cards = Load(
            "Name of the tourist site,SiteId,RegionId,#,Animal",
            "Test Site,A,R1,4,Koalas");

        var card = Assert.Single(cards);

        Assert.Equal("Test Site", card.Name);
        Assert.Equal("A", card.SiteId);
        Assert.Equal("R1", card.RegionId);
        Assert.Equal(4, card.Number);
    }

    [Fact]
    public void Load_RequiredHeaders_AreCaseInsensitive()
    {
        var cards = Load(
            "name,site,region,number,Animal",
            "Test Site,A,R1,4,Koalas");

        Assert.Equal(
            "Test Site",
            Assert.Single(cards).Name);
    }

    [Fact]
    public void Load_ValidUtf8_PreservesUnicodeCharacters()
    {
        var cards = Load(
            Header,
            "Åre Älv,Ä1,R1,4,Koalas");

        var card = Assert.Single(cards);

        Assert.Equal("Åre Älv", card.Name);
        Assert.Equal("Ä1", card.SiteId);
    }

    [Fact]
    public void Load_ReturnedCollection_IsReadOnly()
    {
        var cards = Load(
            Header,
            "Test Site,A,R1,4,Koalas");

        var list = Assert.IsAssignableFrom<IList<Card>>(cards);

        Assert.Throws<NotSupportedException>(
            () => list.Clear());
    }

    [Fact]
    public void Load_SiteIds_AreCaseSensitive()
    {
        var cards = Load(
            Header,
            "First,A,R1,4,Koalas",
            "Second,a,R1,5,Kangaroos");

        Assert.Equal(2, cards.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Load_InvalidFilePath_Throws(string? path)
    {
        var loader = new CardLoader();

        Assert.ThrowsAny<ArgumentException>(
            () => loader.Load(path!));
    }

    [Fact]
    public void Load_FileNotFound_Throws()
    {
        var path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"missing-{Guid.NewGuid():N}.csv");

        var loader = new CardLoader();

        Assert.Throws<FileNotFoundException>(
            () => loader.Load(path));
    }

    [Fact]
    public void Load_EmptyFile_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load());
    }

    [Fact]
    public void Load_HeaderOnly_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(Header));
    }

    [Fact]
    public void Load_OnlyBlankRows_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(Header, "", "   "));
    }

    [Theory]
    [InlineData("Site,Region,Number,Animal")]
    [InlineData("Name,Region,Number,Animal")]
    [InlineData("Name,Site,Number,Animal")]
    [InlineData("Name,Site,Region,Animal")]
    public void Load_MissingRequiredColumn_Throws(
        string header)
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                header,
                "Test Site,A,R1,4,Koalas"));
    }

    [Fact]
    public void Load_DuplicateColumnName_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                "Name,Site,Region,Number,Animal,animal",
                "Test Site,A,R1,4,Koalas,Kangaroos"));
    }

    [Fact]
    public void Load_MultipleAliasesForSameField_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                "Name,SiteName,Site,Region,Number",
                "Test Site,Other Name,A,R1,4"));
    }

    [Fact]
    public void Load_EmptyColumnName_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                "Name,Site,Region,Number, ",
                "Test Site,A,R1,4,Koalas"));
    }

    [Fact]
    public void Load_TooFewColumns_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "Test Site,A,R1,4"));
    }

    [Fact]
    public void Load_TooManyColumns_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "Test Site,A,R1,4,Koalas,Extra"));
    }

    [Fact]
    public void Load_MissingTouristSiteName_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                ",A,R1,4,Koalas"));
    }

    [Fact]
    public void Load_MissingSiteId_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "Test Site,,R1,4,Koalas"));
    }

    [Fact]
    public void Load_DuplicateSiteId_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "First,A,R1,4,Koalas",
                "Second,A,R1,5,Kangaroos"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("2147483648")]
    public void Load_InvalidCardNumber_Throws(
        string number)
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                $"Test Site,A,R1,{number},Koalas"));
    }

    [Fact]
    public void Load_InvalidUtf8_Throws()
    {
        var prefix = Encoding.ASCII.GetBytes(
            Header + "\nTest Site");

        var suffix = Encoding.ASCII.GetBytes(
            ",A,R1,4,Koalas\n");

        var bytes = prefix
            .Concat(new byte[] { 0xFF })
            .Concat(suffix)
            .ToArray();

        using var file = new TemporaryCsvFile(bytes);

        var loader = new CardLoader();

        Assert.Throws<InvalidDataException>(
            () => loader.Load(file.FilePath));
    }

    [Fact]
    public void Load_UnclosedQuotationMark_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "\"Test Site,A,R1,4,Koalas"));
    }

    [Fact]
    public void Load_InvalidTextAfterClosingQuote_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "\"Test Site\"invalid,A,R1,4,Koalas"));
    }

    [Fact]
    public void Load_QuotationMarkInsideUnquotedField_Throws()
    {
        Assert.Throws<InvalidDataException>(
            () => Load(
                Header,
                "Test\"Site,A,R1,4,Koalas"));
    }

    private static IReadOnlyList<Card> Load(
        params string[] lines)
    {
        using var file = new TemporaryCsvFile(lines);

        return new CardLoader().Load(file.FilePath);
    }

    private sealed class TemporaryCsvFile : IDisposable
    {
        public string FilePath { get; }

        public TemporaryCsvFile(params string[] lines)
        {
            FilePath = CreatePath();

            File.WriteAllLines(
                FilePath,
                lines,
                new UTF8Encoding(false));
        }

        public TemporaryCsvFile(byte[] bytes)
        {
            FilePath = CreatePath();
            File.WriteAllBytes(FilePath, bytes);
        }

        public void Dispose()
        {
            File.Delete(FilePath);
        }

        private static string CreatePath()
        {
            return System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"boomerang-loader-{Guid.NewGuid():N}.csv");
        }
    }
}
