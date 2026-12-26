using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Services;
using ObsAssistant.Core.Repositories;
using ObsAssistant.Persistence;
using ObsAssistant.Persistence.Models;
using System.Windows.Forms;
using System.Drawing;

namespace ObsAssistant.WinForms;

public partial class Form1 : Form
{
    private List<ContentItem> _contentItems = new();
    private readonly IMicService? _micService;
    private readonly IContentRepository? _contentRepository;
    private readonly IPublicationService? _publicationService;
    private readonly AppConfiguration? _config;
    private readonly IObsService? _obsService;
    private Label lblLastPublished;
    private ContentItem? _selectedContentItem;




    public Form1()
    {
        InitializeComponent();
        lblLastPublished = new Label
        {
            Text = "Last Published: None",
            Location = new System.Drawing.Point(12, 140),
            AutoSize = true,
            ForeColor = System.Drawing.Color.Gray
        };
        this.Controls.Add(lblLastPublished);
        this.Load += Form1_Load;
        this.FormClosing += Form1_FormClosing;
    }


    public Form1(IOptions<AppConfiguration> options, IObsService obsService, IContentRepository contentRepository, IMicService micService, IPublicationService publicationService) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _config = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _obsService = obsService;
        _contentRepository = contentRepository;
        _micService = micService;
        _publicationService = publicationService;
    }


    private async void Form1_Load(object sender, EventArgs e)
    {
        // Load configuration and initialize UI
        contentPanel.Controls.Clear();

        if (_contentRepository != null)
        {
            _contentItems = await _contentRepository.LoadItemsAsync();
            foreach (var item in _contentItems)
            {
                AddContentItemToUI(item);
            }
        }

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

                lblObsStatus.Text = "● Connected";
                lblObsStatus.ForeColor = Color.LimeGreen;

                await LoadScenes();

                ObsStatusTimer.Start();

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

    private async void btnAddContent_Click(object sender, EventArgs e)
    {
        var item = new ContentItem { Id = Guid.NewGuid().ToString(), Title = "New Item", Type = "Track" };
        _contentItems.Add(item);
        _selectedContentItem = item;
        await AddContentItemToUI(item);
    }


    private async Task AddContentItemToUI(ContentItem item)
    {
        var lbl = new Label { Text = $"{item.Type}: {item.Title}", AutoSize = true, Cursor = Cursors.Hand };
        lbl.Click += async (s, e) =>
        {
            _selectedContentItem = item;
            // Optional: highlight selection
            foreach (Control c in contentPanel.Controls) c.BackColor = Color.Empty;
            lbl.BackColor = Color.LightBlue;

            if (_publicationService != null && _selectedContentItem != null)
            {
                try
                {
                    await _publicationService.PublishAsync(_selectedContentItem);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error during publication: {ex.Message}");
                }
            }
        };
        contentPanel.Controls.Add(lbl);

        try
        {
            await _publicationService.PublishAsync(item);
            MessageBox.Show($"Published {item.Type} successfully.");
            if (lblLastPublished != null)
            {
                lblLastPublished.Text = $"Last Published: {item.Title} ({item.Type})";
                lblLastPublished.ForeColor = Color.LimeGreen;
            }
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

        var editor = new ContentEditorForm(_selectedContentItem, _publicationService, _contentRepository, _contentItems);
        editor.ShowDialog();
    }

    private async void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        try
        {
            if (_contentRepository != null)
            {
                await _contentRepository.SaveItemsAsync(_contentItems);
            }
        }
        catch (Exception ex)
        {
            // Log error - or handle as needed for application exit
            Console.WriteLine($"Error during FormClosing: {ex.Message}");
        }
    }
}
