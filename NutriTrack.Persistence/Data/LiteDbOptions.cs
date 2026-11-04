namespace NutriTrack.Persistence.Data;

public sealed class LiteDbOptions
{
    public const string SectionName = "LiteDb";
    public const string DefaultFileName = "App_Data/nutritrack.db";

    public string FileName { get; set; } = DefaultFileName;
}
