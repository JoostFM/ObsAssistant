using ObsAssistant.Core.Models;
using ObsAssistant.Persistence.Models;

namespace ObsAssistant.Persistence;

public interface IRepository
{
    Task SaveConfigurationAsync(AppConfiguration config);
    Task<AppConfiguration> LoadConfigurationAsync();

    Task SaveTrackAsync(TrackPersistence track);
    Task<TrackPersistence> LoadTrackAsync();

    Task SaveShowAsync(ShowPersistence show);
    Task<ShowPersistence> LoadShowAsync();
}
