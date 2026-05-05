using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.FileHandling;

/// <summary>
/// Handles preparing input media files for processing and persisting processing outputs.
/// </summary>
public partial class FileHandler : IFileHandler
{
    private readonly StoragePaths _paths;
    private readonly ILogger<FileHandler> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileHandler"/> class and ensures configured storage directories exist.
    /// </summary>
    /// <param name="options">Configured <see cref="StoragePaths"/> wrapped in <see cref="IOptions{T}"/>.</param>
    /// <param name="logger">Logger used to record file handling operations.</param>
    public FileHandler(IOptions<StoragePaths> options, ILogger<FileHandler> logger)
    {
        _paths = options.Value;
        _logger = logger;

        LogEnsuringDirectories(_paths.Recordings, _paths.Processing, _paths.Output, _paths.Temp);

        Directory.CreateDirectory(_paths.Recordings);
        Directory.CreateDirectory(_paths.Processing);
        Directory.CreateDirectory(_paths.Output);
        Directory.CreateDirectory(_paths.Temp);
    }

    /// <summary>
    /// Prepares the specified input file for processing by waiting until it is ready and moving it into the processing folder.
    /// </summary>
    /// <param name="filePath">Full path to the source file.</param>
    /// <returns>
    /// A <see cref="Task{TResult}"/> that, when completed, returns a <see cref="ProcessingContext"/>
    /// containing the moved video path and base file name.
    /// </returns>
    public async Task<ProcessingContext> PrepareAsync(string filePath)
    {
        LogPreparingFile(filePath);

        await WaitForFileReadyAsync(filePath);

        var fileName = Path.GetFileName(filePath);
        var destPath = Path.Combine(_paths.Processing, fileName);

        LogMovingFile(filePath, destPath);
        File.Move(filePath, destPath, true);

        return new ProcessingContext
        {
            VideoPath = destPath,
            BaseFileName = Path.GetFileNameWithoutExtension(destPath)
        };
    }

    /// <summary>
    /// Saves processing outputs (transcript and summary) to the configured output folder.
    /// </summary>
    /// <param name="context">The <see cref="ProcessingContext"/> containing outputs to save.</param>
    /// <returns>A <see cref="Task"/> that completes when the outputs have been written.</returns>
    public async Task SaveOutputsAsync(ProcessingContext context)
    {
        var transcriptPath = Path.Combine(_paths.Output, $"{context.BaseFileName}.txt");
        var summaryPath = Path.Combine(_paths.Output, $"{context.BaseFileName}_summary.txt");

        LogSavingOutputs(context.BaseFileName, transcriptPath, summaryPath);

        try
        {
            await File.WriteAllTextAsync(transcriptPath, context.Transcript);
            await File.WriteAllTextAsync(summaryPath, context.Summary);

            LogOutputsSaved(context.BaseFileName);
        }
        catch (Exception ex)
        {
            LogSaveFailed(ex, context.BaseFileName);
            throw;
        }
    }

    /// <summary>
    /// Waits until the specified file is available for exclusive read access.
    /// </summary>
    /// <param name="filePath">Path to the file to wait for.</param>
    /// <returns>A <see cref="Task"/> that completes when the file is ready.</returns>
    private async Task WaitForFileReadyAsync(string filePath)
    {
        LogWaitingForFile(filePath);

        while (true)
        {
            try
            {
                using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
                LogFileReady(filePath);
                break;
            }
            catch (Exception ex)
            {
                LogFileNotReady(ex, filePath);
                await Task.Delay(1000);
            }
        }
    }

    #region LoggerMessage (High-performance logging)

    /// <summary>
    /// Logs that storage directories are being ensured.
    /// </summary>
    /// <param name="recordings">Recordings directory path.</param>
    /// <param name="processing">Processing directory path.</param>
    /// <param name="output">Output directory path.</param>
    /// <param name="temp">Temp directory path.</param>
    [LoggerMessage(
        EventId = 2001,
        Level = LogLevel.Information,
        Message = "Ensuring storage directories exist: Recordings={Recordings}, Processing={Processing}, Output={Output}, Temp={Temp}")]
    private partial void LogEnsuringDirectories(string recordings, string processing, string output, string temp);

    /// <summary>
    /// Logs that a file is being prepared for processing.
    /// </summary>
    /// <param name="filePath">The file path being prepared.</param>
    [LoggerMessage(
        EventId = 2002,
        Level = LogLevel.Information,
        Message = "Preparing file for processing: {FilePath}")]
    private partial void LogPreparingFile(string filePath);

    /// <summary>
    /// Logs a file move into the processing folder.
    /// </summary>
    /// <param name="source">Source file path.</param>
    /// <param name="destination">Destination file path.</param>
    [LoggerMessage(
        EventId = 2003,
        Level = LogLevel.Information,
        Message = "Moving file to processing folder: {Source} -> {Destination}")]
    private partial void LogMovingFile(string source, string destination);

    /// <summary>
    /// Logs that outputs are being saved for a given base file name.
    /// </summary>
    /// <param name="baseFileName">Base file name used for outputs.</param>
    /// <param name="transcriptPath">Path for the transcript file.</param>
    /// <param name="summaryPath">Path for the summary file.</param>
    [LoggerMessage(
        EventId = 2004,
        Level = LogLevel.Information,
        Message = "Saving outputs for {BaseFileName}: Transcript={TranscriptPath}, Summary={SummaryPath}")]
    private partial void LogSavingOutputs(string baseFileName, string transcriptPath, string summaryPath);

    /// <summary>
    /// Logs that outputs were saved successfully.
    /// </summary>
    /// <param name="baseFileName">Base file name used for outputs.</param>
    [LoggerMessage(
        EventId = 2005,
        Level = LogLevel.Information,
        Message = "Outputs saved for {BaseFileName}")]
    private partial void LogOutputsSaved(string baseFileName);

    /// <summary>
    /// Logs a failure saving outputs.
    /// </summary>
    /// <param name="ex">The exception encountered.</param>
    /// <param name="baseFileName">Base file name used for outputs.</param>
    [LoggerMessage(
        EventId = 2006,
        Level = LogLevel.Error,
        Message = "Failed to save outputs for {BaseFileName}")]
    private partial void LogSaveFailed(Exception ex, string baseFileName);

    /// <summary>
    /// Logs that the file wait loop has started.
    /// </summary>
    /// <param name="filePath">The file path being awaited.</param>
    [LoggerMessage(
        EventId = 2007,
        Level = LogLevel.Debug,
        Message = "Waiting for file to be ready: {FilePath}")]
    private partial void LogWaitingForFile(string filePath);

    /// <summary>
    /// Logs that the file is ready for processing.
    /// </summary>
    /// <param name="filePath">The file path that is ready.</param>
    [LoggerMessage(
        EventId = 2008,
        Level = LogLevel.Debug,
        Message = "File is ready: {FilePath}")]
    private partial void LogFileReady(string filePath);

    /// <summary>
    /// Logs that the file is not yet ready and will be retried.
    /// </summary>
    /// <param name="ex">The exception observed when attempting to open the file.</param>
    /// <param name="filePath">The file path that is not ready.</param>
    [LoggerMessage(
        EventId = 2009,
        Level = LogLevel.Trace,
        Message = "File not ready yet: {FilePath}. Retrying...")]
    private partial void LogFileNotReady(Exception ex, string filePath);

    #endregion
}