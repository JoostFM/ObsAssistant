namespace ObsStudioTest.ObsStudio;

public interface IObsClient : IAsyncDisposable
{
    Task<bool> ConnectAsync(CancellationToken ct = default);
    Task<bool> SendAsync(string requestType, object? requestData = null, CancellationToken ct = default);
}
