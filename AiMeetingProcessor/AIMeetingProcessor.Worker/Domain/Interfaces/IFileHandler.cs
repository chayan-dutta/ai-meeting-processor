using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Domain.Interfaces;

/// <summary>
/// Handles file preparation, loading, cleanup,
/// and persistence operations for the processing pipeline.
/// </summary>
public interface IFileHandler
{
    /// <summary>
    /// Creates a processing context from a recording file.
    /// </summary>
    /// <param name="recordingPath">
    /// Full path of the MP4 recording file.
    /// </param>
    /// <returns>
    /// Initialized <see cref="ProcessingContext"/>.
    /// </returns>
    Task<ProcessingContext> CreateFromRecordingAsync(string recordingPath);

    /// <summary>
    /// Creates a processing context from an existing audio file.
    /// </summary>
    /// <param name="audioPath">
    /// Full path of the WAV audio file.
    /// </param>
    /// <returns>
    /// Initialized <see cref="ProcessingContext"/>.
    /// </returns>
    Task<ProcessingContext> CreateFromAudioAsync(string audioPath);

    /// <summary>
    /// Creates a processing context from an existing transcript file.
    /// </summary>
    /// <param name="transcriptPath">
    /// Full path of the transcript file.
    /// </param>
    /// <returns>
    /// Initialized <see cref="ProcessingContext"/>.
    /// </returns>
    Task<ProcessingContext> CreateFromTranscriptAsync(string transcriptPath);

    /// <summary>
    /// Deletes the original recording file after successful audio extraction.
    /// </summary>
    /// <param name="context">
    /// Current processing context.
    /// </param>
    Task DeleteRecordingAsync(ProcessingContext context);

    /// <summary>
    /// Deletes the audio file after successful transcription.
    /// </summary>
    /// <param name="context">
    /// Current processing context.
    /// </param>
    Task DeleteAudioAsync(ProcessingContext context);

    /// <summary>
    /// Saves the generated summary output.
    /// </summary>
    /// <param name="context">
    /// Current processing context.
    /// </param>
    Task SaveSummaryAsync(ProcessingContext context);
}