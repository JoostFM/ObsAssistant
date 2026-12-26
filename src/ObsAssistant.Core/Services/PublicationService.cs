using System.Text;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;

namespace ObsAssistant.Core.Services;

public class PublicationService : IPublicationService
{
    private static readonly SemaphoreSlim PublicationLock = new(1, 1);
    private static readonly string[] ManagedFiles = { "nowplaying.txt", "show.txt", "hosts.txt", "artwork" };
    private readonly string _outputDirectory;
    private readonly string _defaultArtworkPath;

    public PublicationService(IOptions<AppConfiguration> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(options.Value);
        if (string.IsNullOrWhiteSpace(options.Value.OutputDirectory))
        {
            throw new ArgumentException("The publication output directory must be configured.", nameof(options));
        }

        _outputDirectory = Path.GetFullPath(options.Value.OutputDirectory);
        _defaultArtworkPath = options.Value.DefaultArtworkPath;
    }

    public async Task PublishAsync(ContentItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var outputContents = CreateOutputContents(item);
        var artworkPath = item.Type == "Track" ? ResolveArtworkPath(item) : null;

        await PublicationLock.WaitAsync();
        try
        {
            await CommitPublicationAsync(outputContents, artworkPath);
        }
        finally
        {
            PublicationLock.Release();
        }
    }

    private static Dictionary<string, string> CreateOutputContents(ContentItem item)
    {
        if (item.Type == "Track")
        {
            ValidateRequiredValue(item.Title, nameof(item.Title));
            ValidateRequiredValue(item.Artist, nameof(item.Artist));
            return new Dictionary<string, string>
            {
                ["nowplaying.txt"] = $"Artist: {item.Artist}\nTrack: {item.Title}"
            };
        }

        if (item.Type == "Show")
        {
            ValidateRequiredValue(item.Title, nameof(item.Title));
            ValidateRequiredValue(item.HostName, nameof(item.HostName));
            return new Dictionary<string, string>
            {
                ["show.txt"] = $"Show: {item.Title}\nHost: {item.HostName}",
                ["hosts.txt"] = $"Host: {item.HostName}"
            };
        }

        throw new ArgumentException($"Unknown content item type: {item.Type}", nameof(item));
    }

    private static void ValidateRequiredValue(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsControl))
        {
            throw new ArgumentException($"{propertyName} must be non-empty and contain no control characters.", propertyName);
        }
    }

    private string ResolveArtworkPath(ContentItem item)
    {
        var artworkPath = !string.IsNullOrWhiteSpace(item.ArtworkPath) && File.Exists(item.ArtworkPath)
            ? item.ArtworkPath
            : _defaultArtworkPath;

        if (string.IsNullOrWhiteSpace(artworkPath) || !File.Exists(artworkPath))
        {
            throw new FileNotFoundException("Track artwork and the configured default artwork are both unavailable.", artworkPath);
        }

        return Path.GetFullPath(artworkPath);
    }

    private async Task CommitPublicationAsync(Dictionary<string, string> outputContents, string? artworkPath)
    {
        Directory.CreateDirectory(_outputDirectory);
        var stagingDirectory = Path.Combine(_outputDirectory, $".publication-{Guid.NewGuid():N}");
        var stagedFiles = Path.Combine(stagingDirectory, "new");
        var backupFiles = Path.Combine(stagingDirectory, "backup");

        try
        {
            Directory.CreateDirectory(stagedFiles);
            Directory.CreateDirectory(backupFiles);
            foreach (var (fileName, contents) in outputContents)
            {
                await WriteStagedTextAsync(Path.Combine(stagedFiles, fileName), contents);
            }

            if (artworkPath is not null)
            {
                await CopyStagedArtworkAsync(artworkPath, Path.Combine(stagedFiles, "artwork"));
            }

            foreach (var fileName in ManagedFiles)
            {
                if (Directory.Exists(Path.Combine(_outputDirectory, fileName)))
                {
                    throw new IOException($"A directory exists where the publication file '{fileName}' should be.");
                }
            }

            ReplaceManagedFiles(stagedFiles, backupFiles);
        }
        finally
        {
            Directory.Delete(stagingDirectory, recursive: true);
        }
    }

    private void ReplaceManagedFiles(string stagedFiles, string backupFiles)
    {
        var backedUpFiles = new List<string>();
        var installedFiles = new List<string>();
        try
        {
            foreach (var fileName in ManagedFiles)
            {
                var destination = Path.Combine(_outputDirectory, fileName);
                var stagedPath = Path.Combine(stagedFiles, fileName);
                var backupPath = Path.Combine(backupFiles, fileName);
                var hasStagedFile = File.Exists(stagedPath);
                var hasExistingFile = File.Exists(destination);

                if (hasStagedFile && hasExistingFile)
                {
                    File.Replace(stagedPath, destination, backupPath, ignoreMetadataErrors: true);
                    backedUpFiles.Add(fileName);
                    installedFiles.Add(fileName);
                }
                else if (hasStagedFile)
                {
                    File.Move(stagedPath, destination);
                    installedFiles.Add(fileName);
                }
                else if (hasExistingFile)
                {
                    File.Move(destination, backupPath);
                    backedUpFiles.Add(fileName);
                }
            }
        }
        catch (Exception publicationException)
        {
            var rollbackErrors = new List<Exception>();
            foreach (var fileName in installedFiles)
            {
                try
                {
                    File.Delete(Path.Combine(_outputDirectory, fileName));
                }
                catch (Exception ex)
                {
                    rollbackErrors.Add(ex);
                }
            }

            foreach (var fileName in backedUpFiles)
            {
                try
                {
                    File.Move(Path.Combine(backupFiles, fileName), Path.Combine(_outputDirectory, fileName));
                }
                catch (Exception ex)
                {
                    rollbackErrors.Add(ex);
                }
            }

            if (rollbackErrors.Count > 0)
            {
                rollbackErrors.Insert(0, publicationException);
                throw new AggregateException("Publication failed and rollback was incomplete.", rollbackErrors);
            }

            throw;
        }
    }

    private static async Task WriteStagedTextAsync(string path, string contents)
    {
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        await writer.WriteAsync(contents);
        await writer.FlushAsync();
        stream.Flush(flushToDisk: true);
    }

    private static async Task CopyStagedArtworkAsync(string sourcePath, string destinationPath)
    {
        await using var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        await using var destination = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await source.CopyToAsync(destination);
        await destination.FlushAsync();
        destination.Flush(flushToDisk: true);
    }
}
