using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Services
{
    public class MicService : IMicService
    {
        private readonly IObsService _obsService;
        private readonly MicrophoneConfig _microphone;
        private readonly ILogger<MicService> _logger;
        private readonly SemaphoreSlim _stateSemaphore = new(1, 1);
        private readonly SemaphoreSlim _lifecycleSemaphore = new(1, 1);
        private readonly string _defaultScene;
        private readonly Dictionary<string, string> _sceneMappings;

        private bool _isRunning;
        private CancellationTokenSource? _cts;
        private Task? _listenerTask;
        private CancellationTokenSource? _suppressionCts;
        private Task? _suppressionTask;

        private bool _isMicOn;
        private bool _hasObservedMicState;
        private bool _lastAppliedValue;
        private bool _hasAppliedMicState;
        private string _lastObservedMicId = string.Empty;
        private bool _suppressionOpen;
        private long _suppressionDeadlineTicks;

        public bool IsMicOn
        {
            get
            {
                _stateSemaphore.Wait();
                try
                {
                    return _isMicOn;
                }
                finally
                {
                    _stateSemaphore.Release();
                }
            }
        }

        public int SuppressionMs => _microphone.EventSuppressionMs;

        public bool IsRunning
        {
            get
            {
                _stateSemaphore.Wait();
                try
                {
                    return _isRunning;
                }
                finally
                {
                    _stateSemaphore.Release();
                }
            }
        }

        public Task? ListenerTask
        {
            get
            {
                _stateSemaphore.Wait();
                try
                {
                    return _listenerTask;
                }
                finally
                {
                    _stateSemaphore.Release();
                }
            }
        }

        public MicService(IObsService obsService, IOptions<AppConfiguration> options, ILogger<MicService> logger)
        {
            ArgumentNullException.ThrowIfNull(obsService);
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(logger);

            var config = options.Value;
            _obsService = obsService;
            _microphone = config.Microphone;
            _defaultScene = config.Obs.DefaultScene ?? throw new ArgumentNullException(nameof(config.Obs.DefaultScene));
            _sceneMappings = config.Obs.SceneMappings;
            _logger = logger;
        }

        public async Task StartAsync()
        {
            await _lifecycleSemaphore.WaitAsync();
            try
            {
                await _stateSemaphore.WaitAsync();
                try
                {
                    if (_isRunning)
                    {
                        return;
                    }

                    var cts = new CancellationTokenSource();
                    _cts = cts;
                    _isRunning = true;
                    _listenerTask = Task.Run(() => RunUdpListener(cts));
                }
                finally
                {
                    _stateSemaphore.Release();
                }
            }
            finally
            {
                _lifecycleSemaphore.Release();
            }
        }

        public async Task StopAsync()
        {
            await _lifecycleSemaphore.WaitAsync();
            try
            {
                CancellationTokenSource? listenerCts;
                Task? listenerTask;
                CancellationTokenSource? suppressionCts;
                Task? suppressionTask;

                await _stateSemaphore.WaitAsync();
                try
                {
                    listenerCts = _cts;
                    listenerTask = _listenerTask;
                    suppressionCts = _suppressionCts;
                    suppressionTask = _suppressionTask;
                    _isRunning = false;
                    _cts = null;
                    _listenerTask = null;
                    _suppressionCts = null;
                    _suppressionTask = null;
                    _suppressionOpen = false;
                    _suppressionDeadlineTicks = 0;
                }
                finally
                {
                    _stateSemaphore.Release();
                }

                listenerCts?.Cancel();
                suppressionCts?.Cancel();

                if (listenerTask is not null)
                {
                    await listenerTask;
                }

                if (suppressionTask is not null)
                {
                    try
                    {
                        await suppressionTask;
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }

                listenerCts?.Dispose();
                suppressionCts?.Dispose();
            }
            finally
            {
                _lifecycleSemaphore.Release();
            }
        }

        public async Task SetEventEnabledAsync(bool enabled)
        {
            Task? suppressionTask;
            CancellationTokenSource? suppressionCts;

            await _stateSemaphore.WaitAsync();
            try
            {
                _microphone.EventEnabled = enabled;
                suppressionTask = _suppressionTask;
                suppressionCts = _suppressionCts;
                if (!enabled)
                {
                    _suppressionOpen = false;
                    _suppressionDeadlineTicks = 0;
                    _suppressionCts = null;
                    _suppressionTask = null;
                }
            }
            finally
            {
                _stateSemaphore.Release();
            }

            if (!enabled)
            {
                suppressionCts?.Cancel();
                if (suppressionTask is not null)
                {
                    try
                    {
                        await suppressionTask;
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }

                suppressionCts?.Dispose();
            }
        }

        private async Task RunUdpListener(CancellationTokenSource cts)
        {
            UdpClient? udpClient = null;

            try
            {
                udpClient = CreateUdpClient();

                while (!cts.IsCancellationRequested)
                {
                    var result = await udpClient.ReceiveAsync(cts.Token);
                    var message = Encoding.UTF8.GetString(result.Buffer);
                    await ProcessMicEventAsync(message);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UDP listener failed on port {Port}", _microphone.ListenerPort);
            }
            finally
            {
                udpClient?.Dispose();

                await _stateSemaphore.WaitAsync();
                try
                {
                    if (ReferenceEquals(_cts, cts))
                    {
                        _isRunning = false;
                        _cts = null;
                        _listenerTask = null;
                    }
                }
                finally
                {
                    _stateSemaphore.Release();
                }

                cts.Dispose();
            }
        }

        private UdpClient CreateUdpClient()
        {
            if (!string.IsNullOrWhiteSpace(_microphone.ListenerAddress) && _microphone.ListenerAddress != "0.0.0.0")
            {
                var addressFamily = IPAddress.TryParse(_microphone.ListenerAddress, out var ip) && ip.AddressFamily == AddressFamily.InterNetworkV6
                    ? AddressFamily.InterNetworkV6
                    : AddressFamily.InterNetwork;
                return new UdpClient(_microphone.ListenerPort, addressFamily);
            }

            return new UdpClient(_microphone.ListenerPort);
        }

        internal async Task ProcessMicEventAsync(string message)
        {
            if (!TryParseMicMessage(message, out var id, out var currentlyOn))
            {
                _logger.LogWarning("Ignoring malformed or unknown UDP microphone message {Message}", message);
                return;
            }

            _logger.LogInformation("Received valid microphone message {Message}", message);

            await _stateSemaphore.WaitAsync();
            try
            {
                _isMicOn = currentlyOn;
                _hasObservedMicState = true;
                _lastObservedMicId = id;

                if (!_microphone.EventEnabled)
                {
                    return;
                }

                var now = Stopwatch.GetTimestamp();
                var outsideSuppressionWindow = !_suppressionOpen || now >= _suppressionDeadlineTicks;
                if (!outsideSuppressionWindow)
                {
                    return;
                }

                _suppressionOpen = false;
                _suppressionDeadlineTicks = 0;

                if (_hasAppliedMicState && currentlyOn == _lastAppliedValue)
                {
                    return;
                }

                if (await ApplySceneChangeAsync(currentlyOn, id))
                {
                    await OpenSuppressionWindowAsync();
                }
            }
            finally
            {
                _stateSemaphore.Release();
            }
        }

        private static bool TryParseMicMessage(string message, out string id, out bool currentlyOn)
        {
            id = string.Empty;
            currentlyOn = false;

            if (string.IsNullOrWhiteSpace(message) || message != message.Trim())
            {
                return false;
            }

            var separatorIndex = message.LastIndexOf('_');
            if (separatorIndex <= 0 || separatorIndex == message.Length - 1)
            {
                return false;
            }

            id = message[..separatorIndex];
            var suffix = message[(separatorIndex + 1)..];
            if (suffix is "ON")
            {
                currentlyOn = true;
                return id.All(char.IsLetterOrDigit);
            }

            if (suffix is "OFF")
            {
                currentlyOn = false;
                return id.All(char.IsLetterOrDigit);
            }

            return false;
        }

        private Task OpenSuppressionWindowAsync()
        {
            var previousCts = _suppressionCts;
            previousCts?.Cancel();
            previousCts?.Dispose();

            var durationMs = Math.Max(0, _microphone.EventSuppressionMs);
            var frequency = Stopwatch.Frequency;
            var durationTicks = durationMs <= 0
                ? 0
                : (long)((double)durationMs * frequency / 1000d);

            _suppressionOpen = true;
            _suppressionDeadlineTicks = Stopwatch.GetTimestamp() + durationTicks;
            _suppressionCts = new CancellationTokenSource();
            _suppressionTask = RunSuppressionWindowAsync(durationMs, _suppressionCts.Token);
            return Task.CompletedTask;
        }

        private async Task RunSuppressionWindowAsync(int durationMs, CancellationToken token)
        {
            try
            {
                await Task.Delay(durationMs, token);
                await _stateSemaphore.WaitAsync(token);
                try
                {
                    if (!_suppressionOpen || token.IsCancellationRequested)
                    {
                        return;
                    }

                    var now = Stopwatch.GetTimestamp();
                    if (now < _suppressionDeadlineTicks)
                    {
                        return;
                    }

                    _suppressionOpen = false;
                    _suppressionDeadlineTicks = 0;

                    if (!_microphone.EventEnabled || !_hasObservedMicState || !_hasAppliedMicState)
                    {
                        return;
                    }

                    if (_isMicOn != _lastAppliedValue)
                    {
                        await ApplySceneChangeAsync(_isMicOn, _lastObservedMicId);
                    }
                }
                finally
                {
                    _stateSemaphore.Release();
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task<bool> ApplySceneChangeAsync(bool on, string id)
        {
            var scene = on
                ? _sceneMappings.GetValueOrDefault(id, _defaultScene)
                : _defaultScene;

            var switched = await _obsService.SwitchSceneAsync(scene);
            if (!switched)
            {
                _logger.LogError("Failed to switch OBS scene {SceneName} for microphone state {MicrophoneState}", scene, on ? "ON" : "OFF");
                return false;
            }

            _lastAppliedValue = on;
            _hasAppliedMicState = true;
            return true;
        }
    }
}
