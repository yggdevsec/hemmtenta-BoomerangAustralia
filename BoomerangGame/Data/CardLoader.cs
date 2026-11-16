
using System.Globalization;
using System.Text;
using BoomerangGame.Models;

namespace BoomerangGame.Data;

/// <summary>
/// Loads cards and their edition-specific features from a UTF-8 CSV file.
/// </summary>
public sealed class CardLoader
{
    public IReadOnlyList<Card> Load(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Card data file was not found.", filePath);
        }

        string[] lines;

        try
        {
            lines = File.ReadAllLines(filePath, new UTF8Encoding(false, true));
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("Card data must use UTF-8 encoding.", exception);
        }

        if (lines.Length == 0)
        {
            throw new InvalidDataException("Card data file is empty.");
        }

        var delimiter = DetectDelimiter(lines[0]);
        var headers = ParseFields(lines[0], delimiter, 1);

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < headers.Count; index++)
        {
            var header = headers[index];

            if (string.IsNullOrWhiteSpace(header))
            {
                throw new InvalidDataException("CSV column names cannot be empty.");
            }

            if (!columns.TryAdd(header, index))
            {
                throw new InvalidDataException($"Duplicate CSV column '{header}'.");
            }
        }

        var nameIndex = FindRequiredColumn(
            columns, "Name", "Name of the tourist site", "SiteName");

        var siteIndex = FindRequiredColumn(
            columns, "Site", "SiteId");

        var regionIndex = FindRequiredColumn(
            columns, "Region", "RegionId");

        var numberIndex = FindRequiredColumn(
            columns, "#", "Number");

        var standardColumns = new HashSet<int>
        {
            nameIndex,
            siteIndex,
            regionIndex,
            numberIndex
        };

        var featureColumns = columns
            .Where(column => !standardColumns.Contains(column.Value))
            .Select(column => (Category: headers[column.Value], Index: column.Value))
            .ToArray();

        var cards = new List<Card>();
        var siteIds = new HashSet<string>(StringComparer.Ordinal);

        for (var lineIndex = 1; lineIndex < lines.Length; lineIndex++)
        {
            var lineNumber = lineIndex + 1;

            if (string.IsNullOrWhiteSpace(lines[lineIndex]))
            {
                continue;
            }

            var fields = ParseFields(lines[lineIndex], delimiter, lineNumber);

            if (fields.Count != headers.Count)
            {
                throw new InvalidDataException($"Line {lineNumber}: Expected {headers.Count} columns, found {fields.Count}.");
            }

            if (string.IsNullOrWhiteSpace(fields[nameIndex]))
            {
                throw new InvalidDataException($"Line {lineNumber}: Tourist site name is required.");
            }

            var siteId = fields[siteIndex];
            var regionId = string.IsNullOrWhiteSpace(fields[regionIndex])
                ? null
                : fields[regionIndex];

            if (string.IsNullOrWhiteSpace(siteId))
            {
                throw new InvalidDataException($"Line {lineNumber}: Site ID is required.");
            }

            if (!siteIds.Add(siteId))
            {
                throw new InvalidDataException($"Line {lineNumber}: Duplicate site ID '{siteId}'.");
            }

            if (!int.TryParse(fields[numberIndex], NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) || number <= 0)
            {
                throw new InvalidDataException($"Line {lineNumber}: Card number must be a positive integer.");
            }

            var features = new List<CardFeature>();

            foreach (var (category, index) in featureColumns)
            {
                var value = fields[index];

                if (!string.IsNullOrWhiteSpace(value))
                {
                    features.Add(new CardFeature(category, value));
                }
            }

            cards.Add(new Card(
                cards.Count + 1,
                fields[nameIndex],
                number,
                siteId,
                regionId,
                features));
            }

        if (cards.Count == 0)
        {
            throw new InvalidDataException("No cards were found.");
        }

        return cards.AsReadOnly();
    }

    private static int FindRequiredColumn(
        IReadOnlyDictionary<string, int> columns,
        params string[] names)
    {
        var matches = names
            .Where(columns.ContainsKey)
            .ToArray();

        if (matches.Length == 0)
        {
            throw new InvalidDataException($"Missing required CSV column: {names[0]}.");
        }

        if (matches.Length > 1)
        {
            throw new InvalidDataException($"Multiple columns represent the same field: {string.Join(", ", matches)}.");
        }

        return columns[matches[0]];
    }

    private static char DetectDelimiter(string header)
    {
        var commaColumns = ParseFields(header, ',', 1);
        var semicolonColumns = ParseFields(header, ';', 1);

        return semicolonColumns.Count > commaColumns.Count ? ';' : ',';
    }

    private static List<string> ParseFields(
        string line,
        char delimiter,
        int lineNumber)
    {
        var fields = new List<string>();
        var value = new StringBuilder();
        var insideQuotes = false;
        var closedQuote = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];

            if (insideQuotes)
            {
                if (character == '"')
                {
                    if (index + 1 < line.Length && line[index + 1] == '"')
                    {
                        value.Append('"');
                        index++;
                    }
                    else
                    {
                        insideQuotes = false;
                        closedQuote = true;
                    }
                }
                else
                {
                    value.Append(character);
                }
            }
            else if (closedQuote)
            {
                if (character == delimiter)
                {
                    fields.Add(value.ToString().Trim());
                    value.Clear();
                    closedQuote = false;
                }
                else if (!char.IsWhiteSpace(character))
                {
                    throw new InvalidDataException($"Line {lineNumber}: Invalid characters after a quoted field.");
                }
            }
            else if (character == delimiter)
            {
                fields.Add(value.ToString().Trim());
                value.Clear();
            }
            else if (character == '"')
            {
                if (value.ToString().Trim().Length > 0)
                {
                    throw new InvalidDataException($"Line {lineNumber}: Invalid quotation mark.");
                }

                value.Clear();
                insideQuotes = true;
            }
            else
            {
                value.Append(character);
            }
        }

        if (insideQuotes)
        {
            throw new InvalidDataException($"Line {lineNumber}: Unclosed quotation mark.");
        }

        fields.Add(value.ToString().Trim());

        return fields;
    }
}
