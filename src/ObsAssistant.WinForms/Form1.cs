using Microsoft.Extensions.Logging;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Repositories;
using ObsAssistant.Core.Services;

namespace ObsAssistant.WinForms;

public partial class Form1 : Form
{
    private List<ContentItem> _contentItems = new();
    private readonly IMicService? _micService;
    private readonly IContentRepository? _contentRepository;
    private readonly IPublicationService? _publicationService;
    private readonly IObsService? _obsService;
    private readonly ILogger<Form1> _logger;
    private Label lblLastPublished;
    private ContentItem? _selectedContentItem;




    public Form1()
    {
        InitializeComponent();
        lblLastPublished = new Label
        {
            Text = "Last Published: None",
            Location = new Point(12, 140),
            AutoSize = true,
            ForeColor = System.Drawing.Color.Gray
        };
        this.Controls.Add(lblLastPublished);
        this.Load += Form1_Load;
        this.FormClosing += Form1_FormClosing;
    }


    public Form1(IObsService obsService, IContentRepository contentRepository, IMicService micService, IPublicationService publicationService, ILogger<Form1> logger) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _logger = logger;
        _obsService = obsService;
        _contentRepository = contentRepository;
        _micService = micService;
        _publicationService = publicationService ?? throw new ArgumentNullException(nameof(publicationService));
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
                    _logger.LogError("Failed to connect to OBS WebSocket.");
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
                _logger.LogError($"Error connecting to OBS: {ex.Message}");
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
        var lbl = new Label { Text = $"{item.Type}: {item.Title}", AutoSize = true, Cursor = Cursors.Hand, Margin = new Padding(0, 5, 0, 5) };
        lbl.Click += async (s, e) =>
        {
            _selectedContentItem = item;
            // Optional: highlight selection
            foreach (Control c in contentPanel.Controls) c.BackColor = Color.Empty;
            lbl.BackColor = Color.LightBlue;

            if (_selectedContentItem != null)
            {
                try
                {
                    await _publicationService.PublishAsync(_selectedContentItem);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error during publication: {ex.Message}");
                }
            }
        };
        contentPanel.Controls.Add(lbl);

        try
        {
            await _publicationService.PublishAsync(item);
            _logger.LogInformation($"Published {item.Title} successfully.");
            if (lblLastPublished != null)
            {
                lblLastPublished.Text = $"Last Published: {item.Title} ({item.Type})";
                lblLastPublished.ForeColor = Color.LimeGreen;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error during publication: {ex.Message}");
        }
    }

    private async void btnSwitchScene_Click(object sender, EventArgs e)
    {
        if (_obsService == null) return;

        if (cmbScenes.SelectedItem != null)
        {
            string sceneName = cmbScenes.SelectedItem.ToString();
            await _obsService.RequestScene(sceneName);
            _logger.LogInformation($"Requested scene: {sceneName}");
        }
        else
        {
            _logger.LogWarning("Please select a scene from the list.");
        }
    }

    private void btnEditContent_Click(object sender, EventArgs e)
    {
        if (_selectedContentItem == null)
        {
            _logger.LogWarning("Please select an item first.");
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
