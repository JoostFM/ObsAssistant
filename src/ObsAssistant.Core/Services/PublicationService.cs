using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace ObsAssistant.Core.Services
{
    public interface IPublicationService
    {
        Task PublishTrackAsync(string trackTitle, string artist);
        Task PublishShowAsync(string showName, string hostName);
        Task PublishHostsAsync(string hostName);
    }

    public class PublicationService : IPublicationService
    {
        private readonly string _basePath;

        public PublicationService(string basePath)
        {
            _basePath = basePath;
        }

        public async Task PublishTrackAsync(string trackTitle, string artist)
        {
            var content = $"Artist: {artist}\nTrack: {trackTitle}";
            await File.WriteAllTextAsync(Path.Combine(_basePath, "nowplaying.txt"), content);
        }

        public async Task PublishShowAsync(string showName, string hostName)
        {
            var content = $"Show: {showName}\nHost: {hostName}";
            await File.WriteAllTextAsync(Path.Combine(_basePath, "show.txt"), content);
        }

        public async Task PublishHostsAsync(string hostName)
        {
            var content = $"Host: {hostName}";
            await File.WriteAllTextAsync(Path.Combine(_basePath, "hosts.txt"), content);
        }
    }
}
