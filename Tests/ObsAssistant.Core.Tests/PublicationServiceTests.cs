using Xunit;
using FluentAssertions;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using System.IO;
using System;

namespace ObsAssistant.Core.Tests;

public class PublicationServiceTests
{
    private const string TestOutputDirectory = @"C:\Temp\ObsAssistantTest\";

    public PublicationServiceTests()
    {
        if (Directory.Exists(TestOutputDirectory))
        {
            Directory.Delete(TestOutputDirectory, true);
        }
        Directory.CreateDirectory(TestOutputDirectory);
    }

    [Fact]
    public async Task PublishAsync_TrackItem_WritesNowPlayingFile()
    {
        // Arrange
        var config = new AppConfiguration
        {
            OutputDirectory = TestOutputDirectory
        };
        var options = Options.Create(config);
        var service = new PublicationService(options);
        var item = new ContentItem
        {
            Type = "Track",
            Title = "Test Track",
            Artist = "Test Artist"
        };

        // Act
        await service.PublishAsync(item);

        // Assert
        string path = Path.Combine(TestOutputDirectory, "nowplaying.txt");
        File.Exists(path).Should().BeTrue();
        string content = await File.ReadAllTextAsync(path);
        content.Should().Be("Artist: Test Artist\nTrack: Test Track");
    }

    [Fact]
    public async Task PublishAsync_ShowItem_WritesShowAndHostsFiles()
    {
        // Arrange
        var config = new AppConfiguration
        {
            OutputDirectory = TestOutputDirectory
        };
        var options = Options.Create(config);
        var service = new PublicationService(options);
        var item = new ContentItem
        {
            Type = "Show",
            Title = "Test Show",
            HostName = "Test Host"
        };

        // Act
        await service.PublishAsync(item);

        // Assert
        string showPath = Path.Combine(TestOutputDirectory, "show.txt");
        string hostsPath = Path.Combine(TestOutputDirectory, "hosts.txt");

        File.Exists(showPath).Should().BeTrue();
        File.Exists(hostsPath).Should().BeTrue();

        string showContent = await File.ReadAllTextAsync(showPath);
        showContent.Should().Be("Show: Test Show\nHost: Test Host");

        string hostsContent = await File.ReadAllTextAsync(hostsPath);
        hostsContent.Should().Be("Host: Test Host");
    }

    [Fact]
    public async Task PublishAsync_ClearsPreviousFiles()
    {
        // Arrange
        var config = new AppConfiguration
        {
            OutputDirectory = TestOutputDirectory
        };
        var options = Options.Create(config);
        var service = new PublicationService(options);

        // Create some files first
        File.WriteAllText(Path.Combine(TestOutputDirectory, "nowplaying.txt"), "old");
        File.WriteAllText(Path.Combine(TestOutputDirectory, "show.txt"), "old");
        File.WriteAllText(Path.Combine(TestOutputDirectory, "hosts.txt"), "old");

        var item = new ContentItem
        {
            Type = "Track",
            Title = "New Track",
            Artist = "New Artist"
        };

        // Act
        await service.PublishAsync(item);

        // Assert
        // nowplaying.txt should be new
        string nowPlaying = await File.ReadAllTextAsync(Path.Combine(TestOutputDirectory, "nowplaying.txt"));
        nowPlaying.Should().Be("Artist: New Artist\nTrack: New Track");

        // show.txt and hosts.txt should NOT exist because they are cleared before a Track publication
        File.Exists(Path.Combine(TestOutputDirectory, "show.txt")).Should().BeFalse();
        File.Exists(Path.Combine(TestOutputDirectory, "hosts.txt")).Should().BeFalse();
    }
}
