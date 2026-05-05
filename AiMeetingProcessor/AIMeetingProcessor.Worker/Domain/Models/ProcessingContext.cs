namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Holds paths and results related to processing a single meeting media file.
/// </summary>
public class ProcessingContext
{
    /// <summary>
    /// Gets or sets the path to the source video file to be processed.
    /// </summary>
    public string VideoPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the path to the extracted or generated audio file.
    /// </summary>
    public string AudioPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the raw transcript text produced from the audio.
    /// </summary>
    public string Transcript { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the generated summary of the transcript or meeting.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the base file name used for output files (without extension).
    /// </summary>
    public string BaseFileName { get; set; } = string.Empty;
}