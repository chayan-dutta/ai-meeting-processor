using AIMeetingProcessor.Worker.Domain.Interfaces;

namespace AIMeetingProcessor.Worker.Application;

/// <summary>
/// Orchestrates the processing pipeline for a meeting media file by coordinating file handling,
/// audio extraction, transcription and summarization components.
/// </summary>
/// <param name="fileHandler">Handles preparing input files and saving processing outputs.</param>
/// <param name="audioExtractor">Extracts audio from the provided media file.</param>
/// <param name="transcriber">Produces a transcript from extracted audio.</param>
/// <param name="summarizer">Generates a summary from the transcript.</param>
/// <param name="logger">Logs pipeline progress and errors.</param>
public partial class PipelineOrchestrator(
    IFileHandler fileHandler,
    IAudioExtractor audioExtractor,
    ITranscriber transcriber,
    ISummarizer summarizer,
    ILogger<PipelineOrchestrator> logger) : IPipelineOrchestrator
{
    private readonly IFileHandler _fileHandler = fileHandler;
    private readonly IAudioExtractor _audioExtractor = audioExtractor;
    private readonly ITranscriber _transcriber = transcriber;
    private readonly ISummarizer _summarizer = summarizer;
    private readonly ILogger<PipelineOrchestrator> _logger = logger;

    /// <inheritdoc/>
    public async Task ProcessAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Method-level structured logging using source-generated logger methods.
            PipelineStarted(_logger, filePath, nameof(PipelineOrchestrator), nameof(ProcessAsync));

            var context = await _fileHandler.PrepareAsync(filePath);

            context.AudioPath = await _audioExtractor.ExtractAsync(context);

            context.Transcript = await _transcriber.TranscribeAsync(context);

            context.Summary = await _summarizer.SummarizeAsync(context);

            await _fileHandler.SaveOutputsAsync(context);

            PipelineCompleted(_logger, filePath, nameof(PipelineOrchestrator), nameof(ProcessAsync));
        }
        catch (Exception ex)
        {
            // Include exception when logging failures.
            PipelineFailed(_logger, ex, filePath, nameof(PipelineOrchestrator), nameof(ProcessAsync));
        }
    }

    // Source-generated logger methods placed directly on the partial class (not in a separate nested class).
    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Pipeline started for {File} in {Type}.{Method}")]
    private static partial void PipelineStarted(ILogger logger, string file, string type, string method);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Pipeline completed for {File} in {Type}.{Method}")]
    private static partial void PipelineCompleted(ILogger logger, string file, string type, string method);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "Pipeline failed for {File} in {Type}.{Method}")]
    private static partial void PipelineFailed(ILogger logger, Exception exception, string file, string type, string method);
}