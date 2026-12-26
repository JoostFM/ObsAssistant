using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Services;

public interface IPublicationService
{
    Task PublishAsync(ContentItem item);
}
