using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Services;
/// <summary>
/// Background service responsible for monitoring pipeline folders
/// and resuming incomplete processing tasks.
/// </summary>
public partial class FileWatcherService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly StoragePaths _paths;
    private readonly ILogger<FileWatcherService> _logger;

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private const int ScanIntervalSeconds = 5;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileWatcherService"/> class.
    /// </summary>
    public FileWatcherService(
        IServiceScopeFactory scopeFactory,
        IOptions<StoragePaths> options,
        ILogger<FileWatcherService> logger)
    {
        _scopeFactory = scopeFactory;
        _paths = options.Value;
        _logger = logger;

        Directory.CreateDirectory(_paths.Recordings);
        Directory.CreateDirectory(_paths.Audio);
        Directory.CreateDirectory(_paths.Transcripts);
        Directory.CreateDirectory(_paths.Summaries);
        Directory.CreateDirectory(_paths.Archive);
    }

    /// <summary>
    /// Main background execution loop.
    /// </summary>
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        LogServiceStarted();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ResumeIncompleteProcessesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                LogScanError(ex);
            }

            await Task.Delay(
                TimeSpan.FromSeconds(ScanIntervalSeconds),
                stoppingToken);
        }

        LogServiceStopped();
    }

    /// <summary>
    /// Scans all processing stages and resumes unfinished work.
    /// </summary>
    private async Task ResumeIncompleteProcessesAsync(
        CancellationToken ct)
    {
        if (!await _semaphore.WaitAsync(0, ct))
        {
            LogScanSkipped();
            return;
        }

        try
        {
            await ProcessPendingRecordingsAsync(ct);

            await ProcessPendingAudioAsync(ct);

            await ProcessPendingTranscriptsAsync(ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Processes MP4 files waiting for audio extraction.
    /// </summary>
    private async Task ProcessPendingRecordingsAsync(
        CancellationToken ct)
    {
        var mp4Files = Directory.GetFiles(
            _paths.Recordings,
            "*.mp4");

        foreach (var mp4File in mp4Files)
        {
            ct.ThrowIfCancellationRequested();

            var fileName =
                Path.GetFileNameWithoutExtension(mp4File);

            var audioPath =
                Path.Combine(_paths.Audio, $"{fileName}.wav");

            if (File.Exists(audioPath))
            {
                continue;
            }

            LogResumingFromRecording(mp4File);

            using var scope = _scopeFactory.CreateScope();

            var pipeline = scope.ServiceProvider
                .GetRequiredService<IPipelineOrchestrator>();

            await pipeline.ProcessFromRecordingAsync(
                mp4File,
                ct);
        }
    }

    /// <summary>
    /// Processes audio files waiting for transcription.
    /// </summary>
    private async Task ProcessPendingAudioAsync(
        CancellationToken ct)
    {
        var audioFiles = Directory.GetFiles(
            _paths.Audio,
            "*.wav");

        foreach (var audioFile in audioFiles)
        {
            ct.ThrowIfCancellationRequested();

            var fileName =
                Path.GetFileNameWithoutExtension(audioFile);

            var transcriptPath = Path.Combine(
                _paths.Transcripts,
                $"{fileName}.txt");

            if (File.Exists(transcriptPath))
            {
                continue;
            }

            LogResumingFromAudio(audioFile);

            using var scope = _scopeFactory.CreateScope();

            var pipeline = scope.ServiceProvider
                .GetRequiredService<IPipelineOrchestrator>();

            await pipeline.ProcessFromAudioAsync(
                audioFile,
                ct);
        }
    }

    /// <summary>
    /// Processes transcript files waiting for summarization.
    /// </summary>
    private async Task ProcessPendingTranscriptsAsync(
        CancellationToken ct)
    {
        var transcriptFiles = Directory.GetFiles(
            _paths.Transcripts,
            "*.txt");

        foreach (var transcriptFile in transcriptFiles)
        {
            ct.ThrowIfCancellationRequested();

            var fileName =
                Path.GetFileNameWithoutExtension(transcriptFile);

            var summaryPath = Path.Combine(
                _paths.Summaries,
                $"{fileName}_summary.txt");

            if (File.Exists(summaryPath))
            {
                continue;
            }

            LogResumingFromTranscript(transcriptFile);

            using var scope = _scopeFactory.CreateScope();

            var pipeline = scope.ServiceProvider
                .GetRequiredService<IPipelineOrchestrator>();

            await pipeline.ProcessFromTranscriptAsync(
                transcriptFile,
                ct);
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Information,
        Message = "File watcher service started")]
    private partial void LogServiceStarted();

    [LoggerMessage(
        EventId = 5002,
        Level = LogLevel.Information,
        Message = "File watcher service stopped")]
    private partial void LogServiceStopped();

    [LoggerMessage(
        EventId = 5003,
        Level = LogLevel.Information,
        Message = "Resuming processing from recording file: {FilePath}")]
    private partial void LogResumingFromRecording(string filePath);

    [LoggerMessage(
        EventId = 5004,
        Level = LogLevel.Information,
        Message = "Resuming processing from audio file: {FilePath}")]
    private partial void LogResumingFromAudio(string filePath);

    [LoggerMessage(
        EventId = 5005,
        Level = LogLevel.Information,
        Message = "Resuming processing from transcript file: {FilePath}")]
    private partial void LogResumingFromTranscript(string filePath);

    [LoggerMessage(
        EventId = 5006,
        Level = LogLevel.Error,
        Message = "Error occurred while scanning folders")]
    private partial void LogScanError(Exception ex);

    [LoggerMessage(
        EventId = 5007,
        Level = LogLevel.Warning,
        Message = "Previous scan still running. Skipping current scan cycle")]
    private partial void LogScanSkipped();

    #endregion
}