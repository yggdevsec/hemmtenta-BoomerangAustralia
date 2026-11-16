
namespace BoomerangGame.Communication;

/// <summary>
/// Defines communication with a human player or a bot.
/// </summary>
public interface IPlayerGateway
{
    Task<int> RequestCardSelectionAsync(
        CardSelectionRequest request,
        CancellationToken cancellationToken = default);

    Task<string?> RequestActivitySelectionAsync(
        ActivitySelectionRequest request,
        CancellationToken cancellationToken = default);

    Task SendPlayerUpdateAsync(
        PlayerUpdate update,
        CancellationToken cancellationToken = default);
}
