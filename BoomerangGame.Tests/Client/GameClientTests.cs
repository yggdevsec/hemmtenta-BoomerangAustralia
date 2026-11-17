
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BoomerangGame.Client;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using BoomerangGame.Networking;
using BoomerangGame.Presentation;
using BoomerangGame.Scoring;
using Xunit;

namespace BoomerangGame.Tests.Client;

[CollectionDefinition("GameClientConsole", DisableParallelization = true)]
public sealed class GameClientConsoleCollection
{
}

[Collection("GameClientConsole")]
public sealed class GameClientTests
{
    [Fact]
    public void Constructor_NullOutput_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new GameClient(null!));
    }

    [Fact]
    public async Task RunAsync_NullAddress_Throws()
    {
        var client = new GameClient(new TestGameOutput());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => client.RunAsync(null!, 12345));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(65536)]
    public async Task RunAsync_InvalidPort_Throws(int port)
    {
        var client = new GameClient(new TestGameOutput());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.RunAsync(IPAddress.Loopback, port));
    }

    [Fact]
    public async Task RunAsync_ConnectsToServer()
    {
        await using var server = await TestServer.StartAsync();

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Connected to Boomerang server."));
    }

    [Fact]
    public async Task RunAsync_ServerDisconnects_ReportsDisconnection()
    {
        await using var server = await TestServer.StartAsync();

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Disconnected from server."));
    }

    [Fact]
    public async Task RunAsync_PlayerUpdate_DisplaysGameInformation()
    {
        await using var server = await TestServer.StartAsync();

        var update = CreatePlayerUpdate();

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = update
        });

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(server.Output.Contains("Player: 1"));
        Assert.True(server.Output.Contains("Round: 2"));
        Assert.True(server.Output.Contains("Phase: Drafting"));
        Assert.True(server.Output.Contains("Your hand:"));
        Assert.True(server.Output.Contains("Your drafted cards:"));
        Assert.True(server.Output.Contains("Player 2 - face-up cards"));
        Assert.True(server.Output.Contains("Test Site 1"));
    }

    [Fact]
    public async Task RunAsync_PlayerUpdate_DisplaysCardFeatures()
    {
        await using var server = await TestServer.StartAsync();

        var update = CreatePlayerUpdate();

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = update
        });

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Animal: Kangaroos"));
    }

    [Fact]
    public async Task RunAsync_EmptyCollections_DisplaysNoCards()
    {
        await using var server = await TestServer.StartAsync();

        var update = new PlayerUpdate(
            1,
            2,
            GamePhase.Drafting,
            Array.Empty<Card>(),
            Array.Empty<Card>(),
            new Dictionary<int, IReadOnlyList<Card>>());

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = update
        });

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(server.Output.Contains("No cards."));
    }

    [Fact]
    public async Task RunAsync_LatestScore_DisplaysTotal()
    {
        await using var server = await TestServer.StartAsync();

        var update = new PlayerUpdate(
            1,
            2,
            GamePhase.Scoring,
            Array.Empty<Card>(),
            Array.Empty<Card>(),
            new Dictionary<int, IReadOnlyList<Card>>(),
            CreateScoreResult());

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = update
        });

        await server.CloseConnectionAsync();
        await server.WaitForClientAsync();

        Assert.True(server.Output.Contains("Latest score:"));
        Assert.True(server.Output.Contains("Collections: 4"));
        Assert.True(server.Output.Contains("ThrowCatch: 3"));
        Assert.True(server.Output.Contains("RegionBonus: 3"));
        Assert.True(server.Output.Contains("Total: 10"));
    }

    [Fact]
    public async Task RunAsync_FinishedGame_StopsClient()
    {
        await using var server = await TestServer.StartAsync();

        var update = new PlayerUpdate(
            1,
            4,
            GamePhase.Finished,
            Array.Empty<Card>(),
            Array.Empty<Card>(),
            new Dictionary<int, IReadOnlyList<Card>>());

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = update
        });

        await server.WaitForClientAsync();

        Assert.True(server.Output.Contains("Phase: Finished"));
        Assert.False(
            server.Output.Contains("Disconnected from server."));
    }

    [Fact]
    public async Task RunAsync_UnknownMessageType_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "unknownMessage"
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains(
                "Unknown message type: unknownMessage"));
    }

    [Fact]
    public async Task RunAsync_MalformedJson_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendRawAsync(
            "{\"type\":invalid}\n");

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Network error:"));
    }

    [Fact]
    public async Task RunAsync_InvalidGamePhase_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "playerUpdate",
            Update = new
            {
                PlayerId = 1,
                RoundNumber = 2,
                Phase = 999
            }
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Invalid game phase."));
    }

    [Fact]
    public async Task RunAsync_ThrowSelection_SendsSelectedCard()
    {
        await WithConsoleInputAsync("2\n", async () =>
        {
            await using var server = await TestServer.StartAsync();

            await server.SendAsync(new
            {
                Type = "cardSelectionRequest",
                Request = CreateCardRequest(SelectionType.Throw)
            });

            var response = await server.ReceiveAsync();

            Assert.Equal(
                2,
                response.GetProperty("cardId").GetInt32());

            await server.CloseConnectionAsync();
            await server.WaitForClientAsync();

            Assert.True(
                server.Output.Contains(
                    "Select your secret Throw card:"));

            Assert.True(
                server.Output.Contains("Card selection sent."));
        });
    }

    [Fact]
    public async Task RunAsync_FaceUpSelection_SendsSelectedCard()
    {
        await WithConsoleInputAsync("3\n", async () =>
        {
            await using var server = await TestServer.StartAsync();

            await server.SendAsync(new
            {
                Type = "cardSelectionRequest",
                Request = CreateCardRequest(SelectionType.FaceUp)
            });

            var response = await server.ReceiveAsync();

            Assert.Equal(
                3,
                response.GetProperty("cardId").GetInt32());

            await server.CloseConnectionAsync();
            await server.WaitForClientAsync();

            Assert.True(
                server.Output.Contains("Select a face-up card:"));
        });
    }

    [Fact]
    public async Task RunAsync_InvalidCardInput_RetriesUntilValid()
    {
        await WithConsoleInputAsync(
            "abc\n999\n2\n",
            async () =>
            {
                await using var server =
                    await TestServer.StartAsync();

                await server.SendAsync(new
                {
                    Type = "cardSelectionRequest",
                    Request = CreateCardRequest(SelectionType.Throw)
                });

                var response = await server.ReceiveAsync();

                Assert.Equal(
                    2,
                    response.GetProperty("cardId").GetInt32());

                await server.CloseConnectionAsync();
                await server.WaitForClientAsync();

                Assert.True(
                    server.Output.Contains("Enter a valid number."));

                Assert.True(
                    server.Output.Contains(
                        "The selected card is not available."));
            });
    }

    [Fact]
    public async Task RunAsync_ClosedConsoleInput_ReportsDisconnection()
    {
        await WithConsoleInputAsync("", async () =>
        {
            await using var server = await TestServer.StartAsync();

            await server.SendAsync(new
            {
                Type = "cardSelectionRequest",
                Request = CreateCardRequest(SelectionType.Throw)
            });

            await server.WaitForClientAsync();

            Assert.True(
                server.Output.Contains("Disconnected from server."));
        });
    }

    [Fact]
    public async Task RunAsync_InvalidSelectionType_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "cardSelectionRequest",
            Request = new
            {
                SelectionType = 999,
                AvailableCards = CreateCards(1, 3)
            }
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Invalid card selection type."));
    }

    [Fact]
    public async Task RunAsync_DuplicateCardIds_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "cardSelectionRequest",
            Request = new
            {
                SelectionType = 0,
                AvailableCards = new[]
                {
                    CreateCard(1),
                    CreateCard(1)
                }
            }
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains("Duplicate card ID received."));
    }

    [Fact]
    public async Task RunAsync_NoAvailableCards_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "cardSelectionRequest",
            Request = new
            {
                SelectionType = 0,
                AvailableCards = Array.Empty<Card>()
            }
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains(
                "No cards available for selection."));
    }

    [Fact]
    public async Task RunAsync_ActivitySelection_SendsSelectedActivity()
    {
        await WithConsoleInputAsync("1\n", async () =>
        {
            await using var server = await TestServer.StartAsync();

            await server.SendAsync(new
            {
                Type = "activitySelectionRequest",
                Request = CreateActivityRequest()
            });

            var response = await server.ReceiveAsync();

            Assert.Equal(
                "Bushwalking",
                response.GetProperty("activityId").GetString());

            await server.CloseConnectionAsync();
            await server.WaitForClientAsync();

            Assert.True(
                server.Output.Contains(
                    "Selected activity: Bushwalking"));
        });
    }

    [Fact]
    public async Task RunAsync_ActivitySelection_CanSkip()
    {
        await WithConsoleInputAsync("0\n", async () =>
        {
            await using var server = await TestServer.StartAsync();

            await server.SendAsync(new
            {
                Type = "activitySelectionRequest",
                Request = CreateActivityRequest()
            });

            var response = await server.ReceiveAsync();

            Assert.Equal(
                JsonValueKind.Null,
                response.GetProperty("activityId").ValueKind);

            await server.CloseConnectionAsync();
            await server.WaitForClientAsync();

            Assert.True(
                server.Output.Contains("Activity scoring skipped."));
        });
    }

    [Fact]
    public async Task RunAsync_InvalidActivityInput_Retries()
    {
        await WithConsoleInputAsync(
            "abc\n3\n1\n",
            async () =>
            {
                await using var server =
                    await TestServer.StartAsync();

                await server.SendAsync(new
                {
                    Type = "activitySelectionRequest",
                    Request = CreateActivityRequest()
                });

                var response = await server.ReceiveAsync();

                Assert.Equal(
                    "Bushwalking",
                    response.GetProperty("activityId").GetString());

                await server.CloseConnectionAsync();
                await server.WaitForClientAsync();

                Assert.True(
                    server.Output.Contains(
                        "Enter a valid activity number."));
            });
    }

    [Fact]
    public async Task RunAsync_InvalidActivityInformation_ReportsError()
    {
        await using var server = await TestServer.StartAsync();

        await server.SendAsync(new
        {
            Type = "activitySelectionRequest",
            Request = new
            {
                AvailableActivities = new Dictionary<string, int>
                {
                    ["Swimming"] = 0
                }
            }
        });

        await server.WaitForClientAsync();

        Assert.True(
            server.Output.Contains(
                "Invalid activity information."));
    }

    [Fact]
    public async Task RunAsync_Cancellation_StopsClient()
    {
        using var cancellation = new CancellationTokenSource();

        await using var server =
            await TestServer.StartAsync(cancellation.Token);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => server.WaitForClientAsync());
    }

    private static async Task WithConsoleInputAsync(
        string input,
        Func<Task> action)
    {
        var previousInput = Console.In;

        try
        {
            Console.SetIn(new StringReader(input));

            await action();
        }
        finally
        {
            Console.SetIn(previousInput);
        }
    }

    private static CardSelectionRequest CreateCardRequest(
        SelectionType selectionType)
    {
        return new CardSelectionRequest(
            1,
            2,
            selectionType,
            CreateCards(1, 3));
    }

    private static ActivitySelectionRequest CreateActivityRequest()
    {
        return new ActivitySelectionRequest(
            1,
            2,
            new Dictionary<string, int>
            {
                ["Swimming"] = 3,
                ["Bushwalking"] = 2
            });
    }

    private static PlayerUpdate CreatePlayerUpdate()
    {
        return new PlayerUpdate(
            1,
            2,
            GamePhase.Drafting,
            CreateCards(1, 2),
            CreateCards(3, 1),
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [2] = CreateCards(4, 1)
            });
    }

    private static ScoreResult CreateScoreResult()
    {
        var scores =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["Collections"] = 4,
                    ["ThrowCatch"] = 3
                }
            };

        var bonuses =
            new Dictionary<int, IReadOnlyDictionary<string, int>>
            {
                [1] = new Dictionary<string, int>
                {
                    ["RegionBonus"] = 3
                }
            };

        return new ScoreResult(
            2,
            ScoringPhase.Round,
            scores,
            bonuses);
    }

    private static Card[] CreateCards(
        int firstId,
        int count)
    {
        return Enumerable.Range(firstId, count)
            .Select(CreateCard)
            .ToArray();
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            new[]
            {
                new CardFeature("Animal", "Kangaroos")
            });
    }

    private sealed class TestGameOutput : IGameOutput
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public void Write(string message)
        {
            _messages.Enqueue(message);
        }

        public void WriteLine(string message)
        {
            _messages.Enqueue(message);
        }

        public void WriteError(string message)
        {
            _messages.Enqueue(message);
        }

        public bool Contains(string text)
        {
            return _messages.Any(message =>
                message.Contains(text, StringComparison.Ordinal));
        }
    }

    private sealed class TestServer : IAsyncDisposable
    {
        private readonly TcpListener _listener;
        private readonly TcpClient _serverClient;
        private bool _sessionClosed;

        public ClientSession Session { get; }
        public TestGameOutput Output { get; }
        public Task ClientTask { get; }

        private TestServer(
            TcpListener listener,
            TcpClient serverClient,
            ClientSession session,
            TestGameOutput output,
            Task clientTask)
        {
            _listener = listener;
            _serverClient = serverClient;
            Session = session;
            Output = output;
            ClientTask = clientTask;
        }

        public static async Task<TestServer> StartAsync(
            CancellationToken cancellationToken = default)
        {
            var listener = new TcpListener(
                IPAddress.Loopback,
                0);

            listener.Start();

            try
            {
                var endpoint =
                    (IPEndPoint)listener.LocalEndpoint;

                var output = new TestGameOutput();
                var client = new GameClient(output);

                var clientTask = client.RunAsync(
                    IPAddress.Loopback,
                    endpoint.Port,
                    cancellationToken);

                var serverClient = await listener
                    .AcceptTcpClientAsync()
                    .WaitAsync(TimeSpan.FromSeconds(5));

                var session = new ClientSession(serverClient);

                return new TestServer(
                    listener,
                    serverClient,
                    session,
                    output,
                    clientTask);
            }
            catch
            {
                listener.Stop();
                throw;
            }
        }

        public async Task SendAsync<T>(T message)
        {
            await Session.SendAsync(message);
        }

        public async Task SendRawAsync(string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);

            await _serverClient.GetStream()
                .WriteAsync(bytes);
        }

        public Task<JsonElement> ReceiveAsync()
        {
            return Session.ReceiveAsync<JsonElement>()
                .WaitAsync(TimeSpan.FromSeconds(5));
        }

        public async Task CloseConnectionAsync()
        {
            if (_sessionClosed)
            {
                return;
            }

            await Session.DisposeAsync();
            _sessionClosed = true;
        }

        public Task WaitForClientAsync()
        {
            return ClientTask.WaitAsync(TimeSpan.FromSeconds(5));
        }

        public async ValueTask DisposeAsync()
        {
            await CloseConnectionAsync();
            _listener.Stop();
        }
    }
}
