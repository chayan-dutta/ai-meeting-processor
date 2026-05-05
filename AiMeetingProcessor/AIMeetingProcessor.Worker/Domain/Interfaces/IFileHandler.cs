using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Domain.Interfaces;

/// <summary>
/// Provides methods to prepare an input file for processing and to persist processing outputs.
/// </summary>
public interface IFileHandler
{
    /// <summary>
    /// Prepares the specified input file for processing, creating and returning a <see cref="ProcessingContext"/>
    /// that contains paths and initial state required by downstream processors.
    /// </summary>
    /// <param name="filePath">The full path to the input file to prepare.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> that, when completed, returns a <see cref="ProcessingContext"/>
    /// representing the prepared file and related paths.
    /// </returns>
    Task<ProcessingContext> PrepareAsync(string filePath);

    /// <summary>
    /// Persists outputs produced during processing (for example transcripts, summaries, and generated files)
    /// to the configured output storage locations.
    /// </summary>
    /// <param name="context">The <see cref="ProcessingContext"/> containing output data and paths to save.</param>
    /// <returns>A <see cref="Task"/> that completes when all outputs have been saved.</returns>
    Task SaveOutputsAsync(ProcessingContext context);
}
