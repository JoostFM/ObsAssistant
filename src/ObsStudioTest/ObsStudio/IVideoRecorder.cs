namespace ObsStudioTest.ObsStudio;

public interface IVideoRecorder
{
    Task StartAsync(StartStopRecordingCommand command, CancellationToken ct = default);
    Task StopAsync(CancellationToken ct = default);
}