namespace ObsStudioTest.Logger;

public class FileAndTextBoxLogger(ILogger logger, ILoggerAsync loggerAsync): ILoggerAsync
{
    public TextBox? TextBox { get; set; }

    public async Task Log(LogEntry entry)
    {
        ((TextBoxLogger)logger).TextBox = TextBox;
        logger.Log(entry);
        await loggerAsync.Log(entry);
    }
}