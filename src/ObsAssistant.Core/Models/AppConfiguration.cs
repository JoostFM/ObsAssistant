namespace ObsAssistant.Core.Models;

public record AppConfiguration(
    string SourceDirectory,
    string OutputDirectory,
    ObsConfig Obs,
    MicrophoneConfig Microphone
);

public record ObsConfig(
    string Host,
    int Port,
    string DefaultScene,
    Dictionary<string, string> SceneMappings,
    string NowPlayingVisibleScene,
    string NowPlayingHiddenScene
);

public record MicrophoneConfig(
    bool EventEnabled,
    string ListenerAddress,
    int ListenerPort,
    int EventSuppressionMs
);
