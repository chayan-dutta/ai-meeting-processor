using System.Diagnostics;

namespace AIMeetingProcessor.Worker.Services;

/// <summary>
/// Background service responsible for monitoring a folder for new MP4 files,
/// ensuring they are ready for processing, and delegating them to the processing pipeline.
/// </summary>
public partial class FileWatcherService : BackgroundService
{
    private readonly ILogger<FileWatcherService> _logger;
    private readonly string _uploadFolder;
    private readonly string _processingFolder;

    /// <summary>
    /// Maintains a list of files that have already been picked for processing
    /// to prevent duplicate execution within the same service lifecycle.
    /// </summary>
    private readonly HashSet<string> _processedFiles = new();

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="logger"></param>
    public FileWatcherService(ILogger<FileWatcherService> logger)
    {
        _logger = logger;

        _uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Recordings");
        _processingFolder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Processing");

        Directory.CreateDirectory(_uploadFolder);
        Directory.CreateDirectory(_processingFolder);
    }

    /// <summary>
    /// Triggered when the service starts.
    /// </summary>
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        LogServiceStarting();
        return base.StartAsync(cancellationToken);
    }

    /// <summary>
    /// Main execution loop. Periodically scans the upload folder
    /// for new MP4 files and processes them.
    /// </summary>
    /// <param name="stoppingToken">Token to signal service shutdown.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ScanForMp4Files();
            }
            catch (Exception ex)
            {
                LogScanError(ex);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }

        LogServiceStopped();
    }

    /// <summary>
    /// Triggered when the service is stopping.
    /// </summary>
    public override Task StopAsync(CancellationToken cancellationToken)
    {
        LogServiceStopping();
        return base.StopAsync(cancellationToken);
    }

    /// <summary>
    /// Scans the upload directory for MP4 files and initiates processing
    /// for newly detected files.
    /// </summary>
    private void ScanForMp4Files()
    {
        LogWatchingFolder(_uploadFolder);

        var mp4Files = Directory
            .GetFiles(_uploadFolder, "*.mp4", SearchOption.TopDirectoryOnly)
            .ToList();

        foreach (var file in mp4Files)
        {
            if (_processedFiles.Contains(file))
                continue;

            _processedFiles.Add(file);

            _ = Task.Run(async () =>
            {
                try
                {
                    var fileName = Path.GetFileName(file);

                    await WaitForFileReadyAsync(file);

                    var destinationPath = Path.Combine(_processingFolder, fileName);

                    File.Move(file, destinationPath);

                    var fileSize = new FileInfo(destinationPath).Length;

                    LogMp4Detected(fileName, fileSize);

                    await ProcessVideoAsync(destinationPath);
                }
                catch (Exception ex)
                {
                    LogScanError(ex);
                }
            });
        }

        var existingFiles = mp4Files.ToHashSet();
        var removedFiles = _processedFiles.Where(f => !existingFiles.Contains(f)).ToList();

        foreach (var file in removedFiles)
        {
            _processedFiles.Remove(file);
            LogFileRemoved(Path.GetFileName(file));
        }
    }

    /// <summary>
    /// Waits until the specified file is no longer locked and is safe to read.
    /// This ensures the file has been completely written before processing.
    /// </summary>
    /// <param name="filePath">Path of the file to check.</param>
    private static async Task WaitForFileReadyAsync(string filePath)
    {
        while (true)
        {
            try
            {
                using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
                break;
            }
            catch
            {
                await Task.Delay(1000);
            }
        }
    }

    /// <summary>
    /// Handles the processing of a video file.
    /// This method serves as the entry point for future pipeline steps
    /// such as audio extraction and transcription.
    /// </summary>
    /// <param name="filePath">Path of the video file to process.</param>
    private async Task ProcessVideoAsync(string filePath)
    {
        var fileName = Path.GetFileName(filePath);

        _logger.LogInformation("Processing started for {FileName}", fileName);

        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("File not found: {FileName}", fileName);
                return;
            }

            var fileInfo = new FileInfo(filePath);

            _logger.LogInformation(
                "File details -> Name: {FileName}, Size: {Size} bytes, Created: {Created}",
                fileInfo.Name,
                fileInfo.Length,
                fileInfo.CreationTimeUtc);

            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(filePath);

            var audioPath = Path.Combine(_processingFolder, $"{fileNameWithoutExt}.wav");
            var transcriptPath = Path.Combine(_processingFolder, $"{fileNameWithoutExt}.txt");
            var summaryPath = Path.Combine(_processingFolder, $"{fileNameWithoutExt}_summary.txt");

            // Step 1: Audio extraction
            await ExtractAudioAsync(filePath, audioPath);

            // Step 2: Transcription
            var transcript = await TranscribeAsync(audioPath);
            await File.WriteAllTextAsync(transcriptPath, transcript);

            // Step 3: Summarization (NEW)
            var summary = await SummarizeAsync(transcript);
            await File.WriteAllTextAsync(summaryPath, summary);

            _logger.LogInformation("Processing completed for {FileName}", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing failed for {FileName}", fileName);
        }
    }

    private async Task ExtractAudioAsync(string inputPath, string outputPath)
    {
        var fileName = Path.GetFileName(inputPath);

        _logger.LogInformation("Audio extraction started for {FileName}", fileName);

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = $"-i \"{inputPath}\" -vn -acodec pcm_s16le -ar 16000 -ac 1 \"{outputPath}\" -y",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();

            var stdError = await process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogError(
                    "FFmpeg failed for {FileName}. Error: {Error}",
                    fileName,
                    stdError);

                throw new Exception("Audio extraction failed");
            }

            _logger.LogInformation(
                "Audio extracted successfully for {FileName} -> {Output}",
                fileName,
                outputPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during audio extraction for {FileName}", fileName);
            throw;
        }
    }

    private async Task<string> TranscribeAsync(string audioPath)
    {
        var fileName = Path.GetFileName(audioPath);

        _logger.LogInformation("Transcription started for {FileName}", fileName);

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "whisper", // or full path if needed
                    Arguments = $"\"{audioPath}\" --model small --output_format txt --language en",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();

            var stdError = await process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                _logger.LogError(
                    "Whisper failed for {FileName}. Error: {Error}",
                    fileName,
                    stdError);

                throw new Exception("Transcription failed");
            }

            // Whisper generates .txt automatically
            var transcriptFile = Path.ChangeExtension(audioPath, ".txt");

            if (!File.Exists(transcriptFile))
            {
                throw new Exception("Transcript file not generated");
            }

            var transcript = await File.ReadAllTextAsync(transcriptFile);

            _logger.LogInformation("Transcription completed for {FileName}", fileName);

            return transcript;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during transcription for {FileName}", fileName);
            throw;
        }
    }

    private async Task<string> SummarizeAsync(string transcript)
    {
        _logger.LogInformation("Summarization started");

        try
        {
            using var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };

            var request = new
            {
                model = "llama3", // make sure this model is pulled in Ollama
                prompt = $@"
You are an assistant that summarizes meeting transcripts.

Provide:
1. Key discussion points
2. Decisions made
3. Action items

Transcript:
{transcript}
",
                stream = false
            };

            var response = await httpClient.PostAsJsonAsync(
                "http://localhost:11434/api/generate",
                request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("Ollama API failed: {Error}", error);
                throw new Exception("Summarization failed");
            }

            var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();

            _logger.LogInformation("Summarization completed");

            return result?.response ?? "No summary generated";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during summarization");
            throw;
        }
    }

    private class OllamaResponse
    {
        public string response { get; set; } = string.Empty;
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
        Message = "Error while scanning or processing files")]
    private partial void LogScanError(Exception ex);

    #endregion
}