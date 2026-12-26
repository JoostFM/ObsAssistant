using System.Threading.Tasks;

namespace ObsAssistant.Core.Services
{
    public interface IMicService
    {
        /// <summary>
        /// Starts the UDP listener for microphone events.
        /// </summary>
        Task StartAsync();

        /// <summary>
        /// Stops the UDP listener for microphone events.
        /// </summary>
        Task StopAsync();

        /// <summary>
        /// Gets the current observed microphone state.
        /// </summary>
        bool IsMicOn { get; }

        /// <summary>
        /// Gets the duration of the suppression window in milliseconds.
        /// </summary>
        int SuppressionMs { get; }

        /// <summary>
        /// Gets whether the UDP listener is running.
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// Gets the active UDP listener task, if the listener is running.
        /// </summary>
        Task? ListenerTask { get; }

        /// <summary>
        /// Enables or disables microphone-triggered OBS scene switching.
        /// </summary>
        Task SetEventEnabledAsync(bool enabled);
    }
}
