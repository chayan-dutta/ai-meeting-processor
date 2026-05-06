namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Configuration options for transcription.
/// </summary>
public class TranscriptionOptions
{
    /// <summary>
    /// Path to the Whisper executable.
    /// </summary>
    public string WhisperPath { get; set; } = "whisper";

    /// <summary>
    /// Whisper model to use (tiny, base, small, medium, large).
    /// </summary>
    public string Model { get; set; } = "small";

    /// <summary>
    /// Language for transcription.
    /// </summary>
    public string Language { get; set; } = "en";
}
