using System.Diagnostics;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.Audio;

/// <summary>
/// Extracts audio from video files using FFmpeg.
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
    /// Extracts mono WAV audio from the provided video file.
    /// </summary>
    public async Task<string> ExtractAsync(ProcessingContext context)
    {
        var outputPath = Path.Combine(_paths.Temp, $"{context.BaseFileName}.wav");

        LogAudioExtractionStarted(context.VideoPath, outputPath);

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = $"-i \"{context.VideoPath}\" -vn -acodec pcm_s16le -ar 16000 -ac 1 \"{outputPath}\" -y",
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
                throw new Exception("FFmpeg audio extraction failed");
            }

            LogAudioExtractionCompleted(outputPath);

            return outputPath;
        }
        catch (Exception ex)
        {
            LogAudioExtractionError(ex);
            throw;
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Information,
        Message = "Starting audio extraction. Input: {InputPath}, Output: {OutputPath}")]
    private partial void LogAudioExtractionStarted(string inputPath, string outputPath);

    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Information,
        Message = "Audio extraction completed successfully. Output: {OutputPath}")]
    private partial void LogAudioExtractionCompleted(string outputPath);

    [LoggerMessage(
        EventId = 2003,
        Level = LogLevel.Error,
        Message = "FFmpeg failed with error: {Error}")]
    private partial void LogFfmpegFailed(string error);

    [LoggerMessage(
        EventId = 2004,
        Level = LogLevel.Error,
        Message = "Error during audio extraction")]
    private partial void LogAudioExtractionError(Exception ex);

    #endregion
}