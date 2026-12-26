using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;

namespace ObsAssistant.IntegrationTests.Tests;

public class ObsWebSocketServiceTests
{
    [Fact]
    public async Task ConnectAsync_ReturnsFalse_WhenHelloIsMalformed()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await SendJsonAsync(socket, new { op = 0, d = new { } });
        });
        await using var service = CreateService(server.Port);

        var connected = await service.ConnectAsync();

        Assert.False(connected);
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task RequestsComplete_WhenConnectionIsLost()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await CompleteHandshakeAsync(socket);
            await ReceiveJsonAsync(socket);
            await ReceiveJsonAsync(socket);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Connection lost", CancellationToken.None);
        });
        await using var service = CreateService(server.Port);
        Assert.True(await service.ConnectAsync());

        var requests = await Task.WhenAll(
            service.SwitchSceneAsync("Scene one"),
            service.SwitchSceneAsync("Scene two"))
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.All(requests, Assert.False);
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task RequestsReconnectOnDemand_AfterConnectionLoss()
    {
        await using var server = new LocalObsWebSocketServer(2, async (socket, connectionNumber) =>
        {
            await CompleteHandshakeAsync(socket);
            var request = await ReceiveJsonAsync(socket);
            if (connectionNumber == 0)
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Reconnect", CancellationToken.None);
                return;
            }

            var requestId = request.GetProperty("d").GetProperty("requestId").GetString();
            await SendJsonAsync(socket, new
            {
                op = 7,
                d = new
                {
                    requestId,
                    requestStatus = new { result = true },
                    responseData = new { }
                }
            });
            await ReceiveCloseAsync(socket);
        });
        await using var service = CreateService(server.Port);
        Assert.True(await service.ConnectAsync());

        Assert.False(await service.SwitchSceneAsync("First"));
        Assert.True(await service.SwitchSceneAsync("Second"));
        Assert.True(service.IsConnected);

        await service.DisconnectAsync();
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task ConnectAsync_SendsAuthentication_WhenObsRequiresIt()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await SendJsonAsync(socket, new
            {
                op = 0,
                d = new
                {
                    rpcVersion = 1,
                    authentication = new { challenge = "challenge", salt = "salt" }
                }
            });
            var identify = await ReceiveJsonAsync(socket);
            var authentication = identify.GetProperty("d").GetProperty("authentication").GetString();
            Assert.False(string.IsNullOrWhiteSpace(authentication));
            await SendJsonAsync(socket, new { op = 2, d = new { } });
            await ReceiveCloseAsync(socket);
        });
        await using var service = CreateService(server.Port, "test-password");

        Assert.True(await service.ConnectAsync());
        await service.DisconnectAsync();
        await server.Completion;
    }

    [Fact]
    public async Task ConnectAsync_ReturnsFalse_WhenPasswordIsMissingForAuthentication()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await SendJsonAsync(socket, new
            {
                op = 0,
                d = new
                {
                    rpcVersion = 1,
                    authentication = new { challenge = "challenge", salt = "salt" }
                }
            });
            await Task.Delay(100, TestContext.Current.CancellationToken);
        });
        await using var service = CreateService(server.Port);

        Assert.False(await service.ConnectAsync());
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task ConnectAsync_ReturnsFalse_WhenAuthenticationIsRejected()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await SendJsonAsync(socket, new
            {
                op = 0,
                d = new
                {
                    rpcVersion = 1,
                    authentication = new { challenge = "challenge", salt = "salt" }
                }
            });
            await ReceiveJsonAsync(socket);
            await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "Authentication failed", CancellationToken.None);
        });
        await using var service = CreateService(server.Port, "incorrect-password");

        Assert.False(await service.ConnectAsync());
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task RequestsFail_WhenReceiveLoopGetsMalformedProtocolData()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await CompleteHandshakeAsync(socket);
            await ReceiveJsonAsync(socket);
            await SendJsonAsync(socket, new { op = "not-an-operation", d = new { } });
        });
        await using var service = CreateService(server.Port);
        Assert.True(await service.ConnectAsync());

        Assert.False(await service.SwitchSceneAsync("Scene").WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task ConnectAsync_ReturnsFalse_WhenIdentifyResponseIsMalformed()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await SendHelloAsync(socket);
            await ReceiveJsonAsync(socket);
            await SendJsonAsync(socket, new { op = 4, d = new { } });
        });
        await using var service = CreateService(server.Port);

        Assert.False(await service.ConnectAsync());
        Assert.False(service.IsConnected);
        await server.Completion;
    }

    [Fact]
    public async Task ConnectAsync_ReusesOpenSocket_AndDisconnectStopsIt()
    {
        await using var server = new LocalObsWebSocketServer(1, async (socket, _) =>
        {
            await CompleteHandshakeAsync(socket);
            await ReceiveCloseAsync(socket);
        });
        await using var service = CreateService(server.Port);

        Assert.True(await service.ConnectAsync());
        Assert.True(await service.ConnectAsync());
        Assert.Equal(1, server.AcceptedConnections);

        await service.DisconnectAsync();

        Assert.False(service.IsConnected);
        await server.Completion;
        await service.DisposeAsync();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => service.ConnectAsync());
    }

    private static ObsWebSocketService CreateService(int port, string password = "") => new(
        Options.Create(new ObsConfig { Host = "127.0.0.1", Port = port, Password = password }),
        NullLogger<ObsWebSocketService>.Instance);

    private static Task SendHelloAsync(WebSocket socket) => SendJsonAsync(socket, new
    {
        op = 0,
        d = new { rpcVersion = 1 }
    });

    private static async Task CompleteHandshakeAsync(WebSocket socket)
    {
        await SendHelloAsync(socket);
        var identify = await ReceiveJsonAsync(socket);
        Assert.Equal(1, identify.GetProperty("op").GetInt32());
        await SendJsonAsync(socket, new { op = 2, d = new { } });
    }

    private static async Task SendJsonAsync(WebSocket socket, object message)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private static async Task<JsonElement> ReceiveJsonAsync(WebSocket socket)
    {
        var buffer = new byte[4096];
        using var stream = new MemoryStream();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new WebSocketException("Client closed before sending the expected message.");
            }

            stream.Write(buffer, 0, result.Count);
            if (result.EndOfMessage)
            {
                break;
            }
        }

        using var document = JsonDocument.Parse(stream.ToArray());
        return document.RootElement.Clone();
    }

    private static async Task ReceiveCloseAsync(WebSocket socket)
    {
        var buffer = new byte[4096];
        var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
        if (result.MessageType == WebSocketMessageType.Close)
        {
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
        }
    }

    private sealed class LocalObsWebSocketServer : IAsyncDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Task _serverTask;

        public LocalObsWebSocketServer(int connectionCount, Func<WebSocket, int, Task> handleConnection)
        {
            Port = GetAvailablePort();
            _listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
            _listener.Start();
            _serverTask = RunAsync(connectionCount, handleConnection);
        }

        public int Port { get; }
        public int AcceptedConnections { get; private set; }
        public Task Completion => _serverTask;

        public async ValueTask DisposeAsync()
        {
            _listener.Stop();
            try
            {
                await _serverTask;
            }
            catch (HttpListenerException) when (!_listener.IsListening)
            {
            }
            finally
            {
                _listener.Close();
            }
        }

        private async Task RunAsync(int connectionCount, Func<WebSocket, int, Task> handleConnection)
        {
            for (var index = 0; index < connectionCount; index++)
            {
                var context = await _listener.GetContextAsync();
                var webSocketContext = await context.AcceptWebSocketAsync("obswebsocket.json");
                AcceptedConnections++;
                await handleConnection(webSocketContext.WebSocket, index);
                webSocketContext.WebSocket.Dispose();
            }
        }

        private static int GetAvailablePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
    }
}
