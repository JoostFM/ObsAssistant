using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ObsAssistant.Core.Services
{
    public record SceneInfo(string Name, string Id);

    public interface IObsService
    {
        /// <summary>
        /// Establishes a connection to the OBS WebSocket server when one is not already open.
        /// Requests retry connection establishment on demand; the service does not reconnect in the background.
        /// </summary>
        /// <returns>True if successful, false otherwise.</returns>
        Task<bool> ConnectAsync();

        /// <summary>
        /// Disconnects from the OBS WebSocket server.
        /// </summary>
        Task DisconnectAsync();

        /// <summary>
        /// Checks if the connection to OBS is currently active.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Retrieves the list of available scenes from OBS.
        /// </summary>
        /// <returns>A list of available scenes.</returns>
        Task<IEnumerable<SceneInfo>> GetAvailableScenesAsync();

        /// <summary>
        /// Switches the current scene in OBS to the specified scene name.
        /// </summary>
        /// <param name="sceneName">The name of the scene to switch to.</param>
        /// <returns>True if the command was successfully sent.</returns>
        Task<bool> SwitchSceneAsync(string sceneName);

        /// <summary>
        /// Returns the name of the currently active scene in OBS.
        /// </summary>
        Task<string> GetCurrentSceneAsync();
        Task RequestScene(string v);
    }
}
