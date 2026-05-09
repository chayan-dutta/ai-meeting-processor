using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Application;

/// <summary>
/// Coordinates media processing pipeline execution.
/// </summary>
public partial class PipelineOrchestrator(
    IFileHandler fileHandler,
    IAudioExtractor audioExtractor,
    ITranscriber transcriber,
    ISummarizer summarizer,
    ILogger<PipelineOrchestrator> logger)
    : IPipelineOrchestrator
{
    private readonly IFileHandler _fileHandler = fileHandler;
    private readonly IAudioExtractor _audioExtractor = audioExtractor;
    private readonly ITranscriber _transcriber = transcriber;
    private readonly ISummarizer _summarizer = summarizer;
    private readonly ILogger<PipelineOrchestrator> _logger = logger;

    /// <inheritdoc />
    public async Task ProcessFromRecordingAsync(
        string mp4Path,
        CancellationToken cancellationToken)
    {
        PipelineStarted(_logger, mp4Path);

        try
        {
            var context = await _fileHandler.CreateFromRecordingAsync(mp4Path);

            context.AudioPath = await _audioExtractor.ExtractAsync(context);

            await _fileHandler.DeleteRecordingAsync(context);

            context.Transcript = await _transcriber.TranscribeAsync(context);

            await _fileHandler.DeleteAudioAsync(context);

            context.Summary = await _summarizer.SummarizeAsync(context);

            await _fileHandler.SaveSummaryAsync(context);

            PipelineCompleted(_logger, mp4Path);
        }
        catch (Exception ex)
        {
            PipelineFailed(_logger, ex, mp4Path);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task ProcessFromAudioAsync(
        string audioPath,
        CancellationToken cancellationToken)
    {
        PipelineStarted(_logger, audioPath);

        try
        {
            var context = await _fileHandler.CreateFromAudioAsync(audioPath);

            context.Transcript = await _transcriber.TranscribeAsync(context);

            await _fileHandler.DeleteAudioAsync(context);

            context.Summary = await _summarizer.SummarizeAsync(context);

            await _fileHandler.SaveSummaryAsync(context);

            PipelineCompleted(_logger, audioPath);
        }
        catch (Exception ex)
        {
            PipelineFailed(_logger, ex, audioPath);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task ProcessFromTranscriptAsync(
        string transcriptPath,
        CancellationToken cancellationToken)
    {
        PipelineStarted(_logger, transcriptPath);

        try
        {
            var context = await _fileHandler.CreateFromTranscriptAsync(transcriptPath);

            context.Summary = await _summarizer.SummarizeAsync(context);

            await _fileHandler.SaveSummaryAsync(context);

            PipelineCompleted(_logger, transcriptPath);
        }
        catch (Exception ex)
        {
            PipelineFailed(_logger, ex, transcriptPath);
            throw;
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Pipeline started for {FilePath}")]
    private static partial void PipelineStarted(
        ILogger logger,
        string filePath);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Information,
        Message = "Pipeline completed for {FilePath}")]
    private static partial void PipelineCompleted(
        ILogger logger,
        string filePath);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Error,
        Message = "Pipeline failed for {FilePath}")]
    private static partial void PipelineFailed(
        ILogger logger,
        Exception ex,
        string filePath);

    #endregion
}