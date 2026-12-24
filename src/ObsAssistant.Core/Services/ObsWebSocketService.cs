using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ObsAssistant.Core.Services;

public class ObsWebSocketService : IObsService
{
    private readonly string _host;
    private readonly int _port;
    private readonly string _password;
    private readonly ILogger<ObsWebSocketService> _logger;
    private ClientWebSocket? _ws;
    private bool _isConnected;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _pending = new();
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    public ObsWebSocketService(IOptions<ObsConfig> options, ILogger<ObsWebSocketService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _host = options.Value.Host;
        _port = options.Value.Port;
        _password = options.Value.Password;
        _logger = logger;
    }

    public bool IsConnected => _isConnected;

    public async Task<bool> ConnectAsync()
    {
        if (_isConnected && _ws != null && _ws.State == WebSocketState.Open)
            return true;

        await _connectLock.WaitAsync();
        try
        {
            if (_isConnected && _ws != null && _ws.State == WebSocketState.Open)
                return true;

            await DisposeSocketAsync();

            _logger.LogInformation("Connecting to OBS WebSocket at {Host}:{Port}", _host, _port);
            _ws = new ClientWebSocket();
            _ws.Options.AddSubProtocol("obswebsocket.json");

            var uri = new Uri($"ws://{_host}:{_port}");
            await _ws.ConnectAsync(uri, CancellationToken.None);

            // Hello (op=0)
            var hello = await ReceiveJsonAsync(_ws, CancellationToken.None);
            if (hello.GetProperty("op").GetInt32() != 0)
                throw new Exception("Expected OBS Hello (op=0).");

            var helloD = hello.GetProperty("d");
            int rpcVersion = helloD.GetProperty("rpcVersion").GetInt32();

            string? auth = null;
            if (helloD.TryGetProperty("authentication", out var authObj))
            {
                var challenge = authObj.GetProperty("challenge").GetString()!;
                var salt = authObj.GetProperty("salt").GetString()!;
                auth = CreateObsAuthString(_password, salt, challenge);

            }

            // Identify (op=1)
            var identify = new
            {
                op = 1,
                d = new
                {
                    rpcVersion,
                    authentication = auth,
                    eventSubscriptions = 13u
                }
            };
            await SendJsonAsync(_ws, identify, CancellationToken.None);

            var identified = await ReceiveJsonAsync(_ws, CancellationToken.None);
            if (identified.GetProperty("op").GetInt32() != 2)
                throw new Exception("OBS Identify failed (expected op=2).");

            _isConnected = true;
            _logger.LogInformation("Connected to OBS WebSocket at {Host}:{Port}", _host, _port);

            _ = Task.Run(() => ReceiveLoopAsync(_ws!, CancellationToken.None));

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to OBS WebSocket at {Host}:{Port}", _host, _port);
            _isConnected = false;
            await DisposeSocketAsync();
            return false;
        }
        finally
        {
            _connectLock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        if (_ws == null) return;

        if (_ws.State == WebSocketState.Open)
        {
            await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
        }

        _isConnected = false;
        await DisposeSocketAsync();
    }

    public async Task<IEnumerable<SceneInfo>> GetAvailableScenesAsync()
    {
        var result = await SendRequestAsync("GetAvailableScenes", null);
        if (result.IsSuccess && result.Data is JsonElement data)
        {
            var scenes = new List<SceneInfo>();
            foreach (var scene in data.GetProperty("scenes").EnumerateArray())
            {
                var name = scene.GetProperty("sceneName").GetString() ?? string.Empty;
                var id = scene.TryGetProperty("sceneIndex", out var index)
                    ? index.GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : name;
                scenes.Add(new SceneInfo(name, id));
            }
            return scenes;
        }
        return Enumerable.Empty<SceneInfo>();
    }

    public async Task<bool> SwitchSceneAsync(string sceneName)
    {
        var result = await SendRequestAsync("SetCurrentProgramScene", new { scene = sceneName });
        return result.IsSuccess;
    }

    public async Task<string> GetCurrentSceneAsync()
    {
        var result = await SendRequestAsync("GetCurrentProgramScene", null);
        if (result.IsSuccess && result.Data is JsonElement data)
        {
            return data.GetProperty("currentProgramSceneName").GetString() ?? "Unknown";
        }
        return "Unknown";
    }

    private async Task<(bool IsSuccess, JsonElement? Data)> SendRequestAsync(string requestType, object? requestData)
    {
        if (!await ConnectAsync())
            return (false, null);

        var ws = _ws;
        if (ws is null || ws.State != WebSocketState.Open || !_isConnected)
            return (false, null);

        var requestId = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[requestId] = tcs;

        try
        {
            var payload = new
            {
                op = 6,
                d = new { requestType, requestId, requestData = requestData ?? new { } }
            };

            await _sendLock.WaitAsync();
            try
            {
                await SendJsonAsync(ws, payload, CancellationToken.None);
            }
            finally
            {
                _sendLock.Release();
            }

            using var timeoutCts = new CancellationTokenSource();
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

            var msg = await tcs.Task.WaitAsync(timeoutCts.Token);
            var d = msg.GetProperty("d");
            var status = d.GetProperty("requestStatus");
            if (!status.GetProperty("result").GetBoolean())
            {
                return (false, null);
            }

            return d.TryGetProperty("responseData", out var responseData)
                ? (true, (JsonElement?)responseData)
                : (true, (JsonElement?)d);
        }
        catch (Exception)
        {
            return (false, null);
        }
        finally
        {
            _pending.TryRemove(requestId, out _);
        }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket ws, CancellationToken ct)
    {
        try
        {
            while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var msg = await ReceiveJsonAsync(ws, ct);
                var op = msg.GetProperty("op").GetInt32();

                if (op == 7)
                {
                    var d = msg.GetProperty("d");
                    var requestId = d.GetProperty("requestId").GetString();
                    if (requestId != null && _pending.TryGetValue(requestId, out var tcs))
                    {
                        tcs.TrySetResult(msg);
                    }
                }
            }
        }
        catch (Exception)
        {
            _isConnected = false;
            var pendingSnapshot = _pending.ToArray();
            foreach (var kv in pendingSnapshot)
            {
                kv.Value.TrySetException(new Exception("Connection lost"));
                _pending.TryRemove(kv.Key, out _);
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
                throw new Exception("OBS WebSocket closed");

            ms.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) break;
        }

        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    private static string CreateObsAuthString(string? password, string salt, string challenge)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new Exception("OBS requires authentication but password is empty.");

        var sha = SHA256.HashData(Encoding.UTF8.GetBytes(password + salt));
        var base64Secret = Convert.ToBase64String(sha);

        var sha2 = SHA256.HashData(Encoding.UTF8.GetBytes(base64Secret + challenge));
        return Convert.ToBase64String(sha2);
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeSocketAsync();
        _sendLock.Dispose();
        _connectLock.Dispose();
    }

    private async Task DisposeSocketAsync()
    {
        if (_ws == null) return;

        _isConnected = false;

        try
        {
            _ws.Abort();
            if (_ws.State == WebSocketState.Open)
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
        }
        catch { }

        _ws.Dispose();
        _ws = null;
    }

    public async Task RequestScene(string v)
    {
        await SwitchSceneAsync(v);
    }
}
