using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using AIMeetingProcessor.Worker.Infrastructure.Configuration;

namespace AIMeetingProcessor.Worker.Infrastructure.Summarization;

/// <summary>
/// Generates summaries from meeting transcripts using Ollama AI models.
/// Reads configuration from appsettings.json through dependency injection.
/// </summary>
public partial class OllamaSummarizer : ISummarizer
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OllamaSummarizer> _logger;
    private readonly OllamaSettings _settings;

    /// <summary>
    /// Initializes a new instance of the <see cref="OllamaSummarizer"/> class.
    /// </summary>
    /// <param name="httpClient">
    /// HTTP client used for Ollama API communication.
    /// Configured with endpoint and timeout from settings.
    /// </param>
    /// <param name="logger">
    /// Logger instance for recording operations.
    /// </param>
    /// <param name="options">
    /// Ollama configuration settings loaded from appsettings.json.
    /// </param>
    public OllamaSummarizer(
        HttpClient httpClient,
        ILogger<OllamaSummarizer> logger,
        IOptions<OllamaSettings> options)
    {
        _httpClient = httpClient;
        _logger = logger;
        _settings = options.Value;

        LogInitialized(_settings.Model, _settings.ApiEndpoint);
    }

    /// <summary>
    /// Generates a structured summary from the transcript.
    /// </summary>
    /// <param name="context">
    /// Current processing context containing the transcript.
    /// </param>
    /// <returns>
    /// Generated summary text.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown when transcript is empty.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when summarization fails.
    /// </exception>
    public async Task<string> SummarizeAsync(ProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.Transcript))
        {
            throw new ArgumentException("Transcript is empty.");
        }

        LogSummarizationStarted(_settings.Model);

        try
        {
            var prompt = string.Format(
                _settings.SummarizationPrompt,
                context.Transcript);

            var request = new
            {
                model = _settings.Model,
                prompt,
                stream = false,
                options = new
                {
                    temperature = _settings.Temperature,
                    num_predict = _settings.MaxTokens
                }
            };

            var apiUrl = $"{_settings.ApiEndpoint}/api/generate";

            LogSendingRequest(apiUrl, _settings.Model);

            var response = await _httpClient.PostAsJsonAsync(apiUrl, request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                LogOllamaFailed((int)response.StatusCode, error);
                throw new InvalidOperationException("Summarization request failed.");
            }

            var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();

            if (result is null || string.IsNullOrWhiteSpace(result.Response))
            {
                LogEmptySummary();
                return "No summary generated.";
            }

            var summary = result.Response.Trim();
            LogSummarizationCompleted(summary.Length);

            return summary;
        }
        catch (HttpRequestException ex)
        {
            LogHttpError(ex, _settings.ApiEndpoint);
            throw new InvalidOperationException(
                $"Failed to connect to Ollama API at {_settings.ApiEndpoint}. Ensure Ollama is running.",
                ex);
        }
        catch (Exception ex)
        {
            LogSummarizationError(ex);
            throw;
        }
    }

    /// <summary>
    /// Represents Ollama API response structure.
    /// </summary>
    private sealed class OllamaResponse
    {
        /// <summary>
        /// Gets or sets the generated response text from Ollama.
        /// </summary>
        public string Response { get; set; } = string.Empty;
    }

    #region Logging

    /// <summary>
    /// Logs initialization of the summarizer with settings.
    /// </summary>
    [LoggerMessage(
        EventId = 4000,
        Level = LogLevel.Information,
        Message = "OllamaSummarizer initialized. Model: {Model}, Endpoint: {Endpoint}")]
    private partial void LogInitialized(string model, string endpoint);

    /// <summary>
    /// Logs the start of summarization.
    /// </summary>
    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Summarization started using model: {Model}")]
    private partial void LogSummarizationStarted(string model);

    /// <summary>
    /// Logs successful completion of summarization.
    /// </summary>
    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Information,
        Message = "Summarization completed successfully. Summary length: {Length} characters")]
    private partial void LogSummarizationCompleted(int length);

    /// <summary>
    /// Logs Ollama API failures.
    /// </summary>
    [LoggerMessage(
        EventId = 4003,
        Level = LogLevel.Error,
        Message = "Ollama API failed with status {StatusCode}: {Error}")]
    private partial void LogOllamaFailed(int statusCode, string error);

    /// <summary>
    /// Logs general errors during summarization.
    /// </summary>
    [LoggerMessage(
        EventId = 4004,
        Level = LogLevel.Error,
        Message = "Error occurred during summarization")]
    private partial void LogSummarizationError(Exception ex);

    /// <summary>
    /// Logs when sending request to Ollama API.
    /// </summary>
    [LoggerMessage(
        EventId = 4005,
        Level = LogLevel.Information,
        Message = "Sending summarization request to {ApiUrl} using model {Model}")]
    private partial void LogSendingRequest(string apiUrl, string model);

    /// <summary>
    /// Logs when Ollama returns empty summary.
    /// </summary>
    [LoggerMessage(
        EventId = 4006,
        Level = LogLevel.Warning,
        Message = "Ollama returned an empty summary")]
    private partial void LogEmptySummary();

    /// <summary>
    /// Logs HTTP connection errors.
    /// </summary>
    [LoggerMessage(
        EventId = 4007,
        Level = LogLevel.Error,
        Message = "HTTP error connecting to Ollama at {Endpoint}")]
    private partial void LogHttpError(Exception ex, string endpoint);

    #endregion
}