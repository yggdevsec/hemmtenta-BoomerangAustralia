
using BoomerangGame.Communication;

namespace BoomerangGame.Bots;

/// <summary>
/// Provides automated card selections for a bot player.
/// </summary>
public sealed class BotPlayerGateway : IPlayerGateway
{
    private readonly int _playerId;
    private readonly Random _random;

    public BotPlayerGateway(int playerId, Random? random = null)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "Player ID cannot be negative.");
        }

        _playerId = playerId;
        _random = random ?? Random.Shared;
    }

    /// <summary>
    /// Selects a random card from the bot's available cards.
    /// </summary>
    public Task<int> RequestCardSelectionAsync(
        CardSelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        ValidatePlayer(request.PlayerId);

        if (request.AvailableCards.Count == 0)
        {
            throw new InvalidOperationException("The bot has no available cards.");
        }

        var index = _random.Next(request.AvailableCards.Count);
        var selectedCard = request.AvailableCards[index];

        return Task.FromResult(selectedCard.Id);
    }

    /// <summary>
    /// Receives a game update without requiring user interaction.
    /// </summary>
    public Task SendPlayerUpdateAsync(
        PlayerUpdate update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        cancellationToken.ThrowIfCancellationRequested();

        ValidatePlayer(update.PlayerId);

        return Task.CompletedTask;
    }

    private void ValidatePlayer(int playerId)
    {
        if (playerId != _playerId)
        {
            throw new InvalidOperationException("The gateway cannot handle another player's requests.");
        }
    }


    /// <summary>
    /// Selects a random available activity or skips activity scoring.
    /// </summary>
    public Task<string?> RequestActivitySelectionAsync(
        ActivitySelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        ValidatePlayer(request.PlayerId);

        var activities = request.AvailableActivities.Keys.ToArray();

        if (activities.Length == 0)
        {
            return Task.FromResult<string?>(null);
        }

        var selection = _random.Next(activities.Length + 1);

        string? activityId = selection == activities.Length
            ? null
            : activities[selection];

        return Task.FromResult(activityId);
    }

}
