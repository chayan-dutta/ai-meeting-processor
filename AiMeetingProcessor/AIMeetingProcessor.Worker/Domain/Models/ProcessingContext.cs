namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Holds paths and results related to processing a single meeting media file.
/// Supports resumable processing by tracking intermediate results and completion state.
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

    /// <summary>
    /// Gets or sets a value indicating whether audio extraction has been completed successfully.
    /// Used to skip extraction when resuming from a service interruption.
    /// </summary>
    public bool AudioExtractionCompleted { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether transcription has been completed successfully.
    /// Used to skip transcription when resuming from a service interruption.
    /// </summary>
    public bool TranscriptionCompleted { get; set; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether summarization has been completed successfully.
    /// Used to skip summarization when resuming from a service interruption.
    /// </summary>
    public bool SummarizationCompleted { get; set; } = false;
}