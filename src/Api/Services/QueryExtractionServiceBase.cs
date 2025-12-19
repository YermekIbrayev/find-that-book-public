using System.Text.Json;
using FindThatBook.Api.Models;

namespace FindThatBook.Api.Services;

/// <summary>
/// Base class for query extraction services implementing the Template Method pattern.
/// Provides shared logic for LLM-based query extraction.
/// </summary>
public abstract class QueryExtractionServiceBase : IQueryExtractionService
{
    /// <summary>
    /// The prompt template used to instruct the LLM for query extraction
    /// </summary>
    protected const string ExtractionPrompt = @"
You are a book search assistant. Extract structured information from the user's messy search query.

Input query: {0}

Extract and return a JSON object with these fields:
- title: The book title if mentioned (can be partial)
- author: The author name if mentioned (can be partial, e.g., just last name)
- keywords: Array of other relevant terms (edition type, year, format, character names, etc.)
- year: Publication year if mentioned as a 4-digit number

Rules:
1. If a field is not present in the query, set it to null
2. Common patterns: ""tolkien hobbit"" = author + title, ""tale two cities"" = partial title
3. Character names like ""huckleberry"" or ""bennet"" are keywords, not authors
4. Words like ""illustrated"", ""deluxe"", ""hardcover"" are keywords

Return ONLY valid JSON, no other text.";

    /// <summary>
    /// Stop words to filter out in fallback extraction
    /// </summary>
    protected static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "that", "this", "about", "with", "from", "for",
        "and", "or", "but", "in", "on", "at", "to", "of", "is", "was", "book", "story"
    };

    public async Task<ExtractedQuery> ExtractQueryAsync(string messyInput)
    {
        if (string.IsNullOrWhiteSpace(messyInput))
        {
            return new ExtractedQuery();
        }

        try
        {
            var prompt = string.Format(ExtractionPrompt, messyInput);
            var responseText = await CallLLMAsync(prompt);
            var cleanedText = CleanMarkdownResponse(responseText);

            LogResponse(cleanedText);

            return ParseResponse(cleanedText);
        }
        catch (Exception ex)
        {
            LogWarning(ex);
            return FallbackExtraction(messyInput);
        }
    }

    /// <summary>
    /// Abstract method to call the specific LLM implementation
    /// </summary>
    /// <param name="prompt">The formatted prompt to send to the LLM</param>
    /// <returns>The raw response text from the LLM</returns>
    protected abstract Task<string> CallLLMAsync(string prompt);

    /// <summary>
    /// Log the LLM response for debugging
    /// </summary>
    protected abstract void LogResponse(string response);

    /// <summary>
    /// Log a warning when LLM call fails
    /// </summary>
    protected abstract void LogWarning(Exception ex);

    /// <summary>
    /// Cleans markdown code block formatting from LLM response
    /// </summary>
    protected static string CleanMarkdownResponse(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        var result = text;

        if (result.StartsWith("```json"))
        {
            result = result.Substring(7);
        }
        if (result.StartsWith("```"))
        {
            result = result.Substring(3);
        }
        if (result.EndsWith("```"))
        {
            result = result.Substring(0, result.Length - 3);
        }

        return result.Trim();
    }

    /// <summary>
    /// Parses the JSON response into an ExtractedQuery
    /// </summary>
    protected static ExtractedQuery ParseResponse(string json)
    {
        var extracted = JsonSerializer.Deserialize<LLMExtractionResponse>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return new ExtractedQuery
        {
            Title = extracted?.Title,
            Author = extracted?.Author,
            Keywords = extracted?.Keywords ?? new List<string>(),
            Year = extracted?.Year
        };
    }

    /// <summary>
    /// Fallback extraction when LLM fails - filters stop words and returns as keywords
    /// </summary>
    protected virtual ExtractedQuery FallbackExtraction(string input)
    {
        var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !StopWords.Contains(w) && w.Length > 2)
            .ToList();

        return new ExtractedQuery
        {
            Title = null,
            Author = null,
            Keywords = words
        };
    }

    /// <summary>
    /// Response structure from LLM
    /// </summary>
    protected class LLMExtractionResponse
    {
        public string? Title { get; set; }
        public string? Author { get; set; }
        public List<string>? Keywords { get; set; }
        public int? Year { get; set; }
    }
}
