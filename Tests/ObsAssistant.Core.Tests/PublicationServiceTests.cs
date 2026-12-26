using FluentAssertions;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using Xunit;

namespace ObsAssistant.Core.Tests;

public sealed class PublicationServiceTests : IDisposable
{
    private readonly string _testDirectory = Path.Combine(Path.GetTempPath(), "ObsAssistantTests", Guid.NewGuid().ToString("N"));
    private readonly string _outputDirectory;
    private readonly string _placeholderPath;

    public PublicationServiceTests()
    {
        _outputDirectory = Path.Combine(_testDirectory, "output");
        _placeholderPath = Path.Combine(_testDirectory, "placeholder.jpg");
        Directory.CreateDirectory(_testDirectory);
        File.WriteAllBytes(_placeholderPath, [1, 2, 3, 4]);
    }

    [Fact]
    public async Task PublishAsync_TrackItem_WritesTextAndStableArtwork()
    {
        var artworkPath = Path.Combine(_testDirectory, "track.png");
        await File.WriteAllBytesAsync(artworkPath, [5, 6, 7], TestContext.Current.CancellationToken);
        var service = CreateService();
        var item = new ContentItem { Type = "Track", Title = "Test Track", Artist = "Test Artist", ArtworkPath = artworkPath };

        await service.PublishAsync(item);

        (await File.ReadAllTextAsync(Path.Combine(_outputDirectory, "nowplaying.txt"), TestContext.Current.CancellationToken))
            .Should().Be("Artist: Test Artist\nTrack: Test Track");
        (await File.ReadAllBytesAsync(Path.Combine(_outputDirectory, "artwork"), TestContext.Current.CancellationToken)).Should().Equal([5, 6, 7]);
        File.Exists(Path.Combine(_outputDirectory, "show.txt")).Should().BeFalse();
        File.Exists(Path.Combine(_outputDirectory, "hosts.txt")).Should().BeFalse();
    }

    [Fact]
    public async Task PublishAsync_ShowItem_WritesShowAndHostsFiles()
    {
        var service = CreateService();
        var item = new ContentItem { Type = "Show", Title = "Test Show", HostName = "Test Host" };

        await service.PublishAsync(item);

        (await File.ReadAllTextAsync(Path.Combine(_outputDirectory, "show.txt"), TestContext.Current.CancellationToken))
            .Should().Be("Show: Test Show\nHost: Test Host");
        (await File.ReadAllTextAsync(Path.Combine(_outputDirectory, "hosts.txt"), TestContext.Current.CancellationToken))
            .Should().Be("Host: Test Host");
        File.Exists(Path.Combine(_outputDirectory, "nowplaying.txt")).Should().BeFalse();
        File.Exists(Path.Combine(_outputDirectory, "artwork")).Should().BeFalse();
    }

    [Fact]
    public async Task PublishAsync_UsesConfiguredPlaceholder_WhenTrackArtworkIsMissing()
    {
        var service = CreateService();
        var item = new ContentItem { Type = "Track", Title = "Test Track", Artist = "Test Artist", ArtworkPath = "missing-artwork.jpg" };

        await service.PublishAsync(item);

        (await File.ReadAllBytesAsync(Path.Combine(_outputDirectory, "artwork"), TestContext.Current.CancellationToken))
            .Should().Equal(await File.ReadAllBytesAsync(_placeholderPath, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PublishAsync_UnknownType_LeavesExistingOutputUnchanged()
    {
        var service = CreateService();
        Directory.CreateDirectory(_outputDirectory);
        var existingFiles = new Dictionary<string, byte[]>
        {
            ["nowplaying.txt"] = "old track"u8.ToArray(),
            ["show.txt"] = "old show"u8.ToArray(),
            ["hosts.txt"] = "old host"u8.ToArray(),
            ["artwork"] = [9, 8, 7]
        };
        foreach (var (fileName, contents) in existingFiles)
        {
            await File.WriteAllBytesAsync(Path.Combine(_outputDirectory, fileName), contents, TestContext.Current.CancellationToken);
        }

        var act = () => service.PublishAsync(new ContentItem { Type = "Unknown" });

        await act.Should().ThrowAsync<ArgumentException>();
        foreach (var (fileName, contents) in existingFiles)
        {
            (await File.ReadAllBytesAsync(Path.Combine(_outputDirectory, fileName), TestContext.Current.CancellationToken)).Should().Equal(contents);
        }
    }

    [Fact]
    public async Task PublishAsync_InvalidItem_LeavesExistingOutputUnchanged()
    {
        var service = CreateService();
        Directory.CreateDirectory(_outputDirectory);
        var trackPath = Path.Combine(_outputDirectory, "nowplaying.txt");
        await File.WriteAllTextAsync(trackPath, "previous publication", TestContext.Current.CancellationToken);

        var act = () => service.PublishAsync(new ContentItem { Type = "Track", Artist = "Artist" });

        await act.Should().ThrowAsync<ArgumentException>();
        (await File.ReadAllTextAsync(trackPath, TestContext.Current.CancellationToken)).Should().Be("previous publication");
    }

    [Fact]
    public async Task PublishAsync_FailedPreparation_LeavesExistingOutputUnchanged()
    {
        var service = CreateService();
        Directory.CreateDirectory(_outputDirectory);
        var existingPath = Path.Combine(_outputDirectory, "nowplaying.txt");
        await File.WriteAllTextAsync(existingPath, "previous publication", TestContext.Current.CancellationToken);
        var artworkDirectory = Path.Combine(_outputDirectory, "artwork");
        Directory.CreateDirectory(artworkDirectory);

        var act = () => service.PublishAsync(new ContentItem { Type = "Track", Title = "Next", Artist = "Artist" });

        await act.Should().ThrowAsync<IOException>();
        (await File.ReadAllTextAsync(existingPath, TestContext.Current.CancellationToken)).Should().Be("previous publication");
        Directory.Exists(artworkDirectory).Should().BeTrue();
    }

    [Fact]
    public async Task PublishAsync_ConcurrentPublications_LeaveOneCompletePublication()
    {
        var service = CreateService();
        var items = Enumerable.Range(0, 20).Select(index => index % 2 == 0
            ? new ContentItem { Type = "Track", Title = $"Track {index}", Artist = $"Artist {index}" }
            : new ContentItem { Type = "Show", Title = $"Show {index}", HostName = $"Host {index}" });

        await Task.WhenAll(items.Select(service.PublishAsync));

        var nowPlayingPath = Path.Combine(_outputDirectory, "nowplaying.txt");
        var showPath = Path.Combine(_outputDirectory, "show.txt");
        var hostsPath = Path.Combine(_outputDirectory, "hosts.txt");
        if (File.Exists(nowPlayingPath))
        {
            (await File.ReadAllTextAsync(nowPlayingPath, TestContext.Current.CancellationToken)).Should().MatchRegex("^Artist: Artist \\d+\\nTrack: Track \\d+$");
            File.Exists(showPath).Should().BeFalse();
            File.Exists(hostsPath).Should().BeFalse();
        }
        else
        {
            (await File.ReadAllTextAsync(showPath, TestContext.Current.CancellationToken)).Should().MatchRegex("^Show: Show \\d+\\nHost: Host \\d+$");
            (await File.ReadAllTextAsync(hostsPath, TestContext.Current.CancellationToken)).Should().MatchRegex("^Host: Host \\d+$");
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
    }

    private PublicationService CreateService() => new(Options.Create(new AppConfiguration
    {
        OutputDirectory = _outputDirectory,
        DefaultArtworkPath = _placeholderPath
    }));
}
