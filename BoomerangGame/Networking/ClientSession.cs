
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace BoomerangGame.Networking;

/// <summary>
/// Manages one TCP client connection using newline-delimited JSON.
/// </summary>
public sealed class ClientSession : IAsyncDisposable
{
    private const int MaxMessageBytes = 64 * 1024;
    private const int BufferSize = 4096;

    private static readonly UTF8Encoding Utf8 = new(false, true);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private readonly SemaphoreSlim _readLock = new(1, 1);
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly byte[] _readBuffer = new byte[BufferSize];

    private int _readPosition;
    private int _readLength;

    public ClientSession(TcpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
        _stream = client.GetStream();
    }

    /// <summary>
    /// Sends one JSON message to the connected client.
    /// </summary>
    public async Task SendAsync<T>(
        T message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var payload = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);

        if (payload.Length > MaxMessageBytes)
        {
            throw new InvalidDataException("The outgoing message exceeds the maximum size.");
        }

        var data = new byte[payload.Length + 1];

        Buffer.BlockCopy(payload, 0, data, 0, payload.Length);
        data[^1] = (byte)'\n';

        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            await _stream.WriteAsync(data, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// Receives and deserializes one JSON message.
    /// </summary>
    public async Task<T> ReceiveAsync<T>(
        CancellationToken cancellationToken = default)
    {
        await _readLock.WaitAsync(cancellationToken);

        try
        {
            var payload = await ReadMessageAsync(cancellationToken);
            var json = Utf8.GetString(payload);

            T? message;

            try
            {
                message = JsonSerializer.Deserialize<T>(json, JsonOptions);
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException("The received message contains invalid JSON.", exception);
            }

            if (message is null)
            {
                throw new InvalidDataException("The received JSON message cannot be null.");
            }

            return message;
        }
        finally
        {
            _readLock.Release();
        }
    }

    /// <summary>
    /// Reads a complete newline-delimited message from the TCP stream.
    /// </summary>
    private async Task<byte[]> ReadMessageAsync(
        CancellationToken cancellationToken)
    {
        using var message = new MemoryStream();

        while (true)
        {
            if (_readPosition == _readLength)
            {
                _readLength = await _stream.ReadAsync(_readBuffer, cancellationToken);
                _readPosition = 0;

                if (_readLength == 0)
                {
                    throw new EndOfStreamException("The client disconnected.");
                }
            }

            var newlineIndex = Array.IndexOf(
                _readBuffer,
                (byte)'\n',
                _readPosition,
                _readLength - _readPosition);

            var endPosition = newlineIndex >= 0
                ? newlineIndex
                : _readLength;

            var count = endPosition - _readPosition;

            if (message.Length + count > MaxMessageBytes)
            {
                throw new InvalidDataException("The incoming message exceeds the maximum size.");
            }

            message.Write(_readBuffer, _readPosition, count);
            _readPosition = newlineIndex >= 0
                ? newlineIndex + 1
                : _readLength;

            if (newlineIndex >= 0)
            {
                var payload = message.ToArray();

                if (payload.Length > 0 && payload[^1] == (byte)'\r')
                {
                    Array.Resize(ref payload, payload.Length - 1);
                }

                if (payload.Length == 0)
                {
                    throw new InvalidDataException("The received message is empty.");
                }

                return payload;
            }
        }
    }

    /// <summary>
    /// Closes the connection and releases its resources.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _stream.DisposeAsync();
        _client.Dispose();
        _readLock.Dispose();
        _writeLock.Dispose();
    }
}
