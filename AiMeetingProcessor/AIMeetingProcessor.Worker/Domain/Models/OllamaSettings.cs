namespace AIMeetingProcessor.Worker.Domain.Models;

/// <summary>
/// Configuration settings for Ollama integration.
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
    public string Model { get; set; } = "llama3";

    /// <summary>
    /// Gets or sets the prompt template for summarization.
    /// </summary>
    public string SummarizationPrompt { get; set; } = "Summarize this meeting";
}