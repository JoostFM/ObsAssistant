using Microsoft.Extensions.Options;
using ObsStudioTest.Logger;
using ObsStudioTest.ObsStudio;

namespace ObsStudioTest;

public partial class Form1 : Form
{
    private readonly IVideoRecorder? _videoRecorder;
    private readonly ILoggerAsync? _loggerAsync;

    public Form1()
    {
        InitializeComponent();
    }

    public Form1(IOptions<ObsOptions> obsOptions, FileAndTextBoxLogger loggerAsync) : this()
    {
        ArgumentNullException.ThrowIfNull(obsOptions);
        ArgumentNullException.ThrowIfNull(loggerAsync);
        var obs = obsOptions.Value;
        loggerAsync.TextBox = tbLog;
        _loggerAsync = loggerAsync;

        _videoRecorder = new ObsVideoRecorder(new ObsWebSocketClient(obs, _loggerAsync), obs, _loggerAsync);
    }

    private async void btnStart_Click(object sender, EventArgs e)
    {
        var videoRecorder = _videoRecorder ?? throw new InvalidOperationException("The form runtime services are not configured.");
        tbLog.Clear();
        StartStopRecordingCommand startStopRecordingCommand = new StartStopRecordingCommand
        {
            FileName = "test.mp4"
        };
        await videoRecorder.StartAsync(startStopRecordingCommand);
    }

    private async void btnStop_Click(object sender, EventArgs e)
    {
        {
            try
            {
                var videoRecorder = _videoRecorder ?? throw new InvalidOperationException("The form runtime services are not configured.");
                await videoRecorder.StopAsync();
            }
            catch (Exception ex)
            {
                var loggerAsync = _loggerAsync ?? throw new InvalidOperationException("The form runtime services are not configured.");
                await loggerAsync.Log($"Video stop failed (ignored): {ex}");
            }
        }
    }
}