using FindThatBook.Api.Models;

namespace FindThatBook.Api.Services;

/// <summary>
/// Service for AI-powered query extraction from messy user input
/// </summary>
public interface IQueryExtractionService
{
    /// <summary>
    /// Extracts structured book query data from messy plain-text input
    /// </summary>
    /// <param name="messyInput">The raw user query (e.g., "tolkien hobbit illustrated deluxe 1937")</param>
    /// <returns>Structured extraction with title, author, and keywords</returns>
    Task<ExtractedQuery> ExtractQueryAsync(string messyInput);
}
