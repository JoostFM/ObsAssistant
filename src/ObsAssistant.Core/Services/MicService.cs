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
            await _stateSemaphore.WaitAsync();
            try
            {
                if (_isRunning)
                {
                    return;
                }

                _isRunning = true;
                _cts = new CancellationTokenSource();
                _listenerTask = Task.Run(() => RunUdpListener(_cts.Token));
            }
            finally
            {
                _stateSemaphore.Release();
            }
        }

        public async Task StopAsync()
        {
            CancellationTokenSource? listenerCts;
            Task? listenerTask;

            await _stateSemaphore.WaitAsync();
            try
            {
                _isRunning = false;
                listenerCts = _cts;
                listenerTask = _listenerTask;
                _cts = null;
                _listenerTask = null;
                listenerCts?.Cancel();
                _suppressionCts?.Cancel();
            }
            finally
            {
                _stateSemaphore.Release();
            }

            if (listenerTask is not null)
            {
                try
                {
                    await listenerTask;
                }
                catch (OperationCanceledException)
                {
                }
            }

            listenerCts?.Dispose();
        }

        public async Task SetEventEnabledAsync(bool enabled)
        {
            await _stateSemaphore.WaitAsync();
            try
            {
                _microphone.EventEnabled = enabled;
                if (!enabled)
                {
                    _suppressionOpen = false;
                    _suppressionDeadlineTicks = 0;
                    _suppressionCts?.Cancel();
                }
            }
            finally
            {
                _stateSemaphore.Release();
            }
        }

        private async Task RunUdpListener(CancellationToken token)
        {
            using var udpClient = CreateUdpClient();

            try
            {
                while (!token.IsCancellationRequested)
                {
                    var result = await udpClient.ReceiveAsync(token);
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
                await _stateSemaphore.WaitAsync();
                try
                {
                    _isRunning = false;
                }
                finally
                {
                    _stateSemaphore.Release();
                }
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
                    OpenSuppressionWindow();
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

        private void OpenSuppressionWindow()
        {
            var durationMs = Math.Max(0, _microphone.EventSuppressionMs);
            var frequency = Stopwatch.Frequency;
            var durationTicks = durationMs <= 0
                ? 0
                : (long)((double)durationMs * frequency / 1000d);

            _suppressionOpen = true;
            _suppressionDeadlineTicks = Stopwatch.GetTimestamp() + durationTicks;
            _suppressionCts?.Cancel();
            _suppressionCts = new CancellationTokenSource();
            _suppressionTask = RunSuppressionWindowAsync(durationMs, _suppressionCts.Token);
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
