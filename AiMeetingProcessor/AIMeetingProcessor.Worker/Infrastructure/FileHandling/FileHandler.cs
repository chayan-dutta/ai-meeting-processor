using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.FileHandling;

/// <summary>
/// Handles file preparation, cleanup,
/// archival and persistence operations.
/// </summary>
public partial class FileHandler : IFileHandler
{
    private readonly StoragePaths _paths;
    private readonly ILogger<FileHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileHandler"/> class.
    /// </summary>
    public FileHandler(
        IOptions<StoragePaths> options,
        ILogger<FileHandler> logger)
    {
        _paths = options.Value;
        _logger = logger;

        Directory.CreateDirectory(_paths.Recordings);
        Directory.CreateDirectory(_paths.Audio);
        Directory.CreateDirectory(_paths.Transcripts);
        Directory.CreateDirectory(_paths.Summaries);
        Directory.CreateDirectory(_paths.Archive);
    }

    /// <inheritdoc />
    public Task<ProcessingContext> CreateFromRecordingAsync(string recordingPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(recordingPath);

        var context = new ProcessingContext
        {
            VideoPath = recordingPath,
            BaseFileName = fileName,

            AudioPath = Path.Combine(
                _paths.Audio,
                $"{fileName}.wav"),

            AudioExtractionCompleted = false,
            TranscriptionCompleted = false,
            SummarizationCompleted = false
        };

        LogContextCreated(recordingPath);

        return Task.FromResult(context);
    }

    /// <inheritdoc />
    public async Task<ProcessingContext> CreateFromAudioAsync(string audioPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(audioPath);

        var transcriptPath = Path.Combine(
            _paths.Transcripts,
            $"{fileName}.txt");

        var transcript = string.Empty;

        if (File.Exists(transcriptPath))
        {
            transcript = await File.ReadAllTextAsync(transcriptPath);
        }

        var context = new ProcessingContext
        {
            AudioPath = audioPath,
            Transcript = transcript,
            BaseFileName = fileName,

            AudioExtractionCompleted = true,
            TranscriptionCompleted = !string.IsNullOrWhiteSpace(transcript),
            SummarizationCompleted = false
        };

        LogContextCreated(audioPath);

        return context;
    }

    /// <inheritdoc />
    public async Task<ProcessingContext> CreateFromTranscriptAsync(string transcriptPath)
    {
        var fileName = Path.GetFileNameWithoutExtension(transcriptPath);

        var transcript = await File.ReadAllTextAsync(transcriptPath);

        var context = new ProcessingContext
        {
            Transcript = transcript,
            BaseFileName = fileName,

            AudioExtractionCompleted = true,
            TranscriptionCompleted = true,
            SummarizationCompleted = false
        };

        LogContextCreated(transcriptPath);

        return context;
    }

    /// <inheritdoc />
    public Task DeleteRecordingAsync(ProcessingContext context)
    {
        if (!string.IsNullOrWhiteSpace(context.VideoPath) &&
            File.Exists(context.VideoPath))
        {
            File.Delete(context.VideoPath);

            LogRecordingDeleted(context.VideoPath);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DeleteAudioAsync(ProcessingContext context)
    {
        if (!string.IsNullOrWhiteSpace(context.AudioPath) &&
            File.Exists(context.AudioPath))
        {
            File.Delete(context.AudioPath);

            LogAudioDeleted(context.AudioPath);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task SaveSummaryAsync(ProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.Summary))
        {
            throw new InvalidOperationException(
                "Summary content is empty.");
        }

        var summaryPath = Path.Combine(
            _paths.Summaries,
            $"{context.BaseFileName}_summary.txt");

        await File.WriteAllTextAsync(
            summaryPath,
            context.Summary);

        context.SummarizationCompleted = true;

        LogSummarySaved(summaryPath);

        await ArchiveCompletedFilesAsync(context, summaryPath);
    }

    /// <summary>
    /// Archives completed processing files.
    /// </summary>
    private async Task ArchiveCompletedFilesAsync(
        ProcessingContext context,
        string summaryPath)
    {
        var archiveFolder = Path.Combine(
            _paths.Archive,
            context.BaseFileName);

        Directory.CreateDirectory(archiveFolder);

        var transcriptPath = Path.Combine(
            _paths.Transcripts,
            $"{context.BaseFileName}.txt");

        if (File.Exists(transcriptPath))
        {
            var archivedTranscriptPath = Path.Combine(
                archiveFolder,
                Path.GetFileName(transcriptPath));

            File.Move(
                transcriptPath,
                archivedTranscriptPath,
                true);

            LogFileArchived(transcriptPath);
        }

        if (File.Exists(summaryPath))
        {
            var archivedSummaryPath = Path.Combine(
                archiveFolder,
                Path.GetFileName(summaryPath));

            File.Move(
                summaryPath,
                archivedSummaryPath,
                true);

            LogFileArchived(summaryPath);
        }

        await Task.CompletedTask;
    }

    #region Logging

    [LoggerMessage(
        EventId = 6001,
        Level = LogLevel.Information,
        Message = "Processing context created for {FilePath}")]
    private partial void LogContextCreated(string filePath);

    [LoggerMessage(
        EventId = 6002,
        Level = LogLevel.Information,
        Message = "Recording deleted: {FilePath}")]
    private partial void LogRecordingDeleted(string filePath);

    [LoggerMessage(
        EventId = 6003,
        Level = LogLevel.Information,
        Message = "Audio deleted: {FilePath}")]
    private partial void LogAudioDeleted(string filePath);

    [LoggerMessage(
        EventId = 6004,
        Level = LogLevel.Information,
        Message = "Summary saved: {SummaryPath}")]
    private partial void LogSummarySaved(string summaryPath);

    [LoggerMessage(
        EventId = 6005,
        Level = LogLevel.Information,
        Message = "Archived file: {FilePath}")]
    private partial void LogFileArchived(string filePath);

    #endregion
}