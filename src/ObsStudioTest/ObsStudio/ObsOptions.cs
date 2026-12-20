namespace ObsStudioTest.ObsStudio;

public sealed class ObsOptions
{
    public const string SectionName = "ObsOptions";
    public required Uri Uri { get; init; }
    public string? Password { get; init; }
    public int EventSubscriptions { get; init; } = 0; // 0 = keine Events
    public string? RecordDirectory { get; init; }     // optional default
    public string FilenameFormatting { get; init; } = "MyApp_%CCYY-%MM-%DD_%hh-%mm-%ss";
}
