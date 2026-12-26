using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;

namespace ObsAssistant.Core.Services
{
    public class MicService : IMicService
    {
        private readonly IObsService _obsService;
        private readonly MicrophoneConfig _microphone;

        private string _defaultScene;
        private Dictionary<string, string> _sceneMappings;

        public bool IsMicOn => _isMicOn;
        public int SuppressionMs => _microphone.EventSuppressionMs;

        public MicService(IObsService obsService, IOptions<AppConfiguration> options)
        {
            ArgumentNullException.ThrowIfNull(obsService);
            ArgumentNullException.ThrowIfNull(options);

            var config = options.Value;
            _obsService = obsService;
            _microphone = config.Microphone;
            _defaultScene = config.Obs.DefaultScene;
            _sceneMappings = config.Obs.SceneMappings;
        }

        private bool _isRunning;
        private CancellationTokenSource _cts;

        public async Task StartAsync()
        {
            if (_isRunning) return;

            _isRunning = true;
            _cts = new CancellationTokenSource();

            _ = Task.Run(() => RunUdpListener(_cts.Token), _cts.Token);
            await Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            _isRunning = false;
            _cts?.Cancel();
            await Task.CompletedTask;
        }

        private async Task RunUdpListener(CancellationToken token)
        {
            try
            {
                UdpClient udpClient;
                // Use configuration to decide whether to bind to a specific IP or any interface
                if (!string.IsNullOrWhiteSpace(_microphone.ListenerAddress) && _microphone.ListenerAddress != "0.0.0.0")
                {
                    AddressFamily addressFamily = IPAddress.TryParse(_microphone.ListenerAddress, out var ip) && ip.AddressFamily == AddressFamily.InterNetworkV6
                        ? AddressFamily.InterNetworkV6
                        : AddressFamily.InterNetwork;
                    udpClient = new UdpClient(_microphone.ListenerPort, addressFamily);
                }
                else
                {
                    udpClient = new UdpClient(_microphone.ListenerPort);
                }

                while (!token.IsCancellationRequested)
                {
                    var result = await udpClient.ReceiveAsync(token);
                    string message = Encoding.UTF8.GetString(result.Buffer);

                    ProcessMicEvent(message);
                }
                udpClient?.Close();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Console.WriteLine($"UDP Listener Error: {ex.Message}");
            }
            finally
            {
                _isRunning = false;
            }
        }

        private void ProcessMicEvent(string message)
        {
            // Expected formats: LED1_ON, LED1_OFF
            bool currentlyOn = message.EndsWith("_ON");
            string id = message.Replace("_ON", "").Replace("_OFF", "");

            // Update the latest observed state
            _isMicOn = currentlyOn;
            _lastObservedMicTime = DateTime.Now;

            if (!_microphone.EventEnabled) return;

            var now = DateTime.Now;
            var lastApplied = _lastAppliedMicTime;

            // REQ-MIC-003: First change outside suppression window switches immediately.
            // If the time since last application is greater than suppression duration OR it's the first time.
            if ((now - lastApplied).TotalMilliseconds > _microphone.EventSuppressionMs || lastApplied == DateTime.MinValue)
            {
                if (currentlyOn != _lastAppliedValue)
                {
                    ApplySceneChange(currentlyOn, id);
                }
            }
            else
            {
                // Inside suppression window:
                // REQ-MIC-004: Only update state, do not issue command.
                // REQ-MIC-005: Update latest observed state (already done above).
            }
        }

        private bool currentOnAtLastApplication()
        {
            // Helper to check what state was actually applied to OBS last
            // In this simple version, we'll just track the last applied value
            return _lastAppliedValue;
        }

        private bool _lastAppliedValue;
        private DateTime _lastAppliedMicTime = DateTime.MinValue;
        private bool _isMicOn;
        private DateTime _lastObservedMicTime = DateTime.MinValue;

        private void ApplySceneChange(bool on, string id)
        {
            _lastAppliedValue = on;
            _lastAppliedMicTime = DateTime.Now;

            // REQ-OBS-008: Scene event priority (mic > ...)
            // Call the OBS service
            string scene = on
                ? (_sceneMappings.GetValueOrDefault(id, _defaultScene))
                : _defaultScene;

            _obsService.SwitchSceneAsync(scene);
        }
    }
}
