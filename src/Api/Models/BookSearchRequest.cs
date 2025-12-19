namespace FindThatBook.Api.Models;

/// <summary>
/// Request model for book search endpoint
/// </summary>
public record BookSearchRequest
{
    /// <summary>
    /// The messy plain-text query containing title, author, and/or keywords
    /// </summary>
    public required string Query { get; init; }
}
