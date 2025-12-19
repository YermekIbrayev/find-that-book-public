namespace FindThatBook.Api.Models;

/// <summary>
/// Configuration options for the Local LLM service
/// </summary>
public record LocalLLMOptions
{
    /// <summary>
    /// The model identifier to use for completions
    /// </summary>
    public string Model { get; init; } = "gpt-oss-20b";

    /// <summary>
    /// Maximum tokens in the response
    /// </summary>
    public int MaxTokens { get; init; } = 500;

    /// <summary>
    /// Temperature for response randomness (0.0 = deterministic, 1.0 = creative)
    /// </summary>
    public double Temperature { get; init; } = 0.1;
}
