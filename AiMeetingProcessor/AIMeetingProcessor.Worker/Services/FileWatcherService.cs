using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIMeetingProcessor.Worker.Services;

/// <summary>
/// Background service that monitors a folder for new MP4 files and processes them.
/// </summary>
public partial class FileWatcherService : BackgroundService
{
    private readonly ILogger<FileWatcherService> _logger;
    private readonly string _uploadFolder;
    private readonly HashSet<string> _processedFiles = new();

    public FileWatcherService(ILogger<FileWatcherService> logger)
    {
        _logger = logger;

        // Define the upload folder path
        _uploadFolder = Path.Combine(
            Directory.GetCurrentDirectory(),
            "Assets",
            "Recordings"
        );

        // Ensure folder exists
        if (!Directory.Exists(_uploadFolder))
        {
            Directory.CreateDirectory(_uploadFolder);
            LogUploadFolderCreated(_uploadFolder);
        }
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        LogServiceStarting();
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ScanForMp4FilesAsync();
            }
            catch (Exception ex)
            {
                LogScanError(ex);
            }

            // Check for new files every 5 seconds
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        LogServiceStopped();
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        LogServiceStopping();
        return base.StopAsync(cancellationToken);
    }

    private async Task ScanForMp4FilesAsync()
    {
        LogWatchingFolder(_uploadFolder);

        // Get all .mp4 files in the upload folder
        var mp4Files = Directory
            .GetFiles(_uploadFolder, "*.mp4", SearchOption.TopDirectoryOnly)
            .ToList();

        // Process newly detected files
        foreach (var file in mp4Files)
        {
            if (_processedFiles.Contains(file))
                continue;

            _processedFiles.Add(file);

            var fileName = Path.GetFileName(file);
            var fileSize = new FileInfo(file).Length;

            LogMp4Detected(fileName, fileSize);

            // TODO: Add your processing logic here
            // Example: await ProcessVideoAsync(file);
        }

        // Clean up processed files that no longer exist
        var existingFiles = mp4Files.ToHashSet();
        var removedFiles = _processedFiles.Where(f => !existingFiles.Contains(f)).ToList();

        foreach (var file in removedFiles)
        {
            _processedFiles.Remove(file);
            LogFileRemoved(Path.GetFileName(file));
        }
    }

    #region Logging

    [LoggerMessage(
        EventId = 1001,
        Level = LogLevel.Information,
        Message = "FileWatcherService starting")]
    private partial void LogServiceStarting();

    [LoggerMessage(
        EventId = 1002,
        Level = LogLevel.Information,
        Message = "FileWatcherService stopping")]
    private partial void LogServiceStopping();

    [LoggerMessage(
        EventId = 1003,
        Level = LogLevel.Information,
        Message = "FileWatcherService stopped")]
    private partial void LogServiceStopped();

    [LoggerMessage(
        EventId = 1004,
        Level = LogLevel.Information,
        Message = "Watching folder: {UploadFolder}")]
    private partial void LogWatchingFolder(string uploadFolder);

    [LoggerMessage(
        EventId = 1005,
        Level = LogLevel.Information,
        Message = "Created upload folder: {UploadFolder}")]
    private partial void LogUploadFolderCreated(string uploadFolder);

    [LoggerMessage(
        EventId = 1006,
        Level = LogLevel.Information,
        Message = "New MP4 detected: {FileName} ({FileSizeBytes} bytes)")]
    private partial void LogMp4Detected(string fileName, long fileSizeBytes);

    [LoggerMessage(
        EventId = 1007,
        Level = LogLevel.Information,
        Message = "File removed from watch list: {FileName}")]
    private partial void LogFileRemoved(string fileName);

    [LoggerMessage(
        EventId = 1008,
        Level = LogLevel.Error,
        Message = "Error while scanning folder for MP4 files")]
    private partial void LogScanError(Exception ex);

    #endregion
}
