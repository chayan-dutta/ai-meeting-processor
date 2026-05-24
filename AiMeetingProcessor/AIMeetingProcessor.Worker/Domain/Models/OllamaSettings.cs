namespace AIMeetingProcessor.Worker.Infrastructure.Configuration;

/// <summary>
/// Configuration settings for Ollama API integration.
/// </summary>
public class OllamaSettings
{
    /// <summary>
    /// Gets or sets the base URL for the Ollama API endpoint.
    /// </summary>
    public string ApiEndpoint { get; set; } = "http://localhost:11434";

    /// <summary>
    /// Gets or sets the LLM model name to use for summarization.
    /// </summary>
    public string Model { get; set; } = "phi3";

    /// <summary>
    /// Gets or sets the prompt template for summarization.
    /// </summary>
    public string SummarizationPrompt { get; set; } = @"Summarize the following meeting transcript.

Provide:
1. Key points
2. Decisions
3. Action items

Transcript:
{0}";

    /// <summary>
    /// Gets or sets the temperature for model output (0.0 to 2.0).
    /// Lower values make output more focused and deterministic.
    /// </summary>
    public double Temperature { get; set; } = 0.2;

    /// <summary>
    /// Gets or sets the maximum number of tokens to predict.
    /// </summary>
    public int MaxTokens { get; set; } = 600;

    /// <summary>
    /// Gets or sets the request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 3000;
}