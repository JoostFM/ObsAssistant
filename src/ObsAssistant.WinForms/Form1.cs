using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsAssistant.Core.Models;
using ObsAssistant.Core.Repositories;
using ObsAssistant.Core.Services;

namespace ObsAssistant.WinForms;

public partial class Form1 : Form
{
    private List<ContentItem> _contentItems = new();
    private readonly IMicService? _micService;
    private readonly IContentRepository _contentRepository;
    private readonly IPublicationService? _publicationService;
    private readonly IObsService? _obsService;
    private readonly ILogger<Form1> _logger;
    private readonly AppConfiguration _configuration;
    private bool _sceneActionInProgress;
    private bool _initializingMicControl;
    private readonly SemaphoreSlim _shutdownSemaphore = new(1, 1);
    private Task? _shutdownTask;
    private bool _shutdownCompleted;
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


    public Form1(IObsService obsService,
        IContentRepository contentRepository,
        IMicService micService,
        IPublicationService publicationService,
        ILogger<Form1> logger,
        IOptions<AppConfiguration> options) : this()
    {
        ArgumentNullException.ThrowIfNull(obsService);
        _logger = logger;
        _obsService = obsService;
        _contentRepository = contentRepository;
        _micService = micService;
        _publicationService = publicationService ?? throw new ArgumentNullException(nameof(publicationService));
        ArgumentNullException.ThrowIfNull(options);
        _configuration = options.Value;
    }


    private async void Form1_Load(object sender, EventArgs e)
    {
        // Load configuration and initialize UI
        TrackList.Controls.Clear();
        UpdateStatusIndicators();
        ObsStatusTimer.Start();

        await FillTrackList();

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

                UpdateStatusIndicators();

                await LoadScenes();

                if (_micService is not null)
                {
                    await _micService.StartAsync();
                    _initializingMicControl = true;
                    chkMicEvents.Checked = _configuration?.Microphone.EventEnabled == true;
                    _initializingMicControl = false;
                }
                else
                {
                    chkMicEvents.Enabled = false;
                }

                LoadConfiguredBillboards();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to OBS");
            }
        }

    }

    /// <summary>
    /// Initial 
    /// </summary>
    /// <returns></returns>
    private async Task FillTrackList()
    {
        _contentItems = await _contentRepository.LoadItemsAsync();
        if (_contentItems == null)
        {
            MessageBox.Show($"File not found or no content items found. Returning empty list.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _contentItems = [];
        }

        foreach (var item in _contentItems)
        {
            var artWorkPath = Path.Combine(_configuration.DefaultArtworkPath, $"{item.Artist} - {item.Title}.jpg");
            item.ArtworkPath = FindFilePathCaseInsensitive(artWorkPath) ?? string.Empty;
            AddContentItemToUI(item);
        }
    }

    private static string? FindFilePathCaseInsensitive(string filePath)
    {
        if (File.Exists(filePath))
        {
            return filePath;
        }

        var directory = Path.GetDirectoryName(filePath);
        var fileName = Path.GetFileName(filePath);
        if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName) || !Directory.Exists(directory))
        {
            return null;
        }

        return Directory.EnumerateFiles(directory)
            .FirstOrDefault(candidate => string.Equals(Path.GetFileName(candidate), fileName, StringComparison.OrdinalIgnoreCase));
    }

    private async Task LoadScenes()
    {
        if (_obsService == null) return;

        cmbScenes.Items.Clear();
        var scenes = await _obsService.GetAvailableScenesAsync();
        foreach (var scene in scenes)
        {
            if (!cmbScenes.Items.Contains(scene.Name))
            {
                cmbScenes.Items.Add(scene.Name);
            }
        }

        if (_configuration is not null)
        {
            var configuredScenes = new[]
            {
                _configuration.Obs.DefaultScene,
                _configuration.Obs.NowPlayingVisibleScene,
                _configuration.Obs.NowPlayingHiddenScene
            }.Concat(_configuration.Obs.SceneMappings.Values);

            foreach (var sceneName in configuredScenes)
            {
                if (!string.IsNullOrWhiteSpace(sceneName) && !cmbScenes.Items.Contains(sceneName))
                {
                    cmbScenes.Items.Add(sceneName);
                }
            }
        }

        if (cmbScenes.Items.Count > 0)
        {
            cmbScenes.SelectedIndex = -1;
        }
    }

    private void ObsStatusTimer_Tick(object? sender, EventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvoke(UpdateStatusIndicators);
            return;
        }

        UpdateStatusIndicators();
    }

    private void UpdateStatusIndicators()
    {
        var obsConnected = _obsService?.IsConnected == true;
        lblObsStatus.Text = obsConnected ? "OBS CONNECTED" : "OBS DISCONNECTED";
        lblObsStatus.BackColor = obsConnected ? Color.ForestGreen : Color.Firebrick;
        lblObsStatus.ForeColor = Color.White;

        var microphoneOn = _micService?.IsMicOn == true;
        lblMicStatus.Text = microphoneOn ? "MIC ON" : "MIC OFF";
        lblMicStatus.BackColor = microphoneOn ? Color.ForestGreen : Color.Firebrick;
        lblMicStatus.ForeColor = Color.White;
    }

    private async void chkMicEvents_CheckedChanged(object? sender, EventArgs e)
    {
        if (_initializingMicControl || _micService is null)
        {
            return;
        }

        chkMicEvents.Enabled = false;
        try
        {
            await _micService.SetEventEnabledAsync(chkMicEvents.Checked);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update microphone scene switching");
            chkMicEvents.Checked = false;
        }
        finally
        {
            chkMicEvents.Enabled = true;
        }
    }

    private async void btnDefaultScene_Click(object? sender, EventArgs e)
    {
        var sceneName = _configuration?.Obs.DefaultScene;
        await RequestConfiguredSceneAsync(sceneName, "default scene");
    }

    private async void btnNowPlayingVisible_Click(object? sender, EventArgs e)
    {
        var sceneName = _configuration?.Obs.NowPlayingVisibleScene;
        await RequestConfiguredSceneAsync(sceneName, "Now Playing visible scene");
    }

    private async void btnNowPlayingHidden_Click(object? sender, EventArgs e)
    {
        var sceneName = _configuration?.Obs.NowPlayingHiddenScene;
        await RequestConfiguredSceneAsync(sceneName, "Now Playing hidden scene");
    }

    private async Task RequestConfiguredSceneAsync(string? sceneName, string scenePurpose)
    {
        if (_obsService is null || !_obsService.IsConnected)
        {
            _logger.LogWarning("Cannot request {ScenePurpose}; OBS is disconnected", scenePurpose);
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            _logger.LogWarning("No configured {ScenePurpose} name is available", scenePurpose);
            return;
        }

        if (_sceneActionInProgress)
        {
            return;
        }

        _sceneActionInProgress = true;
        try
        {
            await _obsService.RequestScene(sceneName);
            _logger.LogInformation("Requested {ScenePurpose} {SceneName}", scenePurpose, sceneName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to request {ScenePurpose} {SceneName}", scenePurpose, sceneName);
        }
        finally
        {
            _sceneActionInProgress = false;
        }
    }

    private void LoadConfiguredBillboards()
    {
        cmbBillboards.Items.Clear();
        if (_configuration is null || string.IsNullOrWhiteSpace(_configuration.SourceDirectory))
        {
            btnApplyBillboard.Enabled = false;
            return;
        }

        var billboardDirectory = Path.Combine(_configuration.SourceDirectory, "Billboards");
        if (!Directory.Exists(billboardDirectory))
        {
            btnApplyBillboard.Enabled = false;
            return;
        }

        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp"
        };
        foreach (var file in Directory.EnumerateFiles(billboardDirectory))
        {
            if (extensions.Contains(Path.GetExtension(file)))
            {
                cmbBillboards.Items.Add(file);
            }
        }

        if (cmbBillboards.Items.Count > 0)
        {
            cmbBillboards.SelectedIndex = 0;
            btnApplyBillboard.Enabled = true;
        }
        else
        {
            btnApplyBillboard.Enabled = false;
        }
    }

    private async void btnApplyBillboard_Click(object? sender, EventArgs e)
    {
        if (_sceneActionInProgress || cmbBillboards.SelectedItem is not string sourcePath)
        {
            return;
        }

        if (_configuration is null || string.IsNullOrWhiteSpace(_configuration.OutputDirectory))
        {
            _logger.LogWarning("No configured billboard output directory is available");
            return;
        }

        _sceneActionInProgress = true;
        try
        {
            Directory.CreateDirectory(_configuration.OutputDirectory);
            var outputPath = Path.Combine(_configuration.OutputDirectory, "billboard.jpg");
            await Task.Run(() => File.Copy(sourcePath, outputPath, true));

            var billboardScene = _configuration.Obs.SceneMappings.TryGetValue("Billboard", out var configuredScene)
                ? configuredScene
                : _configuration.Obs.DefaultScene;

            _sceneActionInProgress = false;
            await RequestConfiguredSceneAsync(billboardScene, "billboard scene");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish selected billboard");
        }
        finally
        {
            _sceneActionInProgress = false;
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
        var isTrack = item.Type.Equals("Track", StringComparison.OrdinalIgnoreCase);
        var card = new Panel
        {
            Width = Math.Max(1, TrackList.ClientSize.Width - TrackList.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2),
            Height = 64,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = SystemColors.Window,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 5, 0, 5),
            Padding = new Padding(4),
            Tag = item
        };

        var artworkPath = item.HasArtwork ? FindFilePathCaseInsensitive(item.ArtworkPath) : null;
        if (artworkPath is not null)
        {
            try
            {
                using var sourceImage = Image.FromFile(artworkPath);
                var artworkThumbnail = new PictureBox
                {
                    Image = new Bitmap(sourceImage),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Dock = DockStyle.Right,
                    Width = 52,
                    Cursor = Cursors.Hand
                };
                artworkThumbnail.Disposed += (sender, e) => artworkThumbnail.Image?.Dispose();
                card.Controls.Add(artworkThumbnail);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
            {
                _logger.LogWarning(ex, "Could not load artwork thumbnail for content item {ContentItemId}", item.Id);
            }
        }

        var textLines = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 2,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(8, 5, 4, 5),
            Cursor = Cursors.Hand
        };
        textLines.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        textLines.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        textLines.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var titleLabel = new Label
        {
            Text = item.Title,
            Dock = DockStyle.Fill,
            Font = new Font(Font, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };
        var detailLabel = new Label
        {
            Text = isTrack ? item.Artist : item.Type,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Cursor = Cursors.Hand
        };
        textLines.Controls.Add(titleLabel, 0, 0);
        textLines.Controls.Add(detailLabel, 0, 1);

        if (isTrack)
        {
            var positionLabel = new Label
            {
                Text = item.Id,
                Dock = DockStyle.Left,
                Width = 72,
                Font = new Font(Font.FontFamily, Font.Size + 8, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(textLines);
            card.Controls.Add(positionLabel);
        }
        else
        {
            card.Controls.Add(textLines);
        }

        async void selectAndPublish(object sender, EventArgs e)
        {
            _selectedContentItem = item;
            foreach (Control control in TrackList.Controls)
            {
                control.BackColor = SystemColors.Window;
            }
            card.BackColor = Color.LightBlue;

            try
            {
                await _publicationService.PublishAsync(item);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during publication");
            }
        }

        card.Click += selectAndPublish;
        titleLabel.Click += selectAndPublish;
        detailLabel.Click += selectAndPublish;
        foreach (Control child in card.Controls)
        {
            child.Click += selectAndPublish;
        }

        TrackList.Controls.Add(card);

        try
        {
            await _publicationService.PublishAsync(item);
            
            if (lblLastPublished != null)
            {
                lblLastPublished.Text = $"Last Published: {item.Title} ({item.Type})";
                lblLastPublished.ForeColor = Color.LimeGreen;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during publication");
        }
    }

    private async void btnSwitchScene_Click(object sender, EventArgs e)
    {
        if (_obsService is null)
        {
            return;
        }

        if (cmbScenes.SelectedItem is string sceneName)
        {
            await RequestConfiguredSceneAsync(sceneName, "manually selected scene");
        }
        else
        {
            _logger.LogWarning("Please select a scene from the list");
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
        if (_shutdownCompleted)
        {
            return;
        }

        e.Cancel = true;

        await ShutdownAsync();

        if (!IsDisposed)
        {
            Close();
        }
    }

    private async Task ShutdownAsync()
    {
        await _shutdownSemaphore.WaitAsync();
        try
        {
            if (_shutdownCompleted)
            {
                return;
            }

            _shutdownTask ??= PerformShutdownAsync();
            await _shutdownTask;
            _shutdownCompleted = true;
        }
        finally
        {
            _shutdownSemaphore.Release();
        }
    }

    private async Task PerformShutdownAsync()
    {
        ObsStatusTimer.Stop();
        var failures = new List<(string Operation, Exception Exception)>();

        if (_micService is not null)
        {
            try
            {
                await _micService.StopAsync();
            }
            catch (Exception ex)
            {
                failures.Add(("microphone listener shutdown", ex));
                _logger.LogError(ex, "Failed to stop the microphone listener during shutdown");
            }
        }

        if (_contentRepository is not null)
        {
            try
            {
                await _contentRepository.SaveItemsAsync(_contentItems);
            }
            catch (Exception ex)
            {
                failures.Add(("content save", ex));
                _logger.LogError(ex, "Failed to save content during shutdown");
            }
        }

        if (_obsService is not null)
        {
            try
            {
                await _obsService.DisconnectAsync();
            }
            catch (Exception ex)
            {
                failures.Add(("OBS disconnect", ex));
                _logger.LogError(ex, "Failed to disconnect from OBS during shutdown");
            }
        }

        if (failures.Count > 0)
        {
            var operations = string.Join(", ", failures.Select(failure => failure.Operation));
            var message = $"Shutdown completed with errors: {operations}. Check the application log for details.";
            MessageBox.Show(this, message, "Shutdown failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
