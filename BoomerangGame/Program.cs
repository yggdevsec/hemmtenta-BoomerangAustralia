
using System.Net;
using System.Net.Sockets;
using BoomerangGame.Bots;
using BoomerangGame.Client;
using BoomerangGame.Communication;
using BoomerangGame.Editions;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Networking;

const int HumanPlayerId = 1;
const int BotPlayerCount = 2;

using var cancellationSource = new CancellationTokenSource();

ConsoleCancelEventHandler cancelHandler = (_, args) =>
{
    args.Cancel = true;
    cancellationSource.Cancel();
};

Console.CancelKeyPress += cancelHandler;

try
{
    await RunGameAsync(cancellationSource.Token);
}
catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
{
    Console.WriteLine("Game cancelled.");
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Game error: {exception.Message}");
    Environment.ExitCode = 1;
}
finally
{
    cancellationSource.Cancel();
    Console.CancelKeyPress -= cancelHandler;
}

/// <summary>
/// Creates the game, starts the local client and runs the rounds.
/// </summary>
static async Task RunGameAsync(CancellationToken cancellationToken)
{
    var cardFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "Cards",
        "australia.csv");

    var provider = new AustraliaEditionProvider(cardFilePath);
    var setup = provider.CreateGameSetup();

    var players = new List<Player>
    {
        new(HumanPlayerId, "Human")
    };

    for (var index = 1; index <= BotPlayerCount; index++)
    {
        players.Add(new Player(index + HumanPlayerId, $"Bot {index}"));
    }

    var engine = new GameEngine(setup, players);

    var listener = new TcpListener(IPAddress.Loopback, 0);

    try
    {
        listener.Start();

        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        Console.WriteLine("Starting Boomerang Australia...");
        Console.WriteLine($"Local server listening on port {port}.");

        var client = new GameClient();
        var clientTask = client.RunAsync(
            IPAddress.Loopback,
            port,
            cancellationToken);

        var tcpClient = await listener.AcceptTcpClientAsync(cancellationToken);

        listener.Stop();

        await using var humanGateway = new NetworkService(
            HumanPlayerId,
            new ClientSession(tcpClient));

        var gateways = new Dictionary<int, IPlayerGateway>
        {
            [HumanPlayerId] = humanGateway
        };

        foreach (var player in players.Where(player => player.Id != HumanPlayerId))
        {
            gateways.Add(player.Id, new BotPlayerGateway(player.Id));
        }

        engine.StartGame();

        while (engine.State.Phase != GamePhase.Finished)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Console.WriteLine();
            Console.WriteLine($"Round {engine.State.CurrentRound}");

            await PlayRoundAsync(
                engine,
                gateways,
                cancellationToken);

            engine.CompleteDraft();

            await SendPlayerUpdatesAsync(
                engine,
                gateways,
                cancellationToken);

            var selectedActivities = await RequestActivitiesAsync(
                engine,
                gateways,
                cancellationToken);

            var roundResult = engine.CompleteRound(selectedActivities);

            Console.WriteLine();
            Console.WriteLine("Round completed.");

            foreach (var player in players)
            {
                Console.WriteLine(
                    $"{player.Name}: {roundResult.GetTotalScore(player.Id)} points");
            }

            await SendPlayerUpdatesAsync(
                engine,
                gateways,
                cancellationToken);

            if (engine.State.Phase == GamePhase.Finished)
            {
                break;
            }

            engine.StartNextRound();
        }

        DisplayFinalResult(engine);

        await clientTask;
    }
    finally
    {
        listener.Stop();
    }
}

/// <summary>
/// Runs card selections and passing for one round.
/// </summary>
static async Task PlayRoundAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    CancellationToken cancellationToken)
{
    var cardsPerPlayer = engine.State.Players[0].Hand.Count;
    var selectionCount = cardsPerPlayer - 1;

    for (var selectionIndex = 0; selectionIndex < selectionCount; selectionIndex++)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await SendPlayerUpdatesAsync(
            engine,
            gateways,
            cancellationToken);

        var selectionType = engine.IsThrowSelection
            ? SelectionType.Throw
            : SelectionType.FaceUp;

        var selectionTasks = engine.State.Players.Select(async player =>
        {
            var request = new CardSelectionRequest(
                player.Id,
                engine.State.CurrentRound,
                selectionType,
                player.Hand);

            var cardId = await gateways[player.Id].RequestCardSelectionAsync(
                request,
                cancellationToken);

            return (PlayerId: player.Id, CardId: cardId);
        });

        var selections = await Task.WhenAll(selectionTasks);

        foreach (var selection in selections)
        {
            engine.SelectCard(selection.PlayerId, selection.CardId);
        }

        if (selectionIndex < selectionCount - 1)
        {
            engine.PassHands();
        }
    }
}

/// <summary>
/// Sends each player a view containing only permitted card information.
/// </summary>
static async Task SendPlayerUpdatesAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    CancellationToken cancellationToken)
{
    var revealThrow = engine.State.Phase != GamePhase.Drafting || engine.IsDraftComplete;
    var latestScore = engine.State.ScoreHistory.LastOrDefault();

    foreach (var recipient in engine.State.Players)
    {
        var visibleCards = engine.State.Players.ToDictionary(
            player => player.Id,
            player => (IReadOnlyList<Card>)(revealThrow
                ? player.Draft.ToArray()
                : player.Draft.Skip(1).ToArray()));

        var update = new PlayerUpdate(
            recipient.Id,
            engine.State.CurrentRound,
            engine.State.Phase,
            recipient.Hand,
            recipient.Draft,
            visibleCards,
            latestScore);

        await gateways[recipient.Id].SendPlayerUpdateAsync(
            update,
            cancellationToken);
    }
}

/// <summary>
/// Displays the cumulative scores after the final round.
/// </summary>
static void DisplayFinalResult(GameEngine engine)
{
    var result = engine.FinalResult;

    if (result is null)
    {
        throw new InvalidOperationException("The final score has not been calculated.");
    }

    Console.WriteLine();
    Console.WriteLine("=== FINAL RESULT ===");

    var orderedPlayers = engine.State.Players
        .OrderByDescending(player => result.GetTotalScore(player.Id));

    foreach (var player in orderedPlayers)
    {
        Console.WriteLine(
            $"{player.Name}: {result.GetTotalScore(player.Id)} points");
    }
}


static async Task<IReadOnlyDictionary<int, string?>> RequestActivitiesAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    CancellationToken cancellationToken)
{
    const string ActivityCategory = "Activity";

    var selectionTasks = engine.State.Players.Select(async player =>
    {
        var availableActivities = player.Draft
            .SelectMany(card => card.Features)
            .Where(feature => feature.Category == ActivityCategory)
            .GroupBy(feature => feature.Value, StringComparer.Ordinal)
            .Where(group => !player.UsedActivities.Contains(group.Key))
            .ToDictionary(
                group => group.Key,
                group => group.Count(),
                StringComparer.Ordinal);

        if (availableActivities.Count == 0)
        {
            return (PlayerId: player.Id, ActivityId: (string?)null);
        }

        var request = new ActivitySelectionRequest(
            player.Id,
            engine.State.CurrentRound,
            availableActivities);

        var activityId = await gateways[player.Id].RequestActivitySelectionAsync(
            request,
            cancellationToken);

        return (PlayerId: player.Id, ActivityId: activityId);
    });

    var selections = await Task.WhenAll(selectionTasks);

    return selections.ToDictionary(
        selection => selection.PlayerId,
        selection => selection.ActivityId);
}

