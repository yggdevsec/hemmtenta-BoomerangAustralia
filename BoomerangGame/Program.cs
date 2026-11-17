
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
const int ServerPort = 2048;
const int MinPlayers = 2;
const int MaxPlayers = 4;

using var cancellationSource = new CancellationTokenSource();

ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellationSource.Cancel();
};

Console.CancelKeyPress += cancelHandler;

try
{
    if (args.Length == 1)
    {
        if (!IPAddress.TryParse(args[0], out var serverAddress))
        {
            throw new ArgumentException("Invalid server IP address.");
        }

        Console.WriteLine($"Connecting to {serverAddress}:{ServerPort}...");

        var client = new GameClient();

        await client.RunAsync(
            serverAddress,
            ServerPort,
            cancellationSource.Token);
    }
    else if (args.Length == 2 &&
             int.TryParse(args[0], out var humanPlayers) &&
             int.TryParse(args[1], out var botPlayers) &&
             humanPlayers >= 1 &&
             botPlayers >= 0 &&
             humanPlayers + botPlayers is >= MinPlayers and <= MaxPlayers)
    {
        await RunGameAsync(
            humanPlayers,
            botPlayers,
            cancellationSource.Token);
    }
    else
    {
        Console.WriteLine("Boomerang Australia");
        Console.WriteLine($"Total players must be between {MinPlayers} and {MaxPlayers}.");
        Console.WriteLine("At least one human player is required.");
        Console.WriteLine();
        Console.WriteLine("Server: dotnet run -- numPlayers numBots");
        Console.WriteLine("Client: dotnet run -- IP");
        Environment.ExitCode = 1;
    }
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
/// Creates a game with local, network and bot players.
/// </summary>
static async Task RunGameAsync(
    int humanPlayers,
    int botPlayers,
    CancellationToken cancellationToken)
{
    var cardFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "Cards",
        "australia.csv");

    var provider = new AustraliaEditionProvider(cardFilePath);
    var setup = provider.CreateGameSetup();

    var players = new List<Player>();

    for (var index = 1; index <= humanPlayers; index++)
    {
        players.Add(new Player(index, $"Human {index}"));
    }

    for (var index = 1; index <= botPlayers; index++)
    {
        var playerId = humanPlayers + index;

        players.Add(new Player(playerId, $"Bot {index}"));
    }

    var engine = new GameEngine(setup, players);

    var gateways = new Dictionary<int, IPlayerGateway>
    {
        [HumanPlayerId] = new LocalConsolePlayerGateway(HumanPlayerId)
    };

    var remoteGateways = new List<NetworkService>();

    TcpListener? listener = null;

    try
    {
        Console.WriteLine("=== Boomerang Australia ===");
        Console.WriteLine($"Human players: {humanPlayers}");
        Console.WriteLine($"Bots: {botPlayers}");
        Console.WriteLine($"Total players: {players.Count}");

        if (humanPlayers > 1)
        {
            listener = new TcpListener(IPAddress.Any, ServerPort);
            listener.Start();

            Console.WriteLine();
            Console.WriteLine($"Server listening on port {ServerPort}.");

            for (var playerId = HumanPlayerId + 1;
                 playerId <= humanPlayers;
                 playerId++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                Console.WriteLine(
                    $"Waiting for Human {playerId} to connect...");

                var tcpClient = await listener.AcceptTcpClientAsync(
                    cancellationToken);

                try
                {
                    var gateway = new NetworkService(
                        playerId,
                        new ClientSession(tcpClient));

                    remoteGateways.Add(gateway);
                    gateways.Add(playerId, gateway);
                }
                catch
                {
                    tcpClient.Dispose();
                    throw;
                }

                Console.WriteLine($"Human {playerId} connected.");
            }

            listener.Stop();
            listener = null;
        }

        foreach (var player in players.Skip(humanPlayers))
        {
            gateways.Add(
                player.Id,
                new BotPlayerGateway(player.Id));
        }

        Console.WriteLine();
        Console.WriteLine("All players are ready.");
        Console.WriteLine("Starting game...");

        engine.StartGame();

        while (engine.State.Phase != GamePhase.Finished)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Console.WriteLine();
            Console.WriteLine($"=== Round {engine.State.CurrentRound} ===");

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
    }
    finally
    {
        listener?.Stop();

        foreach (var gateway in remoteGateways)
        {
            await gateway.DisposeAsync();
        }
    }
}

/// <summary>
/// Runs card selection and passing for one round.
/// </summary>
static async Task PlayRoundAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    CancellationToken cancellationToken)
{
    var cardsPerPlayer = engine.State.Players[0].Hand.Count;
    var selectionCount = cardsPerPlayer - 1;

    for (var selectionIndex = 0;
         selectionIndex < selectionCount;
         selectionIndex++)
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
            engine.SelectCard(
                selection.PlayerId,
                selection.CardId);
        }

        if (selectionIndex < selectionCount - 1)
        {
            engine.PassHands();
        }
    }
}

/// <summary>
/// Sends each player only the information they are allowed to see.
/// </summary>
static async Task SendPlayerUpdatesAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    CancellationToken cancellationToken)
{
    var revealThrow = engine.State.Phase != GamePhase.Drafting ||
                      engine.IsDraftComplete;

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
/// Requests an activity selection from each player.
/// </summary>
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
            .GroupBy(
                feature => feature.Value,
                StringComparer.Ordinal)
            .Where(group => !player.UsedActivities.Contains(group.Key))
            .ToDictionary(
                group => group.Key,
                group => group.Count(),
                StringComparer.Ordinal);

        if (availableActivities.Count == 0)
        {
            return (
                PlayerId: player.Id,
                ActivityId: (string?)null);
        }

        var request = new ActivitySelectionRequest(
            player.Id,
            engine.State.CurrentRound,
            availableActivities);

        var activityId = await gateways[player.Id].RequestActivitySelectionAsync(
            request,
            cancellationToken);

        return (
            PlayerId: player.Id,
            ActivityId: activityId);
    });

    var selections = await Task.WhenAll(selectionTasks);

    return selections.ToDictionary(
        selection => selection.PlayerId,
        selection => selection.ActivityId);
}

/// <summary>
/// Displays cumulative scores in ranking order.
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
        .OrderBy(player => result.Ranking[player.Id]);

    foreach (var player in orderedPlayers)
    {
        var rank = result.Ranking[player.Id];

        var total = result.GetTotalScore(player.Id);

        Console.WriteLine(
            $"Rank {rank}: {player.Name} - {total} points");
    }
}
