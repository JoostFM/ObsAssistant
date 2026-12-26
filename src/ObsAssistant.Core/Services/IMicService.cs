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
        /// Enables or disables microphone-triggered OBS scene switching.
        /// </summary>
        Task SetEventEnabledAsync(bool enabled);
    }
}
