
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using BoomerangGame.Networking;
using BoomerangGame.Presentation;

namespace BoomerangGame.Client;

/// <summary>
/// Provides a console interface for a network-connected player.
/// </summary>
public sealed class GameClient
{
    private const string CardSelectionRequestType = "cardSelectionRequest";
    private const string PlayerUpdateType = "playerUpdate";
    private const string ActivitySelectionRequestType = "activitySelectionRequest";

    private readonly IGameOutput _output;

    public GameClient(IGameOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        _output = output;
    }

    /// <summary>
    /// Connects to the game server and processes incoming messages.
    /// </summary>
    public async Task RunAsync(
        IPAddress serverAddress,
        int port,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serverAddress);

        if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort)
        {
            throw new ArgumentOutOfRangeException(nameof(port), "Invalid TCP port.");
        }

        using var client = new TcpClient();

        await client.ConnectAsync(serverAddress, port, cancellationToken);

        await using var session = new ClientSession(client);

        _output.WriteLine("Connected to Boomerang server.");

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var message = await session.ReceiveAsync<JsonElement>(
                    cancellationToken);

                if (message.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException("Invalid server message.");
                }

                var messageType = message.GetProperty("type").GetString();

                switch (messageType)
                {
                    case CardSelectionRequestType:
                        await HandleCardSelectionAsync(
                            session,
                            message.GetProperty("request"),
                            cancellationToken);
                        break;

                    case PlayerUpdateType:
                        var update = message.GetProperty("update");

                        DisplayPlayerUpdate(update);

                        if (update.GetProperty("phase").GetInt32() ==
                            (int)GamePhase.Finished)
                        {
                            return;
                        }

                        break;

                    case ActivitySelectionRequestType:
                        await HandleActivitySelectionAsync(
                            session,
                            message.GetProperty("request"),
                            cancellationToken);
                        break;

                    default:
                        throw new InvalidDataException(
                            $"Unknown message type: {messageType}.");
                }
            }
        }

        catch (EndOfStreamException)
        {
            _output.WriteLine("Disconnected from server.");
        }
        catch (InvalidDataException exception)
        {
            _output.WriteError($"Network error: {exception.Message}");
        }
        catch (IOException exception)
        {
            _output.WriteError($"Network error: {exception.Message}");
        }


    }

    /// <summary>
    /// Displays available cards and sends the selected card ID.
    /// </summary>
    private async Task HandleCardSelectionAsync(
        ClientSession session,
        JsonElement request,
        CancellationToken cancellationToken)
    {
        var selectionType = (SelectionType)request
            .GetProperty("selectionType")
            .GetInt32();

        if (!Enum.IsDefined(selectionType))
        {
            throw new InvalidDataException("Invalid card selection type.");
        }

        var availableCards = request.GetProperty("availableCards");

        if (availableCards.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Available cards must be an array.");
        }

        var cardIds = new HashSet<int>();

        _output.WriteLine("");

        _output.WriteLine(selectionType == SelectionType.Throw
            ? "Select your secret Throw card:"
            : "Select a face-up card:");

        foreach (var card in availableCards.EnumerateArray())
        {
            var cardId = card.GetProperty("id").GetInt32();

            if (!cardIds.Add(cardId))
            {
                throw new InvalidDataException("Duplicate card ID received.");
            }

            DisplayCard(card);
        }

        if (cardIds.Count == 0)
        {
            throw new InvalidDataException("No cards available for selection.");
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _output.Write("Enter card ID: ");

            var input = await Console.In.ReadLineAsync(cancellationToken);

            if (input is null)
            {
                throw new EndOfStreamException("Console input was closed.");
            }

            if (!int.TryParse(
                input,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var cardId))
            {
                _output.WriteError("Enter a valid number.");
                continue;
            }

            if (!cardIds.Contains(cardId))
            {
                _output.WriteError("The selected card is not available.");
                continue;
            }

            await session.SendAsync(
                new { CardId = cardId },
                cancellationToken);

            _output.WriteLine("Card selection sent.");
            return;
        }
    }

    /// <summary>
    /// Displays the player's current game information.
    /// </summary>
    private void DisplayPlayerUpdate(JsonElement update)
    {
        var playerId = update.GetProperty("playerId").GetInt32();
        var roundNumber = update.GetProperty("roundNumber").GetInt32();
        var phase = (GamePhase)update.GetProperty("phase").GetInt32();

        if (!Enum.IsDefined(phase))
        {
            throw new InvalidDataException("Invalid game phase.");
        }

        _output.WriteLine("");
        _output.WriteLine($"Player: {playerId}");
        _output.WriteLine($"Round: {roundNumber}");
        _output.WriteLine($"Phase: {phase}");

        DisplayCards("Your hand", update.GetProperty("hand"));
        DisplayCards("Your drafted cards", update.GetProperty("ownDraft"));

        var faceUpCards = update.GetProperty("faceUpCardsByPlayer");

        if (faceUpCards.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Face-up cards must be an object.");
        }

        foreach (var player in faceUpCards.EnumerateObject())
        {
            DisplayCards(
                $"Player {player.Name} - face-up cards",
                player.Value);
        }

        if (update.TryGetProperty("latestScore", out var latestScore) &&
            latestScore.ValueKind != JsonValueKind.Null)
        {
            DisplayScore(latestScore, playerId);
        }
    }

    private void DisplayCards(string title, JsonElement cards)
    {
        if (cards.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Card collection must be an array.");
        }

        _output.WriteLine("");
        _output.WriteLine($"{title}:");

        if (cards.GetArrayLength() == 0)
        {
            _output.WriteLine("No cards.");
            return;
        }

        foreach (var card in cards.EnumerateArray())
        {
            DisplayCard(card);
        }
    }

    private void DisplayCard(JsonElement card)
    {
        var id = card.GetProperty("id").GetInt32();
        var name = card.GetProperty("name").GetString();
        var number = card.GetProperty("number").GetInt32();
        var siteId = card.GetProperty("siteId").GetString();

        _output.WriteLine(
            $"  [{id}] {name} - Site {siteId} - Number {number}");

        var features = card.GetProperty("features");

        foreach (var feature in features.EnumerateArray())
        {
            var category = feature.GetProperty("category").GetString();
            var value = feature.GetProperty("value").GetString();

            _output.WriteLine(
                $"      {category}: {value}");
        }
    }

    private void DisplayScore(JsonElement score, int playerId)
    {
        _output.WriteLine("");
        _output.WriteLine("Latest score:");

        var key = playerId.ToString(CultureInfo.InvariantCulture);
        var total = 0;

        foreach (var propertyName in new[]
        {
            "categoryScores",
            "awardedBonuses"
        })
        {
            var scoresByPlayer = score.GetProperty(propertyName);

            if (!scoresByPlayer.TryGetProperty(key, out var playerScores))
            {
                continue;
            }

            foreach (var category in playerScores.EnumerateObject())
            {
                var points = category.Value.GetInt32();
                total = checked(total + points);

                _output.WriteLine($"  {category.Name}: {points}");
            }
        }

        _output.WriteLine($"Total: {total}");
    }

    /// <summary>
    /// Displays available activities and sends the player's selection.
    /// </summary>
    private async Task HandleActivitySelectionAsync(
        ClientSession session,
        JsonElement request,
        CancellationToken cancellationToken)
    {
        var availableActivities = request.GetProperty("availableActivities");

        if (availableActivities.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException(
                "Available activities must be an object.");
        }

        var activities = new List<(string Id, int Count)>();

        foreach (var activity in availableActivities.EnumerateObject())
        {
            var count = activity.Value.GetInt32();

            if (string.IsNullOrWhiteSpace(activity.Name) || count <= 0)
            {
                throw new InvalidDataException(
                    "Invalid activity information.");
            }

            activities.Add((activity.Name, count));
        }

        activities.Sort((first, second) =>
            StringComparer.Ordinal.Compare(first.Id, second.Id));

        _output.WriteLine("");
        _output.WriteLine("Select an activity to score:");
        _output.WriteLine("[0] Skip activity scoring");

        for (var index = 0; index < activities.Count; index++)
        {
            var activity = activities[index];

            _output.WriteLine(
                $"[{index + 1}] {activity.Id} - {activity.Count} symbols");
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _output.Write("Enter activity number: ");

            var input = await Console.In.ReadLineAsync(cancellationToken);

            if (input is null)
            {
                throw new EndOfStreamException("Console input was closed.");
            }

            if (!int.TryParse(input, out var selection) ||
                selection < 0 ||
                selection > activities.Count)
            {
                _output.WriteError("Enter a valid activity number.");
                continue;
            }

            string? activityId = selection == 0
                ? null
                : activities[selection - 1].Id;

            await session.SendAsync(
                new { ActivityId = activityId },
                cancellationToken);

            _output.WriteLine(activityId is null
                ? "Activity scoring skipped."
                : $"Selected activity: {activityId}");

            return;
        }
    }
}
