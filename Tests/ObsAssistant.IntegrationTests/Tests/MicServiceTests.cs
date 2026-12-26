using Microsoft.Extensions.Options;
using NSubstitute;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using System.Text;

namespace ObsAssistant.IntegrationTests.Tests;

public class MicServiceTests
{
    private readonly IObsService _obsService;
    private readonly AppConfiguration _config;
    private readonly ILogger<MicService> _logger;
    private readonly int _listenerPort;

    public MicServiceTests()
    {
        _obsService = Substitute.For<IObsService>();
        _obsService.SwitchSceneAsync(Arg.Any<string>()).Returns(true);
        _logger = Substitute.For<ILogger<MicService>>();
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
        var service = new MicService(_obsService, Options.Create(_config), _logger);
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
        var service = new MicService(_obsService, Options.Create(_config), _logger);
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

    [Fact]
    public async Task MicService_ShouldSwitchToDefaultScene_OnLedOffEvent()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_OFF");

        await _obsService.Received(1).SwitchSceneAsync(_config.Obs.DefaultScene!);
    }

    [Fact]
    public async Task MicService_ShouldApplyLatestOffState_AtSuppressionExpiration()
    {
        _config.Microphone.EventSuppressionMs = 50;
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_ON");
        await service.ProcessMicEventAsync("LED1_OFF");
        await Task.Delay(100, TestContext.Current.CancellationToken);

        await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
        await _obsService.Received(1).SwitchSceneAsync("MicOffScene");
    }

    [Fact]
    public async Task MicService_ShouldNotSwitch_WhenLatestStateMatchesAppliedState()
    {
        _config.Microphone.EventSuppressionMs = 50;
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_ON");
        await service.ProcessMicEventAsync("LED1_OFF");
        await service.ProcessMicEventAsync("LED1_ON");
        await Task.Delay(100, TestContext.Current.CancellationToken);

        await _obsService.DidNotReceive().SwitchSceneAsync("MicOffScene");
        await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
    }

    [Fact]
    public async Task MicService_ShouldNotExtendSuppression_WhenEventsArriveDuringWindow()
    {
        _config.Microphone.EventSuppressionMs = 100;
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_ON");
        await Task.Delay(60, TestContext.Current.CancellationToken);
        await service.ProcessMicEventAsync("LED1_OFF");
        await Task.Delay(60, TestContext.Current.CancellationToken);

        await _obsService.Received(1).SwitchSceneAsync("MicOffScene");
    }

    [Fact]
    public async Task MicService_ShouldUpdatePhysicalStateWithoutSwitch_WhenDisabled()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);
        await service.SetEventEnabledAsync(false);

        await service.ProcessMicEventAsync("LED1_ON");

        Assert.True(service.IsMicOn);
        await _obsService.DidNotReceive().SwitchSceneAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task MicService_ShouldIgnoreDuplicateAndMalformedMessages()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_ON");
        await service.ProcessMicEventAsync("LED1_ON");
        await service.ProcessMicEventAsync("unknown");
        await service.ProcessMicEventAsync(" LED1_ON");

        await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
    }

    [Fact]
    public async Task MicService_ShouldApplyOnce_AtSuppressionBoundary()
    {
        _config.Microphone.EventSuppressionMs = 30;
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_ON");
        await Task.Delay(60, TestContext.Current.CancellationToken);
        await service.ProcessMicEventAsync("LED1_OFF");

        await _obsService.Received(1).SwitchSceneAsync("MicOffScene");
        await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
    }

    [Fact]
    public async Task MicService_ShouldStartOnce_WhenStartIsRepeated()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.StartAsync();
        var firstTask = service.ListenerTask;
        await service.StartAsync();

        Assert.True(service.IsRunning);
        Assert.Same(firstTask, service.ListenerTask);

        await service.StopAsync();
        Assert.False(service.IsRunning);
        Assert.Null(service.ListenerTask);
    }

    [Fact]
    public async Task MicService_ShouldRestartListener_OnConfiguredPort()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.StartAsync();
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await service.StopAsync();
        await service.StartAsync();

        try
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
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
    public async Task MicService_ShouldWaitForListenerShutdown_WhenStopped()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.StartAsync();
        var listenerTask = service.ListenerTask;
        await service.StopAsync();

        Assert.NotNull(listenerTask);
        Assert.True(listenerTask.IsCompleted);
        Assert.False(service.IsRunning);
    }

    [Fact]
    public async Task MicService_ShouldReportStopped_WhenSocketBindFails()
    {
        using var occupiedSocket = new UdpClient(_listenerPort, AddressFamily.InterNetwork);
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.StartAsync();
        var listenerTask = service.ListenerTask;
        Assert.NotNull(listenerTask);
        await listenerTask;

        Assert.False(service.IsRunning);
        Assert.Null(service.ListenerTask);
    }

    [Fact]
    public async Task MicService_ShouldSerializeConcurrentStateUpdates()
    {
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        var operations = Enumerable.Range(0, 100).Select(index =>
            service.ProcessMicEventAsync(index % 2 == 0 ? "LED1_ON" : "LED1_OFF"));

        await Task.WhenAll(operations);

        Assert.True(service.IsRunning is false);
        Assert.True(service.IsMicOn is false);
    }

    [Fact]
    public async Task MicService_ShouldApplyInitialOffThenLatestOn()
    {
        _config.Microphone.EventSuppressionMs = 50;
        var service = new MicService(_obsService, Options.Create(_config), _logger);

        await service.ProcessMicEventAsync("LED1_OFF");
        await service.ProcessMicEventAsync("LED1_ON");
        await Task.Delay(100, TestContext.Current.CancellationToken);

        await _obsService.Received(1).SwitchSceneAsync("MicOffScene");
        await _obsService.Received(1).SwitchSceneAsync("MicOnScene");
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
