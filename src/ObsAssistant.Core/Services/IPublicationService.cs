using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Services;

public interface IPublicationService
{
    /// <summary>
    /// Publishes a validated track or show using stable output filenames. Track publications write
    /// <c>nowplaying.txt</c> and <c>artwork</c>; show publications write <c>show.txt</c> and <c>hosts.txt</c>.
    /// Inactive publication files are removed only after the new output has been staged successfully.
    /// </summary>
    /// <param name="item">The track or show to publish.</param>
    /// <exception cref="ArgumentException">The item type or required fields are invalid.</exception>
    /// <exception cref="IOException">The output files could not be safely published.</exception>
    Task PublishAsync(ContentItem item);
}
