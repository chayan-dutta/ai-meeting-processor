using AIMeetingProcessor.Worker.Domain.DTOs;
using AIMeetingProcessor.Worker.Infrastructure.DbRepositories;
using Microsoft.AspNetCore.Mvc;

namespace AIMeetingProcessor.Worker.Controller;


/// <summary>
/// API controller for retrieving meeting job status and results.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public partial class JobsController(
    IMeetingJobRepository meetingJobRepository,
    ILogger<JobsController> logger) : ControllerBase
{
    private readonly IMeetingJobRepository _meetingJobRepository =
        meetingJobRepository;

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
            var job = await _meetingJobRepository.GetByIdAsync(id);

            if (job == null)
            {
                LogJobNotFound(id);

                return NotFound(new
                {
                    Message = $"Meeting job '{id}' was not found."
                });
            }

            var response = new MeetingJobResponseDto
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

            LogJobRetrieved(id, job.Status);

            return Ok(response);
        }
        catch (Exception ex)
        {
            LogGetJobError(ex, id);

            return StatusCode(500, new
            {
                Message = "Failed to retrieve meeting job.",
                Error = ex.Message
            });
        }
    }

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

    #endregion
}