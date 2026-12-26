using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Repositories;

public interface IContentRepository
{
    Task<List<ContentItem>> LoadItemsAsync();
    Task SaveItemsAsync(List<ContentItem> items);
}

public class ContentRepository : IContentRepository
{
    private readonly string _filePath;

    public ContentRepository(string baseDirectory)
    {
        _filePath = Path.Combine(baseDirectory, "content_items.json");
    }

    public async Task<List<ContentItem>> LoadItemsAsync()
    {
        if (!File.Exists(_filePath))
        {
            return new List<ContentItem>();
        }

        try
        {
            string json = await File.ReadAllTextAsync(_filePath);
            var items = JsonSerializer.Deserialize<List<ContentItem>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            });
            return items ?? new List<ContentItem>();
        }
        catch
        {
            return new List<ContentItem>();
        }
    }

    public async Task SaveItemsAsync(List<ContentItem> items)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
        string json = JsonSerializer.Serialize(items, options);
        await File.WriteAllTextAsync(_filePath, json);
    }
}
