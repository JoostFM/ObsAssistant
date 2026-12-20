namespace ObsStudioTest.Logger;

public interface ILoggerAsync
{
    Task Log(LogEntry entry);
}