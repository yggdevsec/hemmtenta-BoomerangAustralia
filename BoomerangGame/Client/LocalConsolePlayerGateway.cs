
using BoomerangGame.Communication;
using BoomerangGame.Models;

namespace BoomerangGame.Client;

/// <summary>
/// Handles a human player using the server's console.
/// </summary>
public sealed class LocalConsolePlayerGateway : IPlayerGateway
{
    private readonly int _playerId;

    public LocalConsolePlayerGateway(int playerId)
    {
        if (playerId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerId));
        }

        _playerId = playerId;
    }

    public async Task<int> RequestCardSelectionAsync(
        CardSelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePlayer(request.PlayerId);

        Console.WriteLine();
        Console.WriteLine(request.SelectionType == SelectionType.Throw
            ? "Select your secret Throw card:"
            : "Select a face-up card:");

        PrintCards(request.AvailableCards);

        while (true)
        {
            Console.Write("Enter card ID: ");

            var input = await Console.In.ReadLineAsync(cancellationToken);

            if (input is null)
            {
                throw new EndOfStreamException("Console input was closed.");
            }

            if (int.TryParse(input, out var cardId) &&
                request.AvailableCards.Any(card => card.Id == cardId))
            {
                return cardId;
            }

            Console.WriteLine("Invalid card ID. Try again.");
        }
    }

    public async Task<string?> RequestActivitySelectionAsync(
        ActivitySelectionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePlayer(request.PlayerId);

        var activities = request.AvailableActivities
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .ToArray();

        Console.WriteLine();
        Console.WriteLine("Select an activity:");
        Console.WriteLine("[0] Skip activity scoring");

        for (var index = 0; index < activities.Length; index++)
        {
            Console.WriteLine(
                $"[{index + 1}] {activities[index].Key} - {activities[index].Value} symbols");
        }

        while (true)
        {
            Console.Write("Enter activity number: ");

            var input = await Console.In.ReadLineAsync(cancellationToken);

            if (input is null)
            {
                throw new EndOfStreamException("Console input was closed.");
            }

            if (int.TryParse(input, out var selection) &&
                selection >= 0 &&
                selection <= activities.Length)
            {
                return selection == 0
                    ? null
                    : activities[selection - 1].Key;
            }

            Console.WriteLine("Invalid selection. Try again.");
        }
    }

    public Task SendPlayerUpdateAsync(
        PlayerUpdate update,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        cancellationToken.ThrowIfCancellationRequested();
        ValidatePlayer(update.PlayerId);

        Console.WriteLine();
        Console.WriteLine($"=== Player {_playerId} - Round {update.RoundNumber} ===");

        PrintCards(update.Hand);

        if (update.OwnDraft.Count > 0)
        {
            Console.WriteLine("Your drafted cards:");
            PrintCards(update.OwnDraft);
        }

        foreach (var (playerId, cards) in update.FaceUpCardsByPlayer)
        {
            if (playerId == _playerId || cards.Count == 0)
            {
                continue;
            }

            Console.WriteLine($"Player {playerId} - visible cards:");
            PrintCards(cards);
        }

        if (update.LatestScore is not null &&
            update.Phase is GamePhase.Scoring or GamePhase.Finished)
        {
            Console.WriteLine(
                $"Score: {update.LatestScore.GetTotalScore(_playerId)}");
        }

        return Task.CompletedTask;
    }

    private void ValidatePlayer(int playerId)
    {
        if (playerId != _playerId)
        {
            throw new InvalidOperationException("The gateway belongs to another player.");
        }
    }

    private static void PrintCards(IEnumerable<Card> cards)
    {
        foreach (var card in cards)
        {
            Console.WriteLine(
                $"[{card.Id}] {card.Name} - Site {card.SiteId} - Number {card.Number}");

            foreach (var feature in card.Features)
            {
                Console.WriteLine($"    {feature.Category}: {feature.Value}");
            }
        }
    }
}
