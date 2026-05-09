using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.Transcription;

/// <summary>
/// Provides transcription functionality using the Whisper CLI and manages cleanup of source audio files.
/// </summary>
public partial class WhisperTranscriber : ITranscriber
{
    private readonly ILogger<WhisperTranscriber> _logger;
    private readonly TranscriptionOptions _options;
    private readonly StoragePaths _storagePaths;
    private const int TranscriptionTimeoutMinutes = 30;
    private const int ProgressCheckIntervalSeconds = 30;

    /// <summary>
    /// Initializes a new instance of the <see cref="WhisperTranscriber"/> class.
    /// </summary>
    /// <param name="options">Transcription configuration options.</param>
    /// <param name="logger">Logger instance.</param>
    /// <param name="storagePaths">Storage paths configuration.</param>
    public WhisperTranscriber(
        IOptions<TranscriptionOptions> options,
        ILogger<WhisperTranscriber> logger,
        IOptions<StoragePaths> storagePaths)
    {
        _options = options.Value;
        _logger = logger;
        _storagePaths = storagePaths.Value;
    }

    /// <summary>
    /// Transcribes the audio file specified in the processing context using Python Whisper
    /// and deletes the source audio upon successful completion.
    /// </summary>
    /// <param name="context">Processing context containing audio file path.</param>
    /// <returns>Transcript text.</returns>
    /// <exception cref="ArgumentException">Thrown when audio path is missing.</exception>
    /// <exception cref="InvalidOperationException">Thrown when Whisper transcription fails.</exception>
    /// <exception cref="TimeoutException">Thrown when transcription exceeds timeout duration.</exception>
    public async Task<string> TranscribeAsync(ProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.AudioPath))
        {
            throw new ArgumentException("Audio path is not set in the processing context.");
        }

        LogTranscriptionStarted(context.AudioPath, _options.Model, _options.Language);

        try
        {
            var process = CreateWhisperProcess(context);
            var buffers = new ProcessBuffers();

            AttachProcessEventHandlers(process, buffers);

            LogWhisperProcessStarting();
            process.Start();
            LogWhisperProcessStarted(process.Id);

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await ExecuteWithTimeout(process);

            ValidateProcessCompletion(process, buffers);

            var transcriptPath = GetTranscriptFilePath(context.AudioPath);
            ValidateTranscriptFile(transcriptPath);

            var transcript = await File.ReadAllTextAsync(transcriptPath);
            LogTranscriptionCompleted(transcriptPath, transcript.Length);

            DeleteSourceAudio(context.AudioPath);

            return transcript;
        }
        catch (Exception ex)
        {
            LogTranscriptionError(ex);
            throw;
        }
    }

    #region Private Methods

    /// <summary>
    /// Creates a configured Whisper process.
    /// </summary>
    private Process CreateWhisperProcess(ProcessingContext context)
    {
        var arguments = BuildWhisperArguments(context);

        return new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _options.WhisperPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
    }

    /// <summary>
    /// Builds command-line arguments for the Whisper process.
    /// </summary>
    private string BuildWhisperArguments(ProcessingContext context)
    {
        return $"-m whisper " +
               $"\"{context.AudioPath}\" " +
               $"--model {_options.Model} " +
               $"--output_format txt " +
               $"--output_dir \"{_storagePaths.Transcripts}\" " +
               $"--language {_options.Language}";
    }

    /// <summary>
    /// Attaches event handlers to capture process output and error streams.
    /// </summary>
    private void AttachProcessEventHandlers(Process process, ProcessBuffers buffers)
    {
        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                buffers.Output.AppendLine(e.Data);
                LogWhisperOutput(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data))
            {
                return;
            }

            buffers.Error.AppendLine(e.Data);

            if (IsErrorLine(e.Data))
            {
                LogWhisperErrorOutput(e.Data);
            }
            else
            {
                LogWhisperOutput(e.Data);
            }
        };
    }

    /// <summary>
    /// Determines if a line contains error-related keywords.
    /// </summary>
    private static bool IsErrorLine(string line)
    {
        return line.Contains("error", StringComparison.OrdinalIgnoreCase) ||
               line.Contains("failed", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Executes the process with timeout and progress monitoring.
    /// </summary>
    private async Task ExecuteWithTimeout(Process process)
    {
        var monitoringTask = MonitorProgress(process);
        var waitForExitTask = process.WaitForExitAsync();

        var completedTask = await Task.WhenAny(
            waitForExitTask,
            Task.Delay(TimeSpan.FromMinutes(TranscriptionTimeoutMinutes)));

        if (completedTask != waitForExitTask)
        {
            KillProcess(process);
            LogTranscriptionTimedOut(process.StandardInput?.BaseStream?.ToString() ?? "unknown");
            throw new TimeoutException("Whisper transcription timed out.");
        }

        await waitForExitTask;
        await monitoringTask;
    }

    /// <summary>
    /// Monitors the running process and logs progress at intervals.
    /// </summary>
    private async Task MonitorProgress(Process process)
    {
        while (!process.HasExited)
        {
            LogTranscriptionInProgress("transcription in progress");
            await Task.Delay(TimeSpan.FromSeconds(ProgressCheckIntervalSeconds));
        }
    }

    /// <summary>
    /// Safely terminates the process tree.
    /// </summary>
    private static void KillProcess(Process process)
    {
        try
        {
            process.Kill(true);
        }
        catch
        {
            // Ignore process kill exceptions
        }
    }

    /// <summary>
    /// Validates that the process completed successfully.
    /// </summary>
    private void ValidateProcessCompletion(Process process, ProcessBuffers buffers)
    {
        if (process.ExitCode != 0)
        {
            LogWhisperFailed(buffers.Error.ToString());
            throw new InvalidOperationException("Whisper transcription process failed.");
        }
    }

    /// <summary>
    /// Gets the expected transcript file path based on audio file name.
    /// </summary>
    private string GetTranscriptFilePath(string audioPath)
    {
        var fileName = $"{Path.GetFileNameWithoutExtension(audioPath)}.txt";
        return Path.Combine(_storagePaths.Transcripts, fileName);
    }

    /// <summary>
    /// Validates that the transcript file exists.
    /// </summary>
    private void ValidateTranscriptFile(string transcriptPath)
    {
        if (!File.Exists(transcriptPath))
        {
            LogTranscriptMissing(transcriptPath);
            throw new InvalidOperationException("Transcript file was not generated.");
        }
    }

    /// <summary>
    /// Deletes the source audio file after successful transcription.
    /// </summary>
    /// <param name="audioPath">Path to the audio file to delete.</param>
    private void DeleteSourceAudio(string audioPath)
    {
        try
        {
            if (File.Exists(audioPath))
            {
                LogDeletingSourceAudio(audioPath);
                File.Delete(audioPath);
                LogSourceAudioDeleted(audioPath);
            }
        }
        catch (Exception ex)
        {
            LogSourceAudioDeletionFailed(ex, audioPath);
            // Continue processing even if deletion fails
        }
    }

    #endregion

    #region Helper Classes

    /// <summary>
    /// Holds output and error buffers from the Whisper process.
    /// </summary>
    private class ProcessBuffers
    {
        public StringBuilder Output { get; } = new();
        public StringBuilder Error { get; } = new();
    }

    #endregion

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

    [LoggerMessage(
        EventId = 3106,
        Level = LogLevel.Information,
        Message = "Transcription output - {Output}")]
    private partial void LogWhisperOutput(string output);

    [LoggerMessage(
        EventId = 3109,
        Level = LogLevel.Warning,
        Message = "Whisper Error Output: {Error}")]
    private partial void LogWhisperErrorOutput(string error);

    [LoggerMessage(
        EventId = 3111,
        Level = LogLevel.Error,
        Message = "Transcription timed out for audio: {AudioPath}")]
    private partial void LogTranscriptionTimedOut(string audioPath);

    [LoggerMessage(
        EventId = 3110,
        Level = LogLevel.Information,
        Message = "Transcription still in progress: {Status}")]
    private partial void LogTranscriptionInProgress(string status);

    [LoggerMessage(
        EventId = 3112,
        Level = LogLevel.Information,
        Message = "Whisper process starting")]
    private partial void LogWhisperProcessStarting();

    [LoggerMessage(
        EventId = 3107,
        Level = LogLevel.Information,
        Message = "Whisper process started with PID: {ProcessId}")]
    private partial void LogWhisperProcessStarted(int processId);

    /// <summary>
    /// Logs the start of source audio deletion.
    /// </summary>
    [LoggerMessage(
        EventId = 3113,
        Level = LogLevel.Information,
        Message = "Deleting source audio file: {AudioPath}")]
    private partial void LogDeletingSourceAudio(string audioPath);

    /// <summary>
    /// Logs successful deletion of source audio.
    /// </summary>
    [LoggerMessage(
        EventId = 3114,
        Level = LogLevel.Information,
        Message = "Source audio file deleted successfully: {AudioPath}")]
    private partial void LogSourceAudioDeleted(string audioPath);

    /// <summary>
    /// Logs failure to delete source audio.
    /// </summary>
    [LoggerMessage(
        EventId = 3115,
        Level = LogLevel.Warning,
        Message = "Failed to delete source audio file: {AudioPath}")]
    private partial void LogSourceAudioDeletionFailed(Exception ex, string audioPath);

    #endregion
}