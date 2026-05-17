using AIMeetingProcessor.Worker.Domain.DTOs;
using AIMeetingProcessor.Worker.Domain.Entities;
using AIMeetingProcessor.Worker.Infrastructure.DbRepositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace AIMeetingProcessor.Worker.Controller;

/// <summary>
/// API controller for retrieving meeting job status, results, and transcripts.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public partial class JobsController(
    IMeetingJobRepository meetingJobRepository,
    ILogger<JobsController> logger) : ControllerBase
{
    private readonly IMeetingJobRepository _meetingJobRepository = meetingJobRepository;
    private readonly ILogger<JobsController> _logger = logger;

    /// <summary>
    /// Retrieves the current status and summary of a meeting job.
    /// </summary>
    /// <param name="id">The meeting job identifier.</param>
    /// <returns>
    /// Returns the meeting job details if found.
    /// Returns 404 if the job does not exist.
    /// </returns>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            if (!ValidateJobId(id, out var validationError))
            {
                LogInvalidJobId(validationError);
                return BadRequest(validationError);
            }

            var job = await RetrieveJobAsync(id);

            if (job == null)
            {
                LogJobNotFound(id);
                return NotFound(CreateErrorResponse($"Meeting job '{id}' was not found."));
            }

            var response = MapToMeetingJobResponseDto(job);
            LogJobRetrieved(id, job.Status);

            return Ok(response);
        }
        catch (Exception ex)
        {
            LogGetJobError(ex, id);
            return StatusCode(500, CreateErrorResponse("Failed to retrieve meeting job.", ex.Message));
        }
    }

    /// <summary>
    /// Retrieves the full transcript of a meeting job.
    /// </summary>
    /// <param name="id">The meeting job identifier.</param>
    /// <returns>
    /// Returns the transcript if available.
    /// Returns 404 if the job or transcript does not exist.
    /// Returns 202 Accepted if the job is still processing.
    /// </returns>
    [HttpGet("{id:guid}/transcript")]
    public async Task<IActionResult> GetTranscript(Guid id)
    {
        try
        {
            if (!ValidateJobId(id, out var validationError))
            {
                LogInvalidJobId(validationError);
                return BadRequest(validationError);
            }

            var job = await RetrieveJobAsync(id);

            if (job == null)
            {
                LogTranscriptJobNotFound(id);
                return NotFound(CreateErrorResponse($"Meeting job '{id}' was not found."));
            }

            // Check if transcription is still in progress
            if (IsProcessing(job))
            {
                LogTranscriptStillProcessing(id, job.Status);
                return Accepted(CreateAcceptedResponse(job));
            }

            // Check if job failed
            if (IsFailed(job))
            {
                LogTranscriptUnavailable(id, job.ErrorMessage ?? "Unknown error");
                return StatusCode(422, CreateErrorResponse("Transcript unavailable. Job processing failed.", job.ErrorMessage));
            }

            // Check if transcript is available
            if (string.IsNullOrWhiteSpace(job.Transcript))
            {
                LogTranscriptNotGenerated(id);
                return NotFound(CreateErrorResponse("Transcript has not been generated yet."));
            }

            LogTranscriptRetrieved(id);

            var response = new TranscriptResponseDto
            {
                Id = job.Id,
                OriginalFileName = job.OriginalFileName,
                Status = job.Status,
                Transcript = job.Transcript,
                CompletedAtUtc = job.CompletedAtUtc
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            LogGetTranscriptError(ex, id);
            return StatusCode(500, CreateErrorResponse("Failed to retrieve transcript.", ex.Message));
        }
    }

    #region Private Methods

    /// <summary>
    /// Validates the provided job ID.
    /// </summary>
    private static bool ValidateJobId(Guid id, out string errorMessage)
    {
        if (id == Guid.Empty)
        {
            errorMessage = "Job ID cannot be empty.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Retrieves a job from the repository by ID.
    /// </summary>
    private async Task<Domain.Entities.MeetingJob?> RetrieveJobAsync(Guid id)
    {
        LogRetrievingJob(id);
        return await _meetingJobRepository.GetByIdAsync(id);
    }

    /// <summary>
    /// Maps a meeting job entity to the API response DTO.
    /// </summary>
    private static MeetingJobResponseDto MapToMeetingJobResponseDto(Domain.Entities.MeetingJob job)
    {
        return new MeetingJobResponseDto
        {
            Id = job.Id,
            OriginalFileName = job.OriginalFileName,
            Status = job.Status,
            Summary = job.Summary,
            ErrorMessage = job.ErrorMessage,
            CreatedAtUtc = job.CreatedAtUtc,
            StartedAtUtc = job.StartedAtUtc,
            CompletedAtUtc = job.CompletedAtUtc
        };
    }

    /// <summary>
    /// Determines if a job is still processing.
    /// </summary>
    private static bool IsProcessing(Domain.Entities.MeetingJob job)
    {
        return job.Status != JobStatuses.Completed && job.Status != JobStatuses.Failed;
    }

    /// <summary>
    /// Determines if a job processing failed.
    /// </summary>
    private static bool IsFailed(Domain.Entities.MeetingJob job)
    {
        return job.Status == JobStatuses.Failed;
    }

    /// <summary>
    /// Creates a standard error response object.
    /// </summary>
    private static object CreateErrorResponse(string message, string? error = null)
    {
        if (error == null)
        {
            return new { Message = message };
        }

        return new { Message = message, Error = error };
    }

    /// <summary>
    /// Creates an accepted response for jobs still processing.
    /// </summary>
    private static object CreateAcceptedResponse(Domain.Entities.MeetingJob job)
    {
        return new
        {
            Message = "Job is still processing. Check back later.",
            Status = job.Status,
            StartedAtUtc = job.StartedAtUtc
        };
    }

    #endregion

    #region Logging

    /// <summary>
    /// Logs successful retrieval of a meeting job.
    /// </summary>
    [LoggerMessage(
        EventId = 7001,
        Level = LogLevel.Information,
        Message = "Meeting job retrieved successfully. JobId: {JobId}, Status: {Status}")]
    private partial void LogJobRetrieved(Guid jobId, string status);

    /// <summary>
    /// Logs when a meeting job is not found.
    /// </summary>
    [LoggerMessage(
        EventId = 7002,
        Level = LogLevel.Warning,
        Message = "Meeting job not found. JobId: {JobId}")]
    private partial void LogJobNotFound(Guid jobId);

    /// <summary>
    /// Logs errors while retrieving a meeting job.
    /// </summary>
    [LoggerMessage(
        EventId = 7003,
        Level = LogLevel.Error,
        Message = "Error retrieving meeting job. JobId: {JobId}")]
    private partial void LogGetJobError(Exception ex, Guid jobId);

    /// <summary>
    /// Logs when a job ID is invalid.
    /// </summary>
    [LoggerMessage(
        EventId = 7004,
        Level = LogLevel.Warning,
        Message = "Invalid job ID provided: {ValidationError}")]
    private partial void LogInvalidJobId(string validationError);

    /// <summary>
    /// Logs the start of job retrieval.
    /// </summary>
    [LoggerMessage(
        EventId = 7005,
        Level = LogLevel.Information,
        Message = "Retrieving job details. JobId: {JobId}")]
    private partial void LogRetrievingJob(Guid jobId);

    /// <summary>
    /// Logs successful retrieval of a transcript.
    /// </summary>
    [LoggerMessage(
        EventId = 7006,
        Level = LogLevel.Information,
        Message = "Transcript retrieved successfully. JobId: {JobId}")]
    private partial void LogTranscriptRetrieved(Guid jobId);

    /// <summary>
    /// Logs when a transcript job is not found.
    /// </summary>
    [LoggerMessage(
        EventId = 7007,
        Level = LogLevel.Warning,
        Message = "Job not found for transcript request. JobId: {JobId}")]
    private partial void LogTranscriptJobNotFound(Guid jobId);

    /// <summary>
    /// Logs when transcript is still being generated.
    /// </summary>
    [LoggerMessage(
        EventId = 7008,
        Level = LogLevel.Information,
        Message = "Transcript still processing. JobId: {JobId}, Status: {Status}")]
    private partial void LogTranscriptStillProcessing(Guid jobId, string status);

    /// <summary>
    /// Logs when transcript is unavailable due to job failure.
    /// </summary>
    [LoggerMessage(
        EventId = 7009,
        Level = LogLevel.Warning,
        Message = "Transcript unavailable due to job failure. JobId: {JobId}, Error: {ErrorMessage}")]
    private partial void LogTranscriptUnavailable(Guid jobId, string errorMessage);

    /// <summary>
    /// Logs when transcript has not been generated yet.
    /// </summary>
    [LoggerMessage(
        EventId = 7010,
        Level = LogLevel.Information,
        Message = "Transcript not yet generated. JobId: {JobId}")]
    private partial void LogTranscriptNotGenerated(Guid jobId);

    /// <summary>
    /// Logs errors while retrieving a transcript.
    /// </summary>
    [LoggerMessage(
        EventId = 7011,
        Level = LogLevel.Error,
        Message = "Error retrieving transcript. JobId: {JobId}")]
    private partial void LogGetTranscriptError(Exception ex, Guid jobId);

    #endregion
}