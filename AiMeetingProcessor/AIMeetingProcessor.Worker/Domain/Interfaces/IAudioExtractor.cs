using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Domain.Interfaces;

/// <summary>
/// Defines functionality to extract audio from a media file.
/// </summary>
public interface IAudioExtractor
{
    /// <summary>
    /// Extracts audio from the source video specified in the provided 
    /// <see cref="ProcessingContext"/>.
    /// </summary>
    /// <param name="context">The processing context containing input paths and settings.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> that, when completed, returns the path to the extracted audio file.
    /// </returns>
    Task<string> ExtractAsync(ProcessingContext context);
}
