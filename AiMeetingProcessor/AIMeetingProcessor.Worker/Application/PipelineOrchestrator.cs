using AIMeetingProcessor.Worker.Domain.Interfaces;

namespace AIMeetingProcessor.Worker.Application;

/// <summary>
/// 
/// </summary>
/// <param name="fileHandler"></param>
/// <param name="audioExtractor"></param>
/// <param name="transcriber"></param>
/// <param name="summarizer"></param>
/// <param name="logger"></param>
public class PipelineOrchestrator(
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
            _logger.LogInformation("Pipeline started for {File}", filePath);

            var context = await _fileHandler.PrepareAsync(filePath);

            context.AudioPath = await _audioExtractor.ExtractAsync(context);

            context.Transcript = await _transcriber.TranscribeAsync(context);

            context.Summary = await _summarizer.SummarizeAsync(context);

            await _fileHandler.SaveOutputsAsync(context);

            _logger.LogInformation("Pipeline completed for {File}", filePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Pipeline failed for {File}", filePath);
        }
    }
}