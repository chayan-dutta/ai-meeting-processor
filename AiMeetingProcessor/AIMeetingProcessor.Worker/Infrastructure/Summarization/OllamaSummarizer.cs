using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;

namespace AIMeetingProcessor.Worker.Infrastructure.Summarization;

/// <summary>
/// Generates summaries from transcripts using Ollama.
/// </summary>
public partial class OllamaSummarizer : ISummarizer
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OllamaSummarizer> _logger;

    public OllamaSummarizer(
        HttpClient httpClient,
        ILogger<OllamaSummarizer> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Produces a structured summary of the transcript.
    /// </summary>
    public async Task<string> SummarizeAsync(ProcessingContext context)
    {
        LogSummarizationStarted();

        try
        {
            var request = new
            {
                model = "llama3",
                prompt = $@"
Summarize the following meeting transcript.

Provide:
1. Key points
2. Decisions
3. Action items

Transcript:
{context.Transcript}",
                stream = false
            };

            var response = await _httpClient.PostAsJsonAsync(
                "http://localhost:11434/api/generate",
                request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                LogOllamaFailed(error);
                throw new Exception("Summarization failed");
            }

            var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();

            LogSummarizationCompleted();

            return result?.response ?? "No summary generated";
        }
        catch (Exception ex)
        {
            LogSummarizationError(ex);
            throw;
        }
    }

    private class OllamaResponse
    {
        public string response { get; set; } = string.Empty;
    }

    #region Logging

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Summarization started")]
    private partial void LogSummarizationStarted();

    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Information,
        Message = "Summarization completed")]
    private partial void LogSummarizationCompleted();

    [LoggerMessage(
        EventId = 4003,
        Level = LogLevel.Error,
        Message = "Ollama API failed: {Error}")]
    private partial void LogOllamaFailed(string error);

    [LoggerMessage(
        EventId = 4004,
        Level = LogLevel.Error,
        Message = "Error during summarization")]
    private partial void LogSummarizationError(Exception ex);

    #endregion
}