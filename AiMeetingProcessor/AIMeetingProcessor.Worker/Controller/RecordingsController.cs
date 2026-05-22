
using AIMeetingProcessor.Worker.Domain.DTOs;
using AIMeetingProcessor.Worker.Domain.Entities;
using AIMeetingProcessor.Worker.Infrastructure.DbRepositories;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// API controller for handling meeting recording uploads.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public partial class RecordingsController(
    IConfiguration configuration,
    ILogger<RecordingsController> logger,
    IMeetingJobRepository meetingJobRepository) : ControllerBase
{
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<RecordingsController> _logger = logger;
    private readonly IMeetingJobRepository _meetingJobRepository = meetingJobRepository;

    private const int MaxFileSizeBytes = 2_000_000_000; // 2 GB
    private const int FileBufferSize = 81920; // 80 KB
    private const string AllowedExtension = ".mp4";
    private const string UploadingExtension = ".uploading";

    /// <summary>
    /// Test endpoint to verify that the Meeting Processor Worker is running.
    /// </summary>
    /// <returns></returns>
    [HttpGet]
    public IActionResult GetStatus()
    {
        return Ok("Meeting Processor Worker is running.");
    }

    /// <summary>
    /// Uploads a recording file to the configured recordings directory.
    /// Files are written to a temporary file with .uploading extension and renamed upon completion.
    /// </summary>
    /// <param name="file">The recording file to upload.</param>
    /// <returns>
    /// An <see cref="IActionResult"/> with upload status.
    /// Returns 200 OK on success with the assigned file name and job id.
    /// Returns 400 Bad Request if file is invalid or missing.
    /// Returns 500 Internal Server Error on configuration or processing errors.
    /// </returns>
    [HttpPost("upload")]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        try
        {
            if (!ValidateFile(file, out var validationError))
            {
                LogFileValidationFailed(validationError);
                return BadRequest(validationError);
            }

            var recordingsPath = GetRecordingsPath();
            if (recordingsPath == null)
            {
                LogRecordingsPathNotConfigured();
                return StatusCode(500, "Recordings path is not configured.");
            }

            Directory.CreateDirectory(recordingsPath);

            var fileName = GenerateFileName();

            var tempFilePath = Path.Combine(
                recordingsPath,
                $"{fileName}{UploadingExtension}");

            var finalFilePath = Path.Combine(
                recordingsPath,
                fileName);

            LogUploadStarted(fileName);

            await WriteFileAsync(file, tempFilePath);

            System.IO.File.Move(tempFilePath, finalFilePath, true);

            // CREATE DB JOB
            var meetingJob = new MeetingJob
            {
                Id = Guid.NewGuid(),
                OriginalFileName = file.FileName,
                StoredFileName = fileName,
                Status = JobStatuses.Uploaded,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _meetingJobRepository.AddAsync(meetingJob);
            await _meetingJobRepository.SaveChangesAsync();

            LogUploadCompleted(fileName);

            var response = new UploadRecordingResponseDto
            {
                JobId = meetingJob.Id,
                Status = meetingJob.Status
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            LogUploadError(ex);

            return StatusCode(500, new
            {
                Message = "Upload failed.",
                Error = ex.Message
            });
        }
    }

    /// <summary>
    /// Validates the uploaded file for correct format and size.
    /// </summary>
    /// <param name="file">The file to validate.</param>
    /// <param name="errorMessage">Output error message if validation fails.</param>
    /// <returns>True if file is valid; otherwise false.</returns>
    private static bool ValidateFile(IFormFile? file, out string errorMessage)
    {
        if (file == null || file.Length == 0)
        {
            errorMessage = "No file uploaded.";
            return false;
        }

        var extension = Path.GetExtension(file.FileName);

        if (!extension.Equals(
                AllowedExtension,
                StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Only {AllowedExtension} files are allowed.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Retrieves the configured recordings path from configuration.
    /// </summary>
    /// <returns>The recordings path, or null if not configured.</returns>
    private string? GetRecordingsPath()
    {
        return _configuration["StoragePaths:Recordings"];
    }

    /// <summary>
    /// Generates a unique file name for the uploaded recording.
    /// </summary>
    /// <returns>A unique MP4 file name with timestamp and GUID.</returns>
    private static string GenerateFileName()
    {
        return
            $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid()}{AllowedExtension}";
    }

    /// <summary>
    /// Writes the uploaded file to disk asynchronously.
    /// </summary>
    /// <param name="file">The file to write.</param>
    /// <param name="filePath">The destination file path.</param>
    private static async Task WriteFileAsync(
        IFormFile file,
        string filePath)
    {
        await using var stream = new FileStream(
            filePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            FileBufferSize,
            useAsync: true);

        await file.CopyToAsync(stream);
    }

    #region Logging

    /// <summary>
    /// Logs that a file upload has started.
    /// </summary>
    [LoggerMessage(
        EventId = 6001,
        Level = LogLevel.Information,
        Message = "Recording upload started: {FileName}")]
    private partial void LogUploadStarted(string fileName);

    /// <summary>
    /// Logs successful completion of a file upload.
    /// </summary>
    [LoggerMessage(
        EventId = 6002,
        Level = LogLevel.Information,
        Message = "Recording uploaded successfully: {FileName}")]
    private partial void LogUploadCompleted(string fileName);

    /// <summary>
    /// Logs file validation failure.
    /// </summary>
    [LoggerMessage(
        EventId = 6003,
        Level = LogLevel.Warning,
        Message = "File validation failed: {ValidationError}")]
    private partial void LogFileValidationFailed(string validationError);

    /// <summary>
    /// Logs that the recordings path is not configured.
    /// </summary>
    [LoggerMessage(
        EventId = 6004,
        Level = LogLevel.Error,
        Message = "Recordings path is not configured in application settings")]
    private partial void LogRecordingsPathNotConfigured();

    /// <summary>
    /// Logs errors during file upload.
    /// </summary>
    [LoggerMessage(
        EventId = 6005,
        Level = LogLevel.Error,
        Message = "Error uploading recording")]
    private partial void LogUploadError(Exception ex);

    #endregion
}