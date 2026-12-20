using ObsAssistant.Core.Models;

namespace ObsAssistant.Persistence.Models;

public record TrackPersistence(
    Track Track,
    string ArtworkPath
);
