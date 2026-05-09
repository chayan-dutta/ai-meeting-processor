using System.Diagnostics;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.Audio;

/// <summary>
/// Extracts audio from video files using FFmpeg and manages cleanup of source files.
/// </summary>
public partial class FfmpegAudioExtractor : IAudioExtractor
{
    private readonly StoragePaths _paths;
    private readonly ILogger<FfmpegAudioExtractor> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="FfmpegAudioExtractor"/>.
    /// </summary>
    public FfmpegAudioExtractor(
        IOptions<StoragePaths> options,
        ILogger<FfmpegAudioExtractor> logger)
    {
        _paths = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Extracts mono WAV audio from the provided video file and deletes the source video upon completion.
    /// </summary>
    public async Task<string> ExtractAsync(ProcessingContext context)
    {
        var outputPath = Path.Combine(_paths.Audio, $"{context.BaseFileName}.wav");

        LogAudioExtractionStarted(context.VideoPath, outputPath);

        try
        {
            await RunFfmpegExtraction(context.VideoPath, outputPath);

            LogAudioExtractionCompleted(outputPath);

            DeleteSourceVideo(context.VideoPath);

            return outputPath;
        }
        catch (Exception ex)
        {
            LogAudioExtractionError(ex);
            throw;
        }
    }

    /// <summary>
    /// Runs the FFmpeg process to extract audio from video.
    /// </summary>
    /// <param name="videoPath">Path to the source video file.</param>
    /// <param name="outputPath">Path where the extracted audio will be saved.</param>
    /// <exception cref="InvalidOperationException">Thrown when FFmpeg process fails.</exception>
    private async Task RunFfmpegExtraction(string videoPath, string outputPath)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                Arguments = $"-i \"{videoPath}\" -vn -acodec pcm_s16le -ar 16000 -ac 1 \"{outputPath}\" -y",
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();

        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            LogFfmpegFailed(error);
            throw new InvalidOperationException("FFmpeg audio extraction failed");
        }
    }

    /// <summary>
    /// Deletes the source video file after successful audio extraction.
    /// </summary>
    /// <param name="videoPath">Path to the video file to delete.</param>
    private void DeleteSourceVideo(string videoPath)
    {
        try
        {
            if (File.Exists(videoPath))
            {
                LogDeletingSourceVideo(videoPath);
                File.Delete(videoPath);
                LogSourceVideoDeleted(videoPath);
            }
        }
        catch (Exception ex)
        {
            LogSourceVideoDeletionFailed(ex, videoPath);
            // Continue processing even if deletion fails
        }
    }

    #region Logging

    /// <summary>
    /// Logs the start of audio extraction.
    /// </summary>
    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Information,
        Message = "Starting audio extraction. Input: {InputPath}, Output: {OutputPath}")]
    private partial void LogAudioExtractionStarted(string inputPath, string outputPath);

    /// <summary>
    /// Logs successful completion of audio extraction.
    /// </summary>
    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Information,
        Message = "Audio extraction completed successfully. Output: {OutputPath}")]
    private partial void LogAudioExtractionCompleted(string outputPath);

    /// <summary>
    /// Logs FFmpeg process failure.
    /// </summary>
    [LoggerMessage(
        EventId = 2003,
        Level = LogLevel.Error,
        Message = "FFmpeg failed with error: {Error}")]
    private partial void LogFfmpegFailed(string error);

    /// <summary>
    /// Logs errors during audio extraction.
    /// </summary>
    [LoggerMessage(
        EventId = 2004,
        Level = LogLevel.Error,
        Message = "Error during audio extraction")]
    private partial void LogAudioExtractionError(Exception ex);

    /// <summary>
    /// Logs the start of source video deletion.
    /// </summary>
    [LoggerMessage(
        EventId = 2005,
        Level = LogLevel.Information,
        Message = "Deleting source video file: {VideoPath}")]
    private partial void LogDeletingSourceVideo(string videoPath);

    /// <summary>
    /// Logs successful deletion of source video.
    /// </summary>
    [LoggerMessage(
        EventId = 2006,
        Level = LogLevel.Information,
        Message = "Source video file deleted successfully: {VideoPath}")]
    private partial void LogSourceVideoDeleted(string videoPath);

    /// <summary>
    /// Logs failure to delete source video.
    /// </summary>
    [LoggerMessage(
        EventId = 2007,
        Level = LogLevel.Warning,
        Message = "Failed to delete source video file: {VideoPath}")]
    private partial void LogSourceVideoDeletionFailed(Exception ex, string videoPath);

    #endregion
}