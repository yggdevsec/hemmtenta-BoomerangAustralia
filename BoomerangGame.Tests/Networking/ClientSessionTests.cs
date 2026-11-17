
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using BoomerangGame.Networking;
using Xunit;

namespace BoomerangGame.Tests.Networking;

public sealed class ClientSessionTests
{
    private const int MaxMessageBytes = 64 * 1024;

    public sealed record TestMessage(int CardId, string Name);

    [Fact]
    public void Constructor_NullClient_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ClientSession(null!));
    }

    [Fact]
    public void Constructor_UnconnectedClient_Throws()
    {
        using var client = new TcpClient();

        Assert.Throws<InvalidOperationException>(
            () => new ClientSession(client));
    }

    [Fact]
    public async Task SendAsync_WritesCamelCaseJsonWithNewline()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await connection.Session.SendAsync(
            new TestMessage(7, "Sydney"));

        var line = await ReadLineAsync(connection);

        using var document = JsonDocument.Parse(line);

        Assert.Equal(
            7,
            document.RootElement.GetProperty("cardId")
                .GetInt32());

        Assert.Equal(
            "Sydney",
            document.RootElement.GetProperty("name")
                .GetString());
    }

    [Fact]
    public async Task SendAsync_PreservesUnicode()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await connection.Session.SendAsync(
            new TestMessage(1, "Åre Älv"));

        var line = await ReadLineAsync(connection);

        var message = JsonSerializer.Deserialize<TestMessage>(
            line,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

        Assert.NotNull(message);
        Assert.Equal("Åre Älv", message.Name);
    }

    [Fact]
    public async Task SendAsync_ConcurrentWrites_ProduceCompleteMessages()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var tasks = Enumerable.Range(1, 10)
            .Select(id => connection.Session.SendAsync(
                new TestMessage(id, $"Site {id}")));

        await Task.WhenAll(tasks);

        using var reader = CreateReader(connection);

        var receivedIds = new List<int>();

        for (var index = 0; index < 10; index++)
        {
            var line = await reader.ReadLineAsync();

            Assert.NotNull(line);

            using var document = JsonDocument.Parse(line);

            receivedIds.Add(
                document.RootElement.GetProperty("cardId")
                    .GetInt32());
        }

        Assert.Equal(
            Enumerable.Range(1, 10),
            receivedIds.OrderBy(id => id));
    }

    [Fact]
    public async Task SendAsync_NullMessage_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => connection.Session.SendAsync<string>(null!));
    }

    [Fact]
    public async Task SendAsync_OversizedMessage_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var message = new TestMessage(
            1,
            new string('A', MaxMessageBytes));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => connection.Session.SendAsync(message));
    }

    [Fact]
    public async Task SendAsync_CancelledToken_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => connection.Session.SendAsync(
                new TestMessage(1, "Sydney"),
                cancellation.Token));
    }

    [Fact]
    public async Task ReceiveAsync_ValidJson_ReturnsObject()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":7,\"name\":\"Sydney\"}\n");

        var message =
            await connection.Session.ReceiveAsync<TestMessage>();

        Assert.Equal(7, message.CardId);
        Assert.Equal("Sydney", message.Name);
    }

    [Fact]
    public async Task ReceiveAsync_PropertyNames_AreCaseInsensitive()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"CARDID\":9,\"NAME\":\"Melbourne\"}\n");

        var message =
            await connection.Session.ReceiveAsync<TestMessage>();

        Assert.Equal(9, message.CardId);
        Assert.Equal("Melbourne", message.Name);
    }

    [Fact]
    public async Task ReceiveAsync_MultipleMessagesInOneWrite()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":1,\"name\":\"First\"}\n" +
            "{\"cardId\":2,\"name\":\"Second\"}\n");

        var first =
            await connection.Session.ReceiveAsync<TestMessage>();

        var second =
            await connection.Session.ReceiveAsync<TestMessage>();

        Assert.Equal(1, first.CardId);
        Assert.Equal("First", first.Name);
        Assert.Equal(2, second.CardId);
        Assert.Equal("Second", second.Name);
    }

    [Fact]
    public async Task ReceiveAsync_MessageSplitAcrossWrites()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":12,\"name\":\"");

        var receiveTask =
            connection.Session.ReceiveAsync<TestMessage>();

        await WriteTextAsync(
            connection,
            "Brisbane\"}\n");

        var message = await receiveTask;

        Assert.Equal(12, message.CardId);
        Assert.Equal("Brisbane", message.Name);
    }

    [Fact]
    public async Task ReceiveAsync_MessageLargerThanBuffer()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var name = new string('A', 12000);

        var json = JsonSerializer.Serialize(
            new TestMessage(3, name));

        var receiveTask =
            connection.Session.ReceiveAsync<TestMessage>();

        await WriteTextAsync(connection, json + "\n");

        var message = await receiveTask;

        Assert.Equal(3, message.CardId);
        Assert.Equal(name, message.Name);
    }

    [Fact]
    public async Task ReceiveAsync_CarriageReturnLineFeed_IsSupported()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":5,\"name\":\"Perth\"}\r\n");

        var message =
            await connection.Session.ReceiveAsync<TestMessage>();

        Assert.Equal(5, message.CardId);
        Assert.Equal("Perth", message.Name);
    }

    [Fact]
    public async Task ReceiveAsync_ExactlyMaximumMessageSize_IsAccepted()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        const string prefix = "{\"cardId\":1,\"name\":\"";
        const string suffix = "\"}";

        var contentLength =
            MaxMessageBytes -
            Encoding.UTF8.GetByteCount(prefix + suffix);

        var json =
            prefix +
            new string('A', contentLength) +
            suffix;

        Assert.Equal(
            MaxMessageBytes,
            Encoding.UTF8.GetByteCount(json));

        var receiveTask =
            connection.Session.ReceiveAsync<TestMessage>();

        await WriteTextAsync(connection, json + "\n");

        var message = await receiveTask;

        Assert.Equal(1, message.CardId);
        Assert.Equal(contentLength, message.Name.Length);
    }

    [Fact]
    public async Task ReceiveAsync_EmptyLine_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(connection, "\n");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_JsonNull_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(connection, "null\n");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_MalformedJson_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":1,\"name\":}\n");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_InvalidPropertyType_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":\"invalid\",\"name\":\"Sydney\"}\n");

        await Assert.ThrowsAsync<InvalidDataException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_InvalidUtf8_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var invalidBytes = new byte[]
        {
            (byte)'"',
            0xFF,
            (byte)'"',
            (byte)'\n'
        };

        await connection.RemoteStream.WriteAsync(invalidBytes);

        await Assert.ThrowsAsync<DecoderFallbackException>(
            () => connection.Session.ReceiveAsync<string>());
    }

    [Fact]
    public async Task ReceiveAsync_OversizedMessage_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var receiveTask =
            connection.Session.ReceiveAsync<string>();

        var oversizedMessage =
            new string('A', MaxMessageBytes + 1) + "\n";

        await WriteTextAsync(
            connection,
            oversizedMessage);

        await Assert.ThrowsAsync<InvalidDataException>(
            async () => await receiveTask);
    }

    [Fact]
    public async Task ReceiveAsync_DisconnectedClient_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        connection.DisconnectRemote();

        await Assert.ThrowsAsync<EndOfStreamException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_DisconnectDuringMessage_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        await WriteTextAsync(
            connection,
            "{\"cardId\":1");

        connection.DisconnectRemote();

        await Assert.ThrowsAsync<EndOfStreamException>(
            () => connection.Session.ReceiveAsync<TestMessage>());
    }

    [Fact]
    public async Task ReceiveAsync_CancelledToken_Throws()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => connection.Session.ReceiveAsync<TestMessage>(
                cancellation.Token));
    }

    [Fact]
    public async Task ReceiveAsync_ConcurrentReads_ReturnDistinctMessages()
    {
        await using var connection =
            await ConnectedClients.ConnectAsync();

        var firstTask =
            connection.Session.ReceiveAsync<TestMessage>();

        var secondTask =
            connection.Session.ReceiveAsync<TestMessage>();

        await WriteTextAsync(
            connection,
            "{\"cardId\":1,\"name\":\"First\"}\n" +
            "{\"cardId\":2,\"name\":\"Second\"}\n");

        var messages = await Task.WhenAll(
            firstTask,
            secondTask);

        Assert.Equal(
            new[] { 1, 2 },
            messages.Select(message => message.CardId)
                .OrderBy(id => id));
    }

    private static async Task WriteTextAsync(
        ConnectedClients connection,
        string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);

        await connection.RemoteStream.WriteAsync(bytes);
    }

    private static StreamReader CreateReader(
        ConnectedClients connection)
    {
        return new StreamReader(
            connection.RemoteStream,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024,
            leaveOpen: true);
    }

    private static async Task<string> ReadLineAsync(
        ConnectedClients connection)
    {
        using var reader = CreateReader(connection);

        var line = await reader.ReadLineAsync();

        Assert.NotNull(line);

        return line;
    }

    private sealed class ConnectedClients : IAsyncDisposable
    {
        private readonly TcpListener _listener;
        private readonly TcpClient _remote;

        public ClientSession Session { get; }

        public NetworkStream RemoteStream => _remote.GetStream();

        private ConnectedClients(
            TcpListener listener,
            TcpClient remote,
            ClientSession session)
        {
            _listener = listener;
            _remote = remote;
            Session = session;
        }

        public static async Task<ConnectedClients> ConnectAsync()
        {
            var listener = new TcpListener(
                IPAddress.Loopback,
                0);

            listener.Start();

            try
            {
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
                        var session = new ClientSession(
                            serverClient);

                        return new ConnectedClients(
                            listener,
                            remote,
                            session);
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
                    throw;
                }
            }
            catch
            {
                listener.Stop();
                throw;
            }
        }

        public void DisconnectRemote()
        {
            _remote.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            await Session.DisposeAsync();

            _remote.Dispose();
            _listener.Stop();
        }
    }
}
