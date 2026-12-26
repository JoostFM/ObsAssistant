using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Services;

public class PublicationService : IPublicationService
{
    private readonly string _outputDirectory;

    public PublicationService(IOptions<AppConfiguration> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _outputDirectory = options.Value.OutputDirectory;
    }

    public async Task PublishAsync(ContentItem item)
    {
        if (!Directory.Exists(_outputDirectory))
        {
            Directory.CreateDirectory(_outputDirectory);
        }

        // Clear all potential output files first to ensure a clean state
        string[] files = { "nowplaying.txt", "show.txt", "hosts.txt" };
        foreach (var fileName in files)
        {
            string path = Path.Combine(_outputDirectory, fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        switch (item.Type)
        {
            case "Track":
                var trackContent = $"Artist: {item.Artist}\nTrack: {item.Title}";
                await File.WriteAllTextAsync(Path.Combine(_outputDirectory, "nowplaying.txt"), trackContent);
                break;
            case "Show":
                var showContent = $"Show: {item.Title}\nHost: {item.HostName}";
                await File.WriteAllTextAsync(Path.Combine(_outputDirectory, "show.txt"), showContent);
                var hostsContent = $"Host: {item.HostName}";
                await File.WriteAllTextAsync(Path.Combine(_outputDirectory, "hosts.txt"), hostsContent);
                break;
            default:
                throw new ArgumentException($"Unknown content item type: {item.Type}");
        }
    }
}
