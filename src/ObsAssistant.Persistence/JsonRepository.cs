using System.Text.Json;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Persistence.Models;

namespace ObsAssistant.Persistence;

public class JsonRepository : IRepository
{
    private readonly string _configPath;
    private readonly string _trackPath;
    private readonly string _showPath;
    private readonly JsonSerializerOptions _options;

    public JsonRepository(IOptions<AppConfiguration> options)
    {
        var initialConfig = options.Value;
        _configPath = Path.Combine(initialConfig.OutputDirectory, "settings.json");
        _trackPath = Path.Combine(initialConfig.OutputDirectory, "nowplaying.json");
        _showPath = Path.Combine(initialConfig.OutputDirectory, "show.json");

        _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task SaveConfigurationAsync(AppConfiguration config)
    {
        var json = JsonSerializer.Serialize(new ConfigurationPersistence(config), _options);
        await File.WriteAllTextAsync(_configPath, json);
    }

    public async Task<AppConfiguration> LoadConfigurationAsync()
    {
        if (!File.Exists(_configPath))
            throw new FileNotFoundException("Configuration file not found.");

        var json = await File.ReadAllTextAsync(_configPath);
        var data = JsonSerializer.Deserialize<ConfigurationPersistence>(json, _options);
        return data?.Config ?? throw new InvalidOperationException("Failed to deserialize configuration.");
    }

    public async Task SaveTrackAsync(TrackPersistence track)
    {
        var json = JsonSerializer.Serialize(track, _options);
        await File.WriteAllTextAsync(_trackPath, json);
    }

    public async Task<TrackPersistence> LoadTrackAsync()
    {
        if (!File.Exists(_trackPath))
            return null;

        var json = await File.ReadAllTextAsync(_trackPath);
        return JsonSerializer.Deserialize<TrackPersistence>(json, _options);
    }

    public async Task SaveShowAsync(ShowPersistence show)
    {
        var json = JsonSerializer.Serialize(show, _options);
        await File.WriteAllTextAsync(_showPath, json);
    }

    public async Task<ShowPersistence> LoadShowAsync()
    {
        if (!File.Exists(_showPath))
            return null;

        var json = await File.ReadAllTextAsync(_showPath);
        return JsonSerializer.Deserialize<ShowPersistence>(json, _options);
    }
}
