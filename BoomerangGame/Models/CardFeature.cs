
namespace BoomerangGame.Models;

/// <summary>
/// Represents a category and value used to describe a card feature.
/// </summary>
public sealed record CardFeature
{
    public string Category { get; }
    public string Value { get; }

    public CardFeature(string category, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        Category = category;
        Value = value;
    }
}
