using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
    private readonly OllamaSettings _settings;

    /// <summary>
    /// Initializes a new instance of <see cref="OllamaSummarizer"/>.
    /// </summary>
    /// <param name="httpClient">HTTP client for API communication.</param>
    /// <param name="logger">Logger for recording operations.</param>
    /// <param name="options">Configured <see cref="OllamaSettings"/>.</param>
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
    /// Produces a structured summary of the transcript.
    /// </summary>
    public async Task<string> SummarizeAsync(ProcessingContext context)
    {
        LogSummarizationStarted();

        try
        {
            var prompt = string.Format(_settings.SummarizationPrompt, context.Transcript);

            var request = new
            {
                model = _settings.Model,
                prompt = prompt,
                stream = false
            };

            var apiUrl = $"{_settings.ApiEndpoint}/api/generate";
            var response = await _httpClient.PostAsJsonAsync(apiUrl, request);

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