
using System.Net;
using System.Net.Sockets;
using BoomerangGame.Bots;
using BoomerangGame.Client;
using BoomerangGame.Communication;
using BoomerangGame.Editions;
using BoomerangGame.Engine;
using BoomerangGame.Models;
using BoomerangGame.Networking;
using BoomerangGame.Presentation;

const int HumanPlayerId = 1;
const int ServerPort = 2048;
const int MinPlayers = 2;
const int MaxPlayers = 4;

IGameOutput output = new ConsoleOutput();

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

        output.WriteLine($"Connecting to {serverAddress}:{ServerPort}...");

        var client = new GameClient(output);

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
            output,
            cancellationSource.Token);
    }
    else
    {
        output.WriteError(
            $"Total players must be between {MinPlayers} and {MaxPlayers}.");

        output.WriteError("At least one human player is required.");

        output.WriteLine("");
        output.WriteLine("Boomerang Australia");
        output.WriteLine("Server: dotnet run -- numPlayers numBots");
        output.WriteLine("Client: dotnet run -- IP");

        Environment.ExitCode = 1;
    }
}
catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
{
    output.WriteLine("Game cancelled.");
}
catch (Exception exception)
{
    output.WriteError($"Game error: {exception.Message}");
    Environment.ExitCode = 1;
}
finally
{
    cancellationSource.Cancel();
    Console.CancelKeyPress -= cancelHandler;
}

/// <summary>
/// Sets up the game and coordinates player connections and rounds.
/// </summary>
static async Task RunGameAsync(
    int humanPlayers,
    int botPlayers,
    IGameOutput output,
    CancellationToken cancellationToken)
{
    ArgumentNullException.ThrowIfNull(output);

    var cardFilePath = Path.Combine(
        AppContext.BaseDirectory,
        "Data",
        "Cards",
        "australia.csv");

    var provider = new AustraliaEditionProvider(cardFilePath);
    var setup = provider.CreateGameSetup();

    var players = CreatePlayers(humanPlayers, botPlayers);
    var engine = new GameEngine(setup, players);

    var gateways = new Dictionary<int, IPlayerGateway>
    {
        [HumanPlayerId] = new LocalConsolePlayerGateway(
            HumanPlayerId,
            output)
    };

    var remoteGateways = new List<NetworkService>();

    try
    {
        output.WriteLine("=== Boomerang Australia ===");
        output.WriteLine($"Human players: {humanPlayers}");
        output.WriteLine($"Bots: {botPlayers}");
        output.WriteLine($"Total players: {players.Count}");

        await ConnectRemotePlayersAsync(
            humanPlayers,
            gateways,
            remoteGateways,
            output,
            cancellationToken);

        foreach (var player in players.Skip(humanPlayers))
        {
            gateways.Add(
                player.Id,
                new BotPlayerGateway(player.Id));
        }

        output.WriteLine("");
        output.WriteLine("All players are ready.");
        output.WriteLine("Starting game...");

        await RunGameRoundsAsync(
            engine,
            gateways,
            output,
            cancellationToken);
    }
    finally
    {
        foreach (var gateway in remoteGateways)
        {
            await gateway.DisposeAsync();
        }
    }
}

/// <summary>
/// Creates human players first, followed by bots.
/// </summary>
static List<Player> CreatePlayers(
    int humanPlayers,
    int botPlayers)
{
    var players = new List<Player>(humanPlayers + botPlayers);

    for (var index = 1; index <= humanPlayers; index++)
    {
        players.Add(new Player(index, $"Human {index}"));
    }

    for (var index = 1; index <= botPlayers; index++)
    {
        var playerId = humanPlayers + index;

        players.Add(new Player(playerId, $"Bot {index}"));
    }

    return players;
}

/// <summary>
/// Waits for additional human players to connect over TCP.
/// </summary>
static async Task ConnectRemotePlayersAsync(
    int humanPlayers,
    IDictionary<int, IPlayerGateway> gateways,
    ICollection<NetworkService> remoteGateways,
    IGameOutput output,
    CancellationToken cancellationToken)
{
    if (humanPlayers == 1)
    {
        return;
    }

    var listener = new TcpListener(IPAddress.Any, ServerPort);

    try
    {
        listener.Start();

        output.WriteLine("");
        output.WriteLine($"Server listening on port {ServerPort}.");

        for (var playerId = HumanPlayerId + 1;
             playerId <= humanPlayers;
             playerId++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            output.WriteLine(
                $"Waiting for Human {playerId} to connect...");

            var tcpClient = await listener.AcceptTcpClientAsync(
                cancellationToken);

            try
            {
                var gateway = new NetworkService(
                    playerId,
                    new ClientSession(tcpClient));

                gateways.Add(playerId, gateway);
                remoteGateways.Add(gateway);
            }
            catch
            {
                tcpClient.Dispose();
                throw;
            }

            output.WriteLine($"Human {playerId} connected.");
        }
    }
    finally
    {
        listener.Stop();
    }
}

/// <summary>
/// Starts the game and advances through its rounds.
/// </summary>
static async Task RunGameRoundsAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    IGameOutput output,
    CancellationToken cancellationToken)
{
    engine.StartGame();

    while (engine.State.Phase != GamePhase.Finished)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await PlayGameRoundAsync(
            engine,
            gateways,
            output,
            cancellationToken);

        if (engine.State.Phase != GamePhase.Finished)
        {
            engine.StartNextRound();
        }
    }

    DisplayFinalResult(engine, output);
}

/// <summary>
/// Performs drafting, activity selection and scoring for a complete round.
/// </summary>
static async Task PlayGameRoundAsync(
    GameEngine engine,
    IReadOnlyDictionary<int, IPlayerGateway> gateways,
    IGameOutput output,
    CancellationToken cancellationToken)
{
    output.WriteLine("");
    output.WriteLine($"=== Round {engine.State.CurrentRound} ===");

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

    output.WriteLine("");
    output.WriteLine("Round completed.");

    foreach (var player in engine.State.Players)
    {
        output.WriteLine(
            $"{player.Name}: {roundResult.GetTotalScore(player.Id)} points");
    }

    await SendPlayerUpdatesAsync(
        engine,
        gateways,
        cancellationToken);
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

            var cardId = await gateways[player.Id]
                .RequestCardSelectionAsync(
                    request,
                    cancellationToken);

            return (
                PlayerId: player.Id,
                CardId: cardId);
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
    var revealThrow =
        engine.State.Phase != GamePhase.Drafting ||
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

        var activityId = await gateways[player.Id]
            .RequestActivitySelectionAsync(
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
static void DisplayFinalResult(
    GameEngine engine,
    IGameOutput output)
{
    ArgumentNullException.ThrowIfNull(output);

    var result = engine.FinalResult;

    if (result is null)
    {
        throw new InvalidOperationException("The final score has not been calculated.");
    }

    output.WriteLine("");
    output.WriteLine("=== FINAL RESULT ===");

    var orderedPlayers = engine.State.Players
        .OrderBy(player => result.Ranking[player.Id]);

    foreach (var player in orderedPlayers)
    {
        var rank = result.Ranking[player.Id];
        var total = result.GetTotalScore(player.Id);

        output.WriteLine(
            $"Rank {rank}: {player.Name} - {total} points");
    }
}
