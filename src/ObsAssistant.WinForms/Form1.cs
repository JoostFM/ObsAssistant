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
    private readonly IPublicationService? _publicationService;
    private readonly AppConfiguration? _config;
    private List<ContentItem> _contentItems = new();
    private ContentItem? _selectedContentItem;


    public Form1()
    {
        InitializeComponent();
        this.Load += Form1_Load;
        this.FormClosing += Form1_FormClosing;
    }


    public Form1(IOptions<AppConfiguration> options, IObsService obsService, IRepository repository, IMicService micService, IPublicationService publicationService) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _obsService = obsService;
        _repository = repository;
        _micService = micService;
        _publicationService = publicationService;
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

                if (_micService != null)
                {
                    await _micService.StartAsync();
                }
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
        AddContentItemToUI(item);
        _selectedContentItem = item;
    }

    private void AddContentItemToUI(ContentItem item)
    {
        var lbl = new Label { Text = $"{item.Type}: {item.Title}", AutoSize = true, Cursor = Cursors.Hand };
        lbl.Click += (s, e) => {
            _selectedContentItem = item;
            // Optional: highlight selection
            foreach (Control c in contentPanel.Controls) c.BackColor = Color.Empty;
            lbl.BackColor = Color.LightBlue;
        };
        contentPanel.Controls.Add(lbl);
    }

    private async void btnPublish_Click(object sender, EventArgs e)
    {
        if (_publicationService == null)
        {
            MessageBox.Show("Publication service is not available.");
            return;
        }

        if (_selectedContentItem == null)
        {
            MessageBox.Show("Please select an item first.");
            return;
        }

        try
        {
            if (_selectedContentItem.Type == "Track")
            {
                await _publicationService.PublishTrackAsync(_selectedContentItem.Title, _selectedContentItem.Artist);
            }
            else if (_selectedContentItem.Type == "Show")
            {
                await _publicationService.PublishShowAsync(_selectedContentItem.Title, _selectedContentItem.HostName);
                await _publicationService.PublishHostsAsync(_selectedContentItem.HostName);
            }
            MessageBox.Show($"Published {_selectedContentItem.Type} successfully.");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during publication: {ex.Message}");
        }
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

    private void btnEditContent_Click(object sender, EventArgs e)
    {
        if (_selectedContentItem == null)
        {
            MessageBox.Show("Please select an item first.");
            return;
        }

        var editor = new ContentEditorForm(_selectedContentItem, _publicationService);
        editor.ShowDialog();
    }


    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        // To be implemented: Save application settings or state
    }

}

public class ContentItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Artist { get; set; } = "Unknown";
    public string ArtworkPath { get; set; } = string.Empty;
    public string HostName { get; set; } = string.Empty;
}
