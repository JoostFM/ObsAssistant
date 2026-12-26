using ObsAssistant.Core.Models;
using Microsoft.Extensions.Options;
using System.IO;

namespace ObsAssistant.Core.Services;

public class ContentService
{
    private readonly AppConfiguration _config;

    public ContentService(IOptions<AppConfiguration> options)
    {
        _config = options.Value;
    }

    public string GetEffectiveArtworkPath(ContentItem item)
    {
        if (!string.IsNullOrEmpty(item.ArtworkPath) && File.Exists(item.ArtworkPath))
        {
            return item.ArtworkPath;
        }

        return _config.DefaultArtworkPath;
    }
}
