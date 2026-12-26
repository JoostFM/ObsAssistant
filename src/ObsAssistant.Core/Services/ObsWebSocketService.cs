using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ObsAssistant.Core.Services;

public class ObsWebSocketService : IObsService, IAsyncDisposable
{
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(3);
    private readonly string _host;
    private readonly int _port;
    private readonly string _password;
    private readonly ILogger<ObsWebSocketService> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);
    private readonly object _disposeSync = new();
    private Connection? _connection;
    private Task? _lastReceiveLoopTask;
    private Task? _disposeTask;
    private int _disposed;

    public ObsWebSocketService(IOptions<ObsConfig> options, ILogger<ObsWebSocketService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _host = options.Value.Host;
        _port = options.Value.Port;
        _password = options.Value.Password;
        _logger = logger;
    }

    public bool IsConnected
    {
        get
        {
            var connection = Volatile.Read(ref _connection);
            return connection is { IsConnected: true } && connection.Socket.State == WebSocketState.Open;
        }
    }

    public async Task<bool> ConnectAsync()
    {
        ThrowIfDisposed();
        await _connectLock.WaitAsync();
        try
        {
            ThrowIfDisposed();
            var current = Volatile.Read(ref _connection);
            if (current is { IsConnected: true } && current.Socket.State == WebSocketState.Open)
            {
                return true;
            }

            await DisconnectCurrentConnectionAsync();

            using var timeoutCts = new CancellationTokenSource(CloseTimeout);
            var socket = new ClientWebSocket();
            socket.Options.AddSubProtocol("obswebsocket.json");

            try
            {
                _logger.LogInformation("Connecting to OBS WebSocket at {Host}:{Port}", _host, _port);
                await socket.ConnectAsync(new Uri($"ws://{_host}:{_port}"), timeoutCts.Token);

                var hello = await ReceiveJsonAsync(socket, timeoutCts.Token);
                if (hello.GetProperty("op").GetInt32() != 0)
                {
                    throw new InvalidDataException("Expected OBS Hello (op=0).");
                }

                var helloData = hello.GetProperty("d");
                var rpcVersion = helloData.GetProperty("rpcVersion").GetInt32();
                string? authentication = null;
                if (helloData.TryGetProperty("authentication", out var authData))
                {
                    var challenge = authData.GetProperty("challenge").GetString()
                        ?? throw new InvalidDataException("OBS Hello did not include an authentication challenge.");
                    var salt = authData.GetProperty("salt").GetString()
                        ?? throw new InvalidDataException("OBS Hello did not include an authentication salt.");
                    authentication = CreateObsAuthString(_password, salt, challenge);
                }

                var identify = new
                {
                    op = 1,
                    d = new { rpcVersion, authentication, eventSubscriptions = 13u }
                };
                await SendJsonAsync(socket, identify, timeoutCts.Token);

                var identified = await ReceiveJsonAsync(socket, timeoutCts.Token);
                if (identified.GetProperty("op").GetInt32() != 2)
                {
                    throw new InvalidDataException("OBS Identify failed; expected op=2.");
                }

                var connection = new Connection(socket);
                connection.IsConnected = true;
                Volatile.Write(ref _connection, connection);
                connection.ReceiveLoopTask = Task.Run(() => ReceiveLoopAsync(connection));
                Volatile.Write(ref _lastReceiveLoopTask, connection.ReceiveLoopTask);
                _logger.LogInformation("Connected to OBS WebSocket at {Host}:{Port}", _host, _port);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to OBS WebSocket at {Host}:{Port}", _host, _port);
                socket.Abort();
                socket.Dispose();
                return false;
            }
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        ThrowIfDisposed();
        await _connectLock.WaitAsync();
        try
        {
            ThrowIfDisposed();
            await DisconnectCurrentConnectionAsync();
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task<IEnumerable<SceneInfo>> GetAvailableScenesAsync()
    {
        var result = await SendRequestAsync("GetSceneList", null);
        if (result.IsSuccess && result.Data is JsonElement data)
        {
            try
            {
                var scenes = new List<SceneInfo>();
                foreach (var scene in data.GetProperty("scenes").EnumerateArray())
                {
                    var name = scene.GetProperty("sceneName").GetString()
                        ?? throw new InvalidDataException("OBS scene entry did not contain a name.");
                    var id = scene.TryGetProperty("sceneIndex", out var index)
                        ? index.GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture)
                        : name;
                    scenes.Add(new SceneInfo(name, id));
                }

                return scenes;
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
            {
                _logger.LogError(ex, "OBS returned a malformed scene list");
            }
        }

        return Enumerable.Empty<SceneInfo>();
    }

    public async Task<bool> SwitchSceneAsync(string sceneName)
    {
        var result = await SendRequestAsync("SetCurrentProgramScene", new { sceneName });
        return result.IsSuccess;
    }

    public async Task<string> GetCurrentSceneAsync()
    {
        var result = await SendRequestAsync("GetCurrentProgramScene", null);
        if (result.IsSuccess && result.Data is JsonElement data)
        {
            try
            {
                return data.GetProperty("currentProgramSceneName").GetString()
                    ?? throw new InvalidDataException("OBS response did not contain the current scene name.");
            }
            catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
            {
                _logger.LogError(ex, "OBS returned a malformed current-scene response");
            }
        }

        return "Unknown";
    }

    private async Task<(bool IsSuccess, JsonElement? Data)> SendRequestAsync(string requestType, object? requestData)
    {
        if (!await ConnectAsync())
        {
            return (false, null);
        }

        var connection = Volatile.Read(ref _connection);
        if (connection is null || !connection.TryBeginRequest())
        {
            return (false, null);
        }

        var requestId = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.PendingRequests[requestId] = completion;

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(connection.Cancellation.Token);
        timeoutCts.CancelAfter(RequestTimeout);
        try
        {
            var payload = new
            {
                op = 6,
                d = new { requestType, requestId, requestData = requestData ?? new { } }
            };
            await connection.SendJsonAsync(payload, timeoutCts.Token);

            var message = await completion.Task.WaitAsync(timeoutCts.Token);
            var data = message.GetProperty("d");
            var status = data.GetProperty("requestStatus");
            if (!status.GetProperty("result").GetBoolean())
            {
                _logger.LogWarning("OBS rejected request {RequestType}: {Comment}", requestType,
                    status.TryGetProperty("comment", out var comment) ? comment.GetString() : null);
                return (false, null);
            }

            return data.TryGetProperty("responseData", out var responseData)
                ? (true, responseData.Clone())
                : (true, data.Clone());
        }
        catch (OperationCanceledException ex) when (!connection.Cancellation.IsCancellationRequested)
        {
            completion.TrySetCanceled(timeoutCts.Token);
            _logger.LogWarning(ex, "OBS request {RequestType} timed out after {Timeout}", requestType, RequestTimeout);
            return (false, null);
        }
        catch (OperationCanceledException ex)
        {
            completion.TrySetException(new WebSocketException("The OBS WebSocket connection ended while the request was pending.", ex));
            _logger.LogWarning(ex, "OBS request {RequestType} was cancelled because the connection ended", requestType);
            return (false, null);
        }
        catch (WebSocketException ex)
        {
            completion.TrySetException(ex);
            _logger.LogWarning(ex, "OBS WebSocket failed while sending or awaiting {RequestType}", requestType);
            return (false, null);
        }
        catch (ObjectDisposedException ex)
        {
            completion.TrySetException(ex);
            _logger.LogWarning(ex, "OBS WebSocket was disposed while processing {RequestType}", requestType);
            return (false, null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
        {
            _logger.LogError(ex, "OBS returned a malformed response for {RequestType}", requestType);
            return (false, null);
        }
        finally
        {
            connection.PendingRequests.TryRemove(requestId, out _);
            if (completion.Task.IsFaulted)
            {
                _ = completion.Task.Exception;
            }

            timeoutCts.Dispose();
            connection.EndRequest();
        }
    }

    private async Task ReceiveLoopAsync(Connection connection)
    {
        Exception connectionLost = new WebSocketException("The OBS WebSocket connection ended.");
        try
        {
            while (connection.Socket.State == WebSocketState.Open && !connection.Cancellation.IsCancellationRequested)
            {
                var message = await ReceiveJsonAsync(connection.Socket, connection.Cancellation.Token);
                var operation = message.GetProperty("op").GetInt32();
                if (operation != 7)
                {
                    continue;
                }

                var data = message.GetProperty("d");
                var requestId = data.GetProperty("requestId").GetString();
                if (string.IsNullOrEmpty(requestId))
                {
                    throw new InvalidDataException("OBS response did not contain a requestId.");
                }

                if (connection.PendingRequests.TryGetValue(requestId, out var completion))
                {
                    completion.TrySetResult(message);
                }
                else
                {
                    _logger.LogDebug("Ignoring OBS response for unknown request {RequestId}", requestId);
                }
            }
        }
        catch (OperationCanceledException) when (connection.Cancellation.IsCancellationRequested)
        {
            _logger.LogDebug("OBS WebSocket receive loop was cancelled");
        }
        catch (WebSocketException ex) when (connection.Cancellation.IsCancellationRequested)
        {
            connectionLost = ex;
            _logger.LogDebug(ex, "OBS WebSocket receive loop ended during shutdown");
        }
        catch (WebSocketException ex) when (connection.Socket.State is WebSocketState.CloseReceived or WebSocketState.Closed)
        {
            connectionLost = ex;
            _logger.LogInformation("OBS closed the WebSocket connection");
        }
        catch (WebSocketException ex)
        {
            connectionLost = ex;
            _logger.LogWarning(ex, "OBS WebSocket receive loop ended unexpectedly");
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or InvalidOperationException or KeyNotFoundException)
        {
            connectionLost = new InvalidDataException("OBS sent a malformed WebSocket message.", ex);
            _logger.LogError(ex, "OBS WebSocket receive loop received malformed protocol data");
        }
        catch (Exception ex)
        {
            connectionLost = ex;
            _logger.LogError(ex, "Unexpected failure in OBS WebSocket receive loop");
        }
        finally
        {
            connection.IsConnected = false;
            FailPendingRequests(connection, connectionLost);
            if (ReferenceEquals(Interlocked.CompareExchange(ref _connection, null, connection), connection))
            {
                await connection.DisposeOwnedResourcesAsync();
            }
        }
    }

    private static void FailPendingRequests(Connection connection, Exception reason)
    {
        foreach (var request in connection.PendingRequests.ToArray())
        {
            if (connection.PendingRequests.TryRemove(request.Key, out var completion))
            {
                completion.TrySetException(reason);
            }
        }
    }

    private static async Task SendJsonAsync(ClientWebSocket ws, object payload, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct);
    }

    private static async Task<JsonElement> ReceiveJsonAsync(ClientWebSocket ws, CancellationToken ct)
    {
        var buffer = new byte[64 * 1024];
        using var ms = new MemoryStream();

        while (true)
        {
            var result = await ws.ReceiveAsync(buffer, ct);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new WebSocketException(WebSocketError.ConnectionClosedPrematurely, "OBS WebSocket closed the connection.");
            }

            if (result.MessageType != WebSocketMessageType.Text)
            {
                throw new InvalidDataException("OBS WebSocket sent a non-text message.");
            }

            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) break;
        }

        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    private static string CreateObsAuthString(string? password, string salt, string challenge)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("OBS requires authentication but no password is configured.");

        var sha = SHA256.HashData(Encoding.UTF8.GetBytes(password + salt));
        var base64Secret = Convert.ToBase64String(sha);

        var sha2 = SHA256.HashData(Encoding.UTF8.GetBytes(base64Secret + challenge));
        return Convert.ToBase64String(sha2);
    }

    private async Task DisconnectCurrentConnectionAsync()
    {
        var connection = Interlocked.Exchange(ref _connection, null);
        if (connection is null)
        {
            var previousReceiveLoop = Volatile.Read(ref _lastReceiveLoopTask);
            if (previousReceiveLoop is not null)
            {
                await previousReceiveLoop;
            }

            return;
        }

        connection.IsConnected = false;
        FailPendingRequests(connection, new WebSocketException("The OBS WebSocket connection was closed by the application."));

        try
        {
            if (connection.Socket.State == WebSocketState.Open)
            {
                using var closeCts = new CancellationTokenSource(CloseTimeout);
                try
                {
                    await connection.Socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closing", closeCts.Token);
                }
                catch (OperationCanceledException ex)
                {
                    _logger.LogWarning(ex, "Timed out sending the OBS WebSocket close frame");
                }
                catch (Exception ex) when (ex is WebSocketException or ObjectDisposedException or InvalidOperationException)
                {
                    _logger.LogWarning(ex, "Failed to send the OBS WebSocket close frame");
                }
            }

            if (connection.ReceiveLoopTask is not null)
            {
                try
                {
                    await connection.ReceiveLoopTask.WaitAsync(CloseTimeout);
                }
                catch (TimeoutException ex)
                {
                    _logger.LogWarning(ex, "Timed out waiting for the OBS WebSocket receive loop to stop");
                    connection.Cancellation.Cancel();
                    connection.Socket.Abort();
                    try
                    {
                        await connection.ReceiveLoopTask;
                    }
                    catch (Exception receiveException)
                    {
                        _logger.LogError(receiveException, "OBS WebSocket receive loop failed while being stopped");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "OBS WebSocket receive loop failed during disconnect");
                }
            }
        }
        finally
        {
            await connection.DisposeOwnedResourcesAsync();
        }

        _logger.LogInformation("Disconnected from OBS WebSocket");
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
    }

    public ValueTask DisposeAsync()
    {
        lock (_disposeSync)
        {
            _disposeTask ??= DisposeCoreAsync();
            return new ValueTask(_disposeTask);
        }
    }

    private async Task DisposeCoreAsync()
    {
        Interlocked.Exchange(ref _disposed, 1);
        await _connectLock.WaitAsync();
        try
        {
            await DisconnectCurrentConnectionAsync();
        }
        finally
        {
            _connectLock.Release();
            _connectLock.Dispose();
        }
    }

    public async Task RequestScene(string v)
    {
        await SwitchSceneAsync(v);
    }

    private sealed class Connection(ClientWebSocket socket)
    {
        private readonly object _requestSync = new();
        private TaskCompletionSource? _requestsDrained;
        private int _activeRequests;
        private bool _disposeRequested;
        private int _resourcesDisposed;

        public ClientWebSocket Socket { get; } = socket;
        public CancellationTokenSource Cancellation { get; } = new();
        public SemaphoreSlim SendLock { get; } = new(1, 1);
        public ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> PendingRequests { get; } = new();
        public Task? ReceiveLoopTask { get; set; }
        public volatile bool IsConnected;

        public bool TryBeginRequest()
        {
            lock (_requestSync)
            {
                if (_disposeRequested)
                {
                    return false;
                }

                if (_activeRequests++ == 0)
                {
                    _requestsDrained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }

                return true;
            }
        }

        public void EndRequest()
        {
            lock (_requestSync)
            {
                if (--_activeRequests == 0)
                {
                    _requestsDrained?.TrySetResult();
                }
            }
        }

        public async Task SendJsonAsync(object payload, CancellationToken cancellationToken)
        {
            await SendLock.WaitAsync(cancellationToken);
            try
            {
                await ObsWebSocketService.SendJsonAsync(Socket, payload, cancellationToken);
            }
            finally
            {
                SendLock.Release();
            }
        }

        public async Task DisposeOwnedResourcesAsync()
        {
            if (Interlocked.Exchange(ref _resourcesDisposed, 1) != 0)
            {
                return;
            }

            Task? requestsDrained;
            lock (_requestSync)
            {
                _disposeRequested = true;
                requestsDrained = _activeRequests == 0 ? null : _requestsDrained?.Task;
            }

            Cancellation.Cancel();
            Socket.Abort();
            if (requestsDrained is not null)
            {
                await requestsDrained;
            }

            Socket.Dispose();
            SendLock.Dispose();
            Cancellation.Dispose();
        }
    }
}
