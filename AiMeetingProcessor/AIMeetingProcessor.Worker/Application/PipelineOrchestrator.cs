using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using AIMeetingProcessor.Worker.Domain.Entities;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using AIMeetingProcessor.Worker.Infrastructure.DbRepositories;

namespace AIMeetingProcessor.Worker.Application;

/// <summary>
/// Coordinates media processing pipeline execution.
/// </summary>
public partial class PipelineOrchestrator(
    IFileHandler fileHandler,
    IAudioExtractor audioExtractor,
    ITranscriber transcriber,
    ISummarizer summarizer,
    IMeetingJobRepository meetingJobRepository,
    ILogger<PipelineOrchestrator> logger)
    : IPipelineOrchestrator
{
    private readonly IFileHandler _fileHandler = fileHandler;
    private readonly IAudioExtractor _audioExtractor = audioExtractor;
    private readonly ITranscriber _transcriber = transcriber;
    private readonly ISummarizer _summarizer = summarizer;
    private readonly IMeetingJobRepository _meetingJobRepository = meetingJobRepository;
    private readonly ILogger<PipelineOrchestrator> _logger = logger;

    /// <summary>
    /// Processes a recording file through the complete pipeline: audio extraction,
    /// transcription, and summary generation. Updates job status in the database.
    /// </summary>
    /// <param name="mp4Path">Path to the MP4 recording file.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    /// <exception cref="InvalidOperationException">Thrown when the meeting job is not found.</exception>
    public async Task ProcessFromRecordingAsync(
        string mp4Path,
        CancellationToken cancellationToken)
    {
        PipelineStarted(_logger, mp4Path);

        MeetingJob? job = null;

        try
        {
            job = await LoadMeetingJobAsync(mp4Path);

            await UpdateStatusAsync(job, JobStatuses.Processing);
            job.StartedAtUtc = DateTime.UtcNow;
            await _meetingJobRepository.SaveChangesAsync();

            var context = await _fileHandler.CreateFromRecordingAsync(mp4Path);

            // Phase 1: Audio Extraction
            await ExtractAudioPhaseAsync(context, job);

            // Phase 2: Transcription
            await TranscriptionPhaseAsync(context, job);

            // Phase 3: Summary Generation
            await SummaryGenerationPhaseAsync(context, job);

            // Finalization
            job.CompletedAtUtc = DateTime.UtcNow;
            await UpdateStatusAsync(job, JobStatuses.Completed);

            PipelineCompleted(_logger, mp4Path);
        }
        catch (Exception ex)
        {
            await HandleProcessingErrorAsync(job, ex);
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
            var context = await _fileHandler
                .CreateFromAudioAsync(audioPath);

            context.Transcript = await _transcriber
                .TranscribeAsync(context);

            await _fileHandler.DeleteAudioAsync(context);

            context.Summary = await _summarizer
                .SummarizeAsync(context);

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
            var context = await _fileHandler
                .CreateFromTranscriptAsync(transcriptPath);

            context.Summary = await _summarizer
                .SummarizeAsync(context);

            await _fileHandler.SaveSummaryAsync(context);

            PipelineCompleted(_logger, transcriptPath);
        }
        catch (Exception ex)
        {
            PipelineFailed(_logger, ex, transcriptPath);

            throw;
        }
    }

    #region Private Methods

    /// <summary>
    /// Loads the meeting job from the repository by the stored file name.
    /// </summary>
    /// <param name="mp4Path">Path to the MP4 file.</param>
    /// <returns>The meeting job entity.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the job is not found.</exception>
    private async Task<MeetingJob> LoadMeetingJobAsync(string mp4Path)
    {
        var storedFileName = Path.GetFileName(mp4Path);
        LogLoadingMeetingJob(storedFileName);

        var job = await _meetingJobRepository.GetByStoredFileNameAsync(storedFileName);

        if (job == null)
        {
            throw new InvalidOperationException(
                $"Meeting job not found for file '{storedFileName}'.");
        }

        LogMeetingJobLoaded(storedFileName, job.Id);
        return job;
    }

    /// <summary>
    /// Executes the audio extraction phase: extracts audio from the recording and deletes the source.
    /// </summary>
    private async Task ExtractAudioPhaseAsync(ProcessingContext context, MeetingJob job)
    {
        LogPhaseStarted(nameof(ExtractAudioPhaseAsync));

        context.AudioPath = await _audioExtractor.ExtractAsync(context);
        await _fileHandler.DeleteRecordingAsync(context);

        LogPhaseCompleted(nameof(ExtractAudioPhaseAsync));
    }

    /// <summary>
    /// Executes the transcription phase: transcribes audio and saves the result to the database.
    /// </summary>
    private async Task TranscriptionPhaseAsync(ProcessingContext context, MeetingJob job)
    {
        LogPhaseStarted(nameof(TranscriptionPhaseAsync));

        await UpdateStatusAsync(job, JobStatuses.Transcribing);

        context.Transcript = await _transcriber.TranscribeAsync(context);

        job.Transcript = context.Transcript;
        await _meetingJobRepository.SaveChangesAsync();

        await _fileHandler.DeleteAudioAsync(context);

        LogPhaseCompleted(nameof(TranscriptionPhaseAsync));
    }

    /// <summary>
    /// Executes the summary generation phase: generates a summary and saves it to a file.
    /// </summary>
    private async Task SummaryGenerationPhaseAsync(ProcessingContext context, MeetingJob job)
    {
        LogPhaseStarted(nameof(SummaryGenerationPhaseAsync));

        await UpdateStatusAsync(job, JobStatuses.GeneratingSummary);

        context.Summary = await _summarizer.SummarizeAsync(context);
        await _fileHandler.SaveSummaryAsync(context);

        job.Summary = context.Summary;

        LogPhaseCompleted(nameof(SummaryGenerationPhaseAsync));
    }

    /// <summary>
    /// Handles errors that occur during processing by updating the job status and recording error details.
    /// </summary>
    private async Task HandleProcessingErrorAsync(MeetingJob? job, Exception ex)
    {
        if (job == null)
        {
            LogErrorNoJobContext(ex);
            return;
        }

        LogPhaseError(ex.Message);

        job.ErrorMessage = ex.Message;
        await UpdateStatusAsync(job, JobStatuses.Failed);
    }

    /// <summary>
    /// Updates the status of a meeting job and persists changes.
    /// </summary>
    private async Task UpdateStatusAsync(
        MeetingJob job,
        string status)
    {
        job.Status = status;
        await _meetingJobRepository.UpdateAsync(job);
        await _meetingJobRepository.SaveChangesAsync();
        
        LogStatusUpdated(job.Id, status);
    }

    #endregion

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

    /// <summary>
    /// Logs loading of a meeting job.
    /// </summary>
    [LoggerMessage(
        EventId = 4,
        Level = LogLevel.Information,
        Message = "Loading meeting job for recorded file: {StoredFileName}")]
    private partial void LogLoadingMeetingJob(string storedFileName);

    /// <summary>
    /// Logs successful load of a meeting job.
    /// </summary>
    [LoggerMessage(
        EventId = 5,
        Level = LogLevel.Information,
        Message = "Meeting job loaded successfully. JobId: {JobId}, FileName: {FileName}")]
    private partial void LogMeetingJobLoaded(string fileName, Guid jobId);

    /// <summary>
    /// Logs the start of a processing phase.
    /// </summary>
    [LoggerMessage(
        EventId = 6,
        Level = LogLevel.Information,
        Message = "Processing phase started: {PhaseName}")]
    private partial void LogPhaseStarted(string phaseName);

    /// <summary>
    /// Logs successful completion of a processing phase.
    /// </summary>
    [LoggerMessage(
        EventId = 7,
        Level = LogLevel.Information,
        Message = "Processing phase completed: {PhaseName}")]
    private partial void LogPhaseCompleted(string phaseName);

    /// <summary>
    /// Logs an error that occurred during a processing phase.
    /// </summary>
    [LoggerMessage(
        EventId = 8,
        Level = LogLevel.Error,
        Message = "Error occurred during phase execution: {ErrorMessage}")]
    private partial void LogPhaseError(string errorMessage);

    /// <summary>
    /// Logs when an error occurs but no job context is available.
    /// </summary>
    [LoggerMessage(
        EventId = 9,
        Level = LogLevel.Error,
        Message = "Processing error occurred with no job context")]
    private partial void LogErrorNoJobContext(Exception ex);

    /// <summary>
    /// Logs job status updates.
    /// </summary>
    [LoggerMessage(
        EventId = 10,
        Level = LogLevel.Information,
        Message = "Job status updated. JobId: {JobId}, Status: {Status}")]
    private partial void LogStatusUpdated(Guid jobId, string status);

    #endregion
}