
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BoomerangGame.Communication;
using BoomerangGame.Models;
using BoomerangGame.Networking;
using Xunit;

namespace BoomerangGame.Tests.Networking;

public sealed class NetworkServiceTests
{
    private const int PlayerId = 1;

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void Constructor_NegativePlayerId_Throws(int playerId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new NetworkService(playerId, null!));
    }

    [Fact]
    public void Constructor_NullSession_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new NetworkService(PlayerId, null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Constructor_InvalidTimeout_Throws(
        int milliseconds)
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new NetworkService(
                PlayerId,
                connection.Session,
                TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public async Task Constructor_ImplementsPlayerGateway()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        Assert.IsAssignableFrom<IPlayerGateway>(
            connection.Service);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_SendsCorrectRequest()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var request = CreateCardRequest();

        var selectionTask =
            connection.Service.RequestCardSelectionAsync(request);

        using var message = await connection.ReadMessageAsync();

        Assert.Equal(
            "cardSelectionRequest",
            message.RootElement.GetProperty("type").GetString());

        var data = message.RootElement.GetProperty("request");

        Assert.Equal(1, data.GetProperty("playerId").GetInt32());
        Assert.Equal(2, data.GetProperty("roundNumber").GetInt32());
        Assert.Equal(
            (int)SelectionType.Throw,
            data.GetProperty("selectionType").GetInt32());

        Assert.Equal(
            3,
            data.GetProperty("availableCards")
                .GetArrayLength());

        await connection.WriteResponseAsync(
            """{"cardId":2}""");

        Assert.Equal(2, await selectionTask);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_ValidSelection_ReturnsCardId()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"cardId":3}""");

        Assert.Equal(3, await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_UnavailableCard_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"cardId":999}""");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_MalformedJson_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"cardId":}""");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_NullResponse_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync("null");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_MissingCardId_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"unknown":2}""");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_NullRequest_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await connection.Service
                .RequestCardSelectionAsync(null!));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_WrongPlayer_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await connection.Service
                .RequestCardSelectionAsync(
                    CreateCardRequest(playerId: 2)));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_Timeout_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync(
                timeout: TimeSpan.FromMilliseconds(300));

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        await Assert.ThrowsAsync<TimeoutException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_Cancelled_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await connection.Service
                .RequestCardSelectionAsync(
                    CreateCardRequest(),
                    cancellation.Token));
    }

    [Fact]
    public async Task RequestCardSelectionAsync_CancelWhileWaiting_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        using var cancellation = new CancellationTokenSource();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest(),
            cancellation.Token);

        using var message = await connection.ReadMessageAsync();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_DisconnectedClient_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestCardSelectionAsync(
            CreateCardRequest());

        using var message = await connection.ReadMessageAsync();

        connection.DisconnectRemote();

        await Assert.ThrowsAsync<EndOfStreamException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestCardSelectionAsync_AfterInvalidResponse_CanRetry()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var firstTask =
            connection.Service.RequestCardSelectionAsync(
                CreateCardRequest());

        using (var message = await connection.ReadMessageAsync())
        {
            await connection.WriteResponseAsync(
                """{"cardId":999}""");
        }

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await firstTask);

        var secondTask =
            connection.Service.RequestCardSelectionAsync(
                CreateCardRequest());

        using (var message = await connection.ReadMessageAsync())
        {
            await connection.WriteResponseAsync(
                """{"cardId":2}""");
        }

        Assert.Equal(2, await secondTask);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_SendsCorrectRequest()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        Assert.Equal(
            "activitySelectionRequest",
            message.RootElement.GetProperty("type").GetString());

        var data = message.RootElement.GetProperty("request");

        Assert.Equal(1, data.GetProperty("playerId").GetInt32());
        Assert.Equal(2, data.GetProperty("roundNumber").GetInt32());

        Assert.Equal(
            3,
            data.GetProperty("availableActivities")
                .GetProperty("Swimming").GetInt32());

        await connection.WriteResponseAsync(
            """{"activityId":"Swimming"}""");

        Assert.Equal("Swimming", await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_ValidSelection_ReturnsActivity()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"activityId":"Bushwalking"}""");

        Assert.Equal("Bushwalking", await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NullSelection_IsAllowed()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"activityId":null}""");

        Assert.Null(await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_UnknownActivity_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"activityId":"Running"}""");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_IsCaseSensitive()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        await connection.WriteResponseAsync(
            """{"activityId":"swimming"}""");

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_NullRequest_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await connection.Service
                .RequestActivitySelectionAsync(null!));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_WrongPlayer_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await connection.Service
                .RequestActivitySelectionAsync(
                    CreateActivityRequest(playerId: 2)));
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_Timeout_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync(
                timeout: TimeSpan.FromMilliseconds(300));

        var task = connection.Service.RequestActivitySelectionAsync(
            CreateActivityRequest());

        using var message = await connection.ReadMessageAsync();

        await Assert.ThrowsAsync<TimeoutException>(
            async () => await task);
    }

    [Fact]
    public async Task RequestActivitySelectionAsync_Cancelled_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await connection.Service
                .RequestActivitySelectionAsync(
                    CreateActivityRequest(),
                    cancellation.Token));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_SendsCorrectMessage()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await connection.Service.SendPlayerUpdateAsync(
            CreatePlayerUpdate());

        using var message = await connection.ReadMessageAsync();

        Assert.Equal(
            "playerUpdate",
            message.RootElement.GetProperty("type").GetString());

        var data = message.RootElement.GetProperty("update");

        Assert.Equal(1, data.GetProperty("playerId").GetInt32());
        Assert.Equal(2, data.GetProperty("roundNumber").GetInt32());

        Assert.Equal(
            (int)GamePhase.Drafting,
            data.GetProperty("phase").GetInt32());

        Assert.Equal(
            2,
            data.GetProperty("hand").GetArrayLength());

        Assert.Equal(
            1,
            data.GetProperty("ownDraft").GetArrayLength());
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_NullUpdate_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () => await connection.Service
                .SendPlayerUpdateAsync(null!));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_WrongPlayer_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await connection.Service
                .SendPlayerUpdateAsync(
                    CreatePlayerUpdate(playerId: 2)));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_Cancelled_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await connection.Service
                .SendPlayerUpdateAsync(
                    CreatePlayerUpdate(),
                    cancellation.Token));
    }

    [Fact]
    public async Task SendPlayerUpdateAsync_OversizedPayload_Throws()
    {
        await using var connection =
            await TestConnection.ConnectAsync();

        var largeCard = new Card(
            1,
            new string('A', 70000),
            1,
            "S1",
            "R1",
            Array.Empty<CardFeature>());

        var update = new PlayerUpdate(
            1,
            2,
            GamePhase.Drafting,
            new[] { largeCard },
            Array.Empty<Card>(),
            new Dictionary<int, IReadOnlyList<Card>>());

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await connection.Service
                .SendPlayerUpdateAsync(update));
    }

    private static CardSelectionRequest CreateCardRequest(
        int playerId = PlayerId)
    {
        return new CardSelectionRequest(
            playerId,
            2,
            SelectionType.Throw,
            new[]
            {
                CreateCard(1),
                CreateCard(2),
                CreateCard(3)
            });
    }

    private static ActivitySelectionRequest CreateActivityRequest(
        int playerId = PlayerId)
    {
        return new ActivitySelectionRequest(
            playerId,
            2,
            new Dictionary<string, int>
            {
                ["Swimming"] = 3,
                ["Bushwalking"] = 2
            });
    }

    private static PlayerUpdate CreatePlayerUpdate(
        int playerId = PlayerId)
    {
        return new PlayerUpdate(
            playerId,
            2,
            GamePhase.Drafting,
            new[] { CreateCard(1), CreateCard(2) },
            new[] { CreateCard(3) },
            new Dictionary<int, IReadOnlyList<Card>>
            {
                [2] = new[] { CreateCard(4) }
            });
    }

    private static Card CreateCard(int id)
    {
        return new Card(
            id,
            $"Test Site {id}",
            1,
            $"Site{id}",
            "Western Australia",
            Array.Empty<CardFeature>());
    }

    private sealed class TestConnection : IAsyncDisposable
    {
        private readonly TcpListener _listener;
        private readonly TcpClient _remote;
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;

        public ClientSession Session { get; }
        public NetworkService Service { get; }

        private TestConnection(
            TcpListener listener,
            TcpClient remote,
            ClientSession session,
            NetworkService service)
        {
            _listener = listener;
            _remote = remote;
            Session = session;
            Service = service;

            var stream = remote.GetStream();

            _reader = new StreamReader(
                stream,
                new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);

            _writer = new StreamWriter(
                stream,
                new UTF8Encoding(false),
                bufferSize: 1024,
                leaveOpen: true)
            {
                AutoFlush = true
            };
        }

        public static async Task<TestConnection> ConnectAsync(
            TimeSpan? timeout = null)
        {
            var listener = new TcpListener(
                IPAddress.Loopback,
                0);

            listener.Start();

            var remote = new TcpClient();

            try
            {
                var endpoint =
                    (IPEndPoint)listener.LocalEndpoint;

                await remote.ConnectAsync(
                    IPAddress.Loopback,
                    endpoint.Port);

                var serverClient =
                    await listener.AcceptTcpClientAsync();

                try
                {
                    var session = new ClientSession(serverClient);

                    var service = new NetworkService(
                        PlayerId,
                        session,
                        timeout);

                    return new TestConnection(
                        listener,
                        remote,
                        session,
                        service);
                }
                catch
                {
                    serverClient.Dispose();
                    throw;
                }
            }
            catch
            {
                remote.Dispose();
                listener.Stop();
                throw;
            }
        }

        public async Task<JsonDocument> ReadMessageAsync()
        {
            var line = await _reader.ReadLineAsync()
                .WaitAsync(TimeSpan.FromSeconds(5));

            Assert.NotNull(line);

            return JsonDocument.Parse(line);
        }

        public async Task WriteResponseAsync(string json)
        {
            await _writer.WriteLineAsync(json);
        }

        public void DisconnectRemote()
        {
            _remote.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            _reader.Dispose();
            _writer.Dispose();

            await Service.DisposeAsync();

            _remote.Dispose();
            _listener.Stop();
        }
    }
}
