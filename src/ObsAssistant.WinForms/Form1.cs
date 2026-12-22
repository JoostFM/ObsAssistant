using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Persistence;
using ObsAssistant.Persistence.Models;

namespace ObsAssistant.WinForms;

public partial class Form1 : Form
{
    private readonly IObsService? _obsService;
    private readonly IMicService? _micService;
    private readonly IRepository? _repository;
    private readonly AppConfiguration? _config;
    private List<ContentItem> _contentItems = new();

    public Form1()
    {
        InitializeComponent();
    }

    public Form1(IOptions<AppConfiguration> options, IObsService obsService, IRepository repository, IMicService micService) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _obsService = obsService;
        _repository = repository;
        _micService = micService;
        
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        // Load configuration and initialize UI
        // For now, just clear the panel
        contentPanel.Controls.Clear();
    }

    private void btnAddContent_Click(object sender, EventArgs e)
    {
        // Simple UI logic: for now, we'll assume a simple toggle or just hardcode for testing
        // You could add a ComboBox to choose between "Track" and "Show"
        var item = new ContentItem { Id = Guid.NewGuid().ToString(), Title = "New Item", Type = "Track" };
        _contentItems.Add(item);

        var lbl = new Label { Text = $"{item.Type}: {item.Title}", AutoSize = true };
        contentPanel.Controls.Add(lbl);
    }

    private async void btnSave_Click(object sender, EventArgs e)
    {
        var repository = _repository ?? throw new InvalidOperationException("The form runtime services are not configured.");
        foreach (var item in _contentItems)
        {
            if (item.Type == "Track")
            {
                await repository.SaveTrackAsync(new TrackPersistence(new Track(Artist: "Unknown", Title: item.Title), ArtworkPath: ""));
            }
            else if (item.Type == "Show")
            {
                await repository.SaveShowAsync(new ShowPersistence(new ShowContext(ShowName: item.Title, HostName: "Unknown")));
            }
        }
        MessageBox.Show("Saved content items to repository.");
    }

    private async void btnTriggerScene_Click(object sender, EventArgs e)
    {
        // Test triggering a scene change via the OBS service
        var obsService = _obsService ?? throw new InvalidOperationException("The form runtime services are not configured.");
        await obsService.RequestScene("Scene1");
        MessageBox.Show("Requested Scene1 change");
    }

    private void btnClearList_Click(object sender, EventArgs e)
    {
        _contentItems.Clear();
        contentPanel.Controls.Clear();
        MessageBox.Show("List cleared.");
    }

    public class ContentItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }
}
