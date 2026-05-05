using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Domain.Interfaces;


public interface ITranscriber
{
    /// <summary>
    /// Transcribes the audio specified in the provided <see cref="ProcessingContext"/>.
    /// </summary>
    /// <param name="context">The processing context containing input paths and settings.</param>
    /// <returns></returns>
    Task<string> TranscribeAsync(ProcessingContext context);
}
