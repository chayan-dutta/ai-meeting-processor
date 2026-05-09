using AIMeetingProcessor.Worker.Domain.Interfaces;
using AIMeetingProcessor.Worker.Domain.Models;
using Microsoft.Extensions.Options;

namespace AIMeetingProcessor.Worker.Infrastructure.Summarization;

/// <summary>
/// Generates summaries from meeting transcripts using Ollama Phi-3.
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
    /// </param>
    /// <param name="logger">
    /// Logger instance.
    /// </param>
    /// <param name="options">
    /// Ollama configuration settings.
    /// </param>
    public OllamaSummarizer(
        HttpClient httpClient,
        ILogger<OllamaSummarizer> logger,
        IOptions<OllamaSettings> options)
    {
        _httpClient = httpClient;
        _logger = logger;
        _settings = options.Value;
    }

    /// <summary>
    /// Generates a structured summary from the transcript.
    /// </summary>
    /// <param name="context">
    /// Current processing context.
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
    public async Task<string> SummarizeAsync(
        ProcessingContext context)
    {
        if (string.IsNullOrWhiteSpace(context.Transcript))
        {
            throw new ArgumentException(
                "Transcript is empty.");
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
                    temperature = 0.2,
                    num_predict = 600
                }
            };

            var apiUrl =
                $"{_settings.ApiEndpoint}/api/generate";

            LogSendingRequest(apiUrl);

            var response =
                await _httpClient.PostAsJsonAsync(
                    apiUrl,
                    request);

            if (!response.IsSuccessStatusCode)
            {
                var error =
                    await response.Content.ReadAsStringAsync();

                LogOllamaFailed(error);

                throw new InvalidOperationException(
                    "Summarization request failed.");
            }

            var result =
                await response.Content
                    .ReadFromJsonAsync<OllamaResponse>();

            if (result is null ||
                string.IsNullOrWhiteSpace(result.Response))
            {
                LogEmptySummary();

                return "No summary generated.";
            }

            LogSummarizationCompleted(
                result.Response.Length);

            return result.Response.Trim();
        }
        catch (Exception ex)
        {
            LogSummarizationError(ex);
            throw;
        }
    }

    /// <summary>
    /// Represents Ollama API response.
    /// </summary>
    private sealed class OllamaResponse
    {
        /// <summary>
        /// Gets or sets generated response text.
        /// </summary>
        public string Response { get; set; } = string.Empty;
    }

    #region Logging

    [LoggerMessage(
        EventId = 4001,
        Level = LogLevel.Information,
        Message = "Summarization started using model: {Model}")]
    private partial void LogSummarizationStarted(
        string model);

    [LoggerMessage(
        EventId = 4002,
        Level = LogLevel.Information,
        Message = "Summarization completed successfully. Summary length: {Length}")]
    private partial void LogSummarizationCompleted(
        int length);

    [LoggerMessage(
        EventId = 4003,
        Level = LogLevel.Error,
        Message = "Ollama API failed: {Error}")]
    private partial void LogOllamaFailed(
        string error);

    [LoggerMessage(
        EventId = 4004,
        Level = LogLevel.Error,
        Message = "Error occurred during summarization")]
    private partial void LogSummarizationError(
        Exception ex);

    [LoggerMessage(
        EventId = 4005,
        Level = LogLevel.Information,
        Message = "Sending summarization request to: {ApiUrl}")]
    private partial void LogSendingRequest(
        string apiUrl);

    [LoggerMessage(
        EventId = 4006,
        Level = LogLevel.Warning,
        Message = "Ollama returned an empty summary")]
    private partial void LogEmptySummary();

    #endregion
}