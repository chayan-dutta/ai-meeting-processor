using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using System.Diagnostics;

namespace AIMeetingProcessor.Worker.Infrastructure.Transcription;

/// <summary>
/// Transcribes audio files using Whisper CLI.
/// </summary>
public partial class WhisperTranscriber : ITranscriber
{
    private readonly ILogger<WhisperTranscriber> _logger;

    public WhisperTranscriber(ILogger<WhisperTranscriber> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Generates a transcript from the provided audio file.
    /// </summary>
    public async Task<string> TranscribeAsync(ProcessingContext context)
    {
        LogTranscriptionStarted(context.AudioPath);

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "whisper",
                    Arguments = $"\"{context.AudioPath}\" --model small --output_format txt --language en",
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
                LogWhisperFailed(error);
                throw new Exception("Transcription failed");
            }

            var transcriptFile = Path.ChangeExtension(context.AudioPath, ".txt");

            if (!File.Exists(transcriptFile))
            {
                LogTranscriptMissing(transcriptFile);
                throw new Exception("Transcript file not generated");
            }

            var transcript = await File.ReadAllTextAsync(transcriptFile);

            LogTranscriptionCompleted(transcriptFile);

            return transcript;
        }
        catch (Exception ex)
        {
            LogTranscriptionError(ex);
            throw;
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 3001,
        Level = LogLevel.Information,
        Message = "Transcription started for audio: {AudioPath}")]
    private partial void LogTranscriptionStarted(string audioPath);

    [LoggerMessage(
        EventId = 3002,
        Level = LogLevel.Information,
        Message = "Transcription completed. Output file: {TranscriptFile}")]
    private partial void LogTranscriptionCompleted(string transcriptFile);

    [LoggerMessage(
        EventId = 3003,
        Level = LogLevel.Error,
        Message = "Whisper failed with error: {Error}")]
    private partial void LogWhisperFailed(string error);

    [LoggerMessage(
        EventId = 3004,
        Level = LogLevel.Error,
        Message = "Transcript file missing: {TranscriptFile}")]
    private partial void LogTranscriptMissing(string transcriptFile);

    [LoggerMessage(
        EventId = 3005,
        Level = LogLevel.Error,
        Message = "Error during transcription")]
    private partial void LogTranscriptionError(Exception ex);

    #endregion
}