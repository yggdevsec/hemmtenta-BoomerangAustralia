
namespace BoomerangGame.Models;

/// <summary>
/// Represents a card in a Boomerang game edition.
/// </summary>
public sealed class Card
{
    public int Id { get; }
    public string Name { get; }
    public int Number { get; }
    public string SiteId { get; }
    public string? RegionId { get; }
    public IReadOnlyList<CardFeature> Features { get; }

    public Card(
        int id,
        string name,
        int number,
        string siteId,
        string? regionId,
        IEnumerable<CardFeature> features)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Card ID must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (number <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Card number must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(siteId);
        ArgumentNullException.ThrowIfNull(features);

        if (regionId is not null && string.IsNullOrWhiteSpace(regionId))
        {
            throw new ArgumentException("Region ID cannot be empty or whitespace.", nameof(regionId));
        }

        var featureList = features.ToArray();

        if (featureList.Any(feature => feature is null))
        {
            throw new ArgumentException("Features cannot contain null values.", nameof(features));
        }

        Id = id;
        Name = name;
        Number = number;
        SiteId = siteId;
        RegionId = regionId;
        Features = Array.AsReadOnly(featureList);
    }
}
