using Microsoft.Extensions.Options;
using NSubstitute;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ObsAssistant.IntegrationTests.Tests;

public class MicServiceTests
{
    private readonly IObsService _obsService;
    private readonly AppConfiguration _config;
    private readonly int _listenerPort;

    public MicServiceTests()
    {
        _obsService = Substitute.For<IObsService>();
        _listenerPort = GetAvailableUdpPort();
        _config = new AppConfiguration{
            SourceDirectory = string.Empty,
            OutputDirectory =  string.Empty,
            Obs = new ObsConfig
            {
                Host = "127.0.0.1",
                Port = 4455,
                DefaultScene = "MicOffScene",
                SceneMappings = new Dictionary<string, string>
                {
                    { "LED1", "MicOnScene" }
                },
                NowPlayingVisibleScene = "NowPlaying",
                NowPlayingHiddenScene = "Default"
            },
            Microphone = new MicrophoneConfig
            {
                EventEnabled = true,
                ListenerAddress = "127.0.0.1",
                ListenerPort = _listenerPort,
                EventSuppressionMs = 2000
            }
        };
    }

    [Fact]
    public async Task MicService_ShouldSwitchScene_OnFirstMicrophoneEvent()
    {
        var service = new MicService(_obsService, Options.Create(_config));
        await service.StartAsync();

        try
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
            await SendUdpPacket("127.0.0.1", _listenerPort, "LED1_ON");
            await Task.Delay(100, TestContext.Current.CancellationToken);

            await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
        }
        finally
        {
            await service.StopAsync();
        }
    }

    [Fact]
    public async Task MicService_ShouldSuppressFlapping_DuringSuppressionWindow()
    {
        var service = new MicService(_obsService, Options.Create(_config));
        await service.StartAsync();

        try
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
            await SendUdpPacket("127.0.0.1", _listenerPort, "LED1_ON");
            await Task.Delay(100, TestContext.Current.CancellationToken);
            await SendUdpPacket("127.0.0.1", _listenerPort, "LED1_OFF");
            await Task.Delay(500, TestContext.Current.CancellationToken);
            await SendUdpPacket("127.0.0.1", _listenerPort, "LED1_ON");
            await Task.Delay(2100, TestContext.Current.CancellationToken);

            await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
        }
        finally
        {
            await service.StopAsync();
        }
    }

    private static int GetAvailableUdpPort()
    {
        using var client = new UdpClient(0);
        return ((IPEndPoint)client.Client.LocalEndPoint!).Port;
    }

    private async Task SendUdpPacket(string ip, int port, string message)
    {
        using var client = new UdpClient();
        byte[] data = Encoding.ASCII.GetBytes(message);
        await client.SendAsync(data, data.Length, ip, port);
    }
}
