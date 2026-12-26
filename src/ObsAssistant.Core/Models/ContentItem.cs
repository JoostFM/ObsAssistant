using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ObsAssistant.Core.Models;

public class ContentItem : INotifyPropertyChanged
{
    private string? _id;
    private string _title = string.Empty;
    private string _type = string.Empty;
    private string _artist = "Unknown";
    private string _artworkPath = string.Empty;
    private string _hostName = string.Empty;

    public string Id
    {
        get => _id ?? string.Empty;
        set => SetProperty(ref _id, value);
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Type
    {
        get => _type;
        set => SetProperty(ref _type, value);
    }

    public string Artist
    {
        get => _artist;
        set => SetProperty(ref _artist, value);
    }

    public string ArtworkPath
    {
        get => _artworkPath;
        set => SetProperty(ref _artworkPath, value);
    }



    public string HostName
    {
        get => _hostName;
        set => SetProperty(ref _hostName, value);
    }
    public bool HasArtwork => !string.IsNullOrEmpty(ArtworkPath);

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
