using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace AIMeetingProcessor.Worker.Services;

/// <summary>
/// Background service responsible for monitoring a folder for new MP4 files,
/// ensuring they are ready for processing, and delegating them to the processing pipeline.
/// </summary>
public partial class FileWatcherService : BackgroundService
{
    private readonly IPipelineOrchestrator _pipeline;
    private readonly StoragePaths _paths;
    private readonly ILogger<FileWatcherService> _logger;

    private readonly ConcurrentDictionary<string, bool> _processingFiles = new();

    public FileWatcherService(
        IPipelineOrchestrator pipeline,
        IOptions<StoragePaths> options,
        ILogger<FileWatcherService> logger)
    {
        _pipeline = pipeline;
        _paths = options.Value;
        _logger = logger;

        Directory.CreateDirectory(_paths.Recordings);
    }

    /// <summary>
    /// Main execution loop that scans for new MP4 files.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogServiceStarted();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ScanAndProcessFiles(stoppingToken);
            }
            catch (Exception ex)
            {
                LogScanError(ex);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        LogServiceStopped();
    }

    private void ScanAndProcessFiles(CancellationToken ct)
    {
        var files = Directory.GetFiles(_paths.Recordings, "*.mp4");

        foreach (var file in files)
        {
            if (!_processingFiles.TryAdd(file, true))
                continue;

            LogFileDetected(file);

            _ = ProcessFileAsync(file, ct);
        }
    }

    private async Task ProcessFileAsync(string file, CancellationToken ct)
    {
        try
        {
            await _pipeline.ProcessAsync(file, ct);
        }
        catch (Exception ex)
        {
            LogProcessingError(file, ex);
        }
        finally
        {
            _processingFiles.TryRemove(file, out _);
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 5001,
        Level = LogLevel.Information,
        Message = "File watcher service started")]
    private partial void LogServiceStarted();

    [LoggerMessage(
        EventId = 5002,
        Level = LogLevel.Information,
        Message = "File watcher service stopped")]
    private partial void LogServiceStopped();

    [LoggerMessage(
        EventId = 5003,
        Level = LogLevel.Information,
        Message = "New file detected: {FilePath}")]
    private partial void LogFileDetected(string filePath);

    [LoggerMessage(
        EventId = 5004,
        Level = LogLevel.Error,
        Message = "Error during file scan")]
    private partial void LogScanError(Exception ex);

    [LoggerMessage(
        EventId = 5005,
        Level = LogLevel.Error,
        Message = "Error processing file: {FilePath}")]
    private partial void LogProcessingError(string filePath, Exception ex);

    #endregion
}