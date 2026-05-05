namespace AIMeetingProcessor.Worker.Domain.Interfaces;

/// <summary>
/// Orchestrates the processing pipeline for a meeting media file.
/// </summary>
public interface IPipelineOrchestrator
{
    /// <summary>
    /// Processes the specified input file through the pipeline.
    /// </summary>
    /// <param name="filePath">The full path to the input file to process.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for completion.</param>
    /// <returns>A <see cref="Task"/> that represents the asynchronous operation.</returns>
    Task ProcessAsync(string filePath, CancellationToken cancellationToken);
}