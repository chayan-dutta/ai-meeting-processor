namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Defines physical storage locations used by the pipeline.
/// </summary>
public class StoragePaths
{
    public string Recordings { get; set; } = string.Empty;

    public string Audio { get; set; } = string.Empty;

    public string Transcripts { get; set; } = string.Empty;

    public string Summaries { get; set; } = string.Empty;

    public string Archive { get; set; } = string.Empty;
}