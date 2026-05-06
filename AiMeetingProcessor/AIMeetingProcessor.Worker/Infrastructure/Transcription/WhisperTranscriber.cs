using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace AIMeetingProcessor.Worker.Infrastructure.Transcription;

/// <summary>
/// Provides transcription functionality using the Whisper CLI.
/// </summary>
public partial class WhisperTranscriber : ITranscriber
{
    private readonly ILogger<WhisperTranscriber> _logger;
    private readonly TranscriptionOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="WhisperTranscriber"/> class.
    /// </summary>
    /// <param name="options">Transcription configuration options.</param>
    /// <param name="logger">Logger instance.</param>
    public WhisperTranscriber(
        IOptions<TranscriptionOptions> options,
        ILogger<WhisperTranscriber> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Transcribes the audio file specified in the processing context.
    /// </summary>
    /// <param name="context">Processing context containing audio file path.</param>
    /// <returns>Transcript text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when transcription fails or output is missing.</exception>
    public async Task<string> TranscribeAsync(ProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.AudioPath))
        {
            throw new ArgumentException("Audio path is not set in the processing context.");
        }

        LogTranscriptionStarted(context.AudioPath, _options.Model, _options.Language);

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = _options.WhisperPath,
                    Arguments =
                        $"\"{context.AudioPath}\" " +
                        $"--model {_options.Model} " +
                        $"--output_format txt " +
                        $"--language {_options.Language}",
                    RedirectStandardError = true,
                    RedirectStandardOutput = false,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();

            var stdError = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                LogWhisperFailed(stdError);
                throw new InvalidOperationException("Whisper transcription process failed.");
            }

            var transcriptFile = Path.ChangeExtension(context.AudioPath, ".txt");

            if (!File.Exists(transcriptFile))
            {
                LogTranscriptMissing(transcriptFile);
                throw new InvalidOperationException("Transcript file was not generated.");
            }

            var transcript = await File.ReadAllTextAsync(transcriptFile);

            LogTranscriptionCompleted(transcriptFile, transcript.Length);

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
        EventId = 3101,
        Level = LogLevel.Information,
        Message = "Transcription started for audio: {AudioPath}, Model: {Model}, Language: {Language}")]
    private partial void LogTranscriptionStarted(string audioPath, string model, string language);

    [LoggerMessage(
        EventId = 3102,
        Level = LogLevel.Information,
        Message = "Transcription completed. File: {TranscriptFile}, Length: {Length}")]
    private partial void LogTranscriptionCompleted(string transcriptFile, int length);

    [LoggerMessage(
        EventId = 3103,
        Level = LogLevel.Error,
        Message = "Whisper process failed. Error: {Error}")]
    private partial void LogWhisperFailed(string error);

    [LoggerMessage(
        EventId = 3104,
        Level = LogLevel.Error,
        Message = "Transcript file not found: {TranscriptFile}")]
    private partial void LogTranscriptMissing(string transcriptFile);

    [LoggerMessage(
        EventId = 3105,
        Level = LogLevel.Error,
        Message = "Error occurred during transcription")]
    private partial void LogTranscriptionError(Exception ex);

    #endregion
}