
using BoomerangGame.Communication;

namespace BoomerangGame.Networking;

/// <summary>
/// Handles game communication with one network-connected player.
/// </summary>
public sealed class NetworkService : IPlayerGateway, IAsyncDisposable
{
    private const string CardSelectionRequestType = "cardSelectionRequest";
    private const string PlayerUpdateType = "playerUpdate";

    private static readonly TimeSpan DefaultSelectionTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan UpdateTimeout = TimeSpan.FromSeconds(15);

    private const string ActivitySelectionRequestType = "activitySelectionRequest";

    private sealed record ActivitySelectionResponse(string? ActivityId);

    private readonly int _playerId;
    private readonly ClientSession _session;
    private readonly TimeSpan _selectionTimeout;
    private readonly SemaphoreSlim _selectionLock = new(1, 1);

    public NetworkService(
        int playerId,
        ClientSession session,
        TimeSpan? selectionTimeout = null)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId), "Player ID cannot be negative.");
        }

        ArgumentNullException.ThrowIfNull(session);

        var timeout = selectionTimeout ?? DefaultSelectionTimeout;

        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(selectionTimeout), "Selection timeout must be positive.");
        }

        _playerId = playerId;
        _session = session;
        _selectionTimeout = timeout;
    }

    /// <summary>
    /// Requests a card selection from the connected player.
    /// </summary>
    public async Task<int> RequestCardSelectionAsync(
        CardSelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePlayer(request.PlayerId);

        await _selectionLock.WaitAsync(cancellationToken);

        try
        {
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(_selectionTimeout);

            try
            {
                await _session.SendAsync(new
                {
                    Type = CardSelectionRequestType,
                    Request = request
                }, timeoutSource.Token);

                var response = await _session.ReceiveAsync<CardSelectionResponse>(
                    timeoutSource.Token);

                if (!request.AvailableCards.Any(card => card.Id == response.CardId))
                {
                    throw new InvalidDataException($"Player {_playerId} selected an unavailable card.");
                }

                return response.CardId;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Player {_playerId} did not select a card within the allowed time.");
            }
        }
        finally
        {
            _selectionLock.Release();
        }
    }

    /// <summary>
    /// Sends a game update to the connected player.
    /// </summary>
    public async Task SendPlayerUpdateAsync(
        PlayerUpdate update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        ValidatePlayer(update.PlayerId);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(UpdateTimeout);

        try
        {
            await _session.SendAsync(new
            {
                Type = PlayerUpdateType,
                Update = update
            }, timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"Sending an update to player {_playerId} timed out.");
        }
    }

    private void ValidatePlayer(int playerId)
    {
        if (playerId != _playerId)
        {
            throw new InvalidOperationException("The network connection belongs to another player.");
        }
    }

    /// <summary>
    /// Closes the client session and releases resources.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _session.DisposeAsync();
        _selectionLock.Dispose();
    }


    /// <summary>
    /// Requests an activity selection from the connected player.
    /// </summary>
    public async Task<string?> RequestActivitySelectionAsync(
        ActivitySelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePlayer(request.PlayerId);

        await _selectionLock.WaitAsync(cancellationToken);

        try
        {
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(_selectionTimeout);

            try
            {
                await _session.SendAsync(new
                {
                    Type = ActivitySelectionRequestType,
                    Request = request
                }, timeoutSource.Token);

                var response = await _session.ReceiveAsync<ActivitySelectionResponse>(
                    timeoutSource.Token);

                if (response.ActivityId is not null &&
                    !request.AvailableActivities.ContainsKey(response.ActivityId))
                {
                    throw new InvalidDataException("The selected activity is not available.");
                }

                return response.ActivityId;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Player {_playerId} did not select an activity within the allowed time.");
            }
        }
        finally
        {
            _selectionLock.Release();
        }
    }


    private sealed record CardSelectionResponse(int CardId);
}
