namespace ObsAssistant.Core.Models;

public class AppConfiguration
{
    public string SourceDirectory { get; set; } = string.Empty;
    public string OutputDirectory { get; set; } = string.Empty;
    public string DefaultArtworkPath { get; set; } = string.Empty;
    public ObsConfig Obs { get; set; } = new();
    public MicrophoneConfig Microphone { get; set; } = new();

}

public class ObsConfig
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Password { get; set; } = string.Empty;
    public Dictionary<string, string> SceneMappings { get; set; } = new();
    public string NowPlayingVisibleScene { get; set; } = string.Empty;
    public string NowPlayingHiddenScene { get; set; } = string.Empty;
    public string? DefaultScene { get; set; } = string.Empty;
}

public class MicrophoneConfig
{
    public bool EventEnabled { get; set; }
    public string ListenerAddress { get; set; } = string.Empty;
    public int ListenerPort { get; set; }
    public int EventSuppressionMs { get; set; }
}
