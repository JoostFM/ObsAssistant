using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Persistence;
using ObsAssistant.Persistence.Models;
using System.Windows.Forms;
using System.Drawing;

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
        this.Load += Form1_Load;
    }

    public Form1(IOptions<AppConfiguration> options, IObsService obsService, IRepository repository, IMicService micService) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _obsService = obsService;
        _repository = repository;
        _micService = micService;
    }

    private async void Form1_Load(object sender, EventArgs e)
    {
        // Load configuration and initialize UI
        contentPanel.Controls.Clear();

        if (_obsService != null)
        {
            try
            {
                // Start the connection and wait for it to complete or fail
                bool connected = await _obsService.ConnectAsync();
                if (!connected)
                {
                    MessageBox.Show("Failed to connect to OBS WebSocket.");
                    return;
                }

                await LoadScenes();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error connecting to OBS: {ex.Message}");
            }
        }
    }

    private async Task LoadScenes()
    {
        if (_obsService == null) return;

        cmbScenes.Items.Clear();
        var scenes = await _obsService.GetAvailableScenesAsync();
        foreach (var scene in scenes)
        {
            cmbScenes.Items.Add(scene.Name);
        }
        if (cmbScenes.Items.Count > 0)
        {
            cmbScenes.SelectedIndex = -1;
        }
    }

    private void ObsStatusTimer_Tick(object? sender, EventArgs e)
    {
        if (_obsService != null)
        {
            lblObsStatus.Text = _obsService.IsConnected ? "● Connected" : "○ Disconnected";
            lblObsStatus.ForeColor = _obsService.IsConnected ? Color.LimeGreen : Color.Red;
        }
    }

    private void btnAddContent_Click(object sender, EventArgs e)
    {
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

    private async void btnSwitchScene_Click(object sender, EventArgs e)
    {
        if (_obsService == null) return;

        if (cmbScenes.SelectedItem != null)
        {
            string sceneName = cmbScenes.SelectedItem.ToString();
            await _obsService.RequestScene(sceneName);
            MessageBox.Show($"Requested scene: {sceneName}");
        }
        else
        {
            MessageBox.Show("Please select a scene from the list.");
        }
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
