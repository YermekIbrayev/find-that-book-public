namespace FindThatBook.Api.Models;

/// <summary>
/// Structured data extracted from messy query by AI
/// </summary>
public record ExtractedQuery
{
    /// <summary>
    /// Extracted book title (may be partial or normalized)
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Extracted author name
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// Additional keywords extracted from the query
    /// </summary>
    public List<string> Keywords { get; init; } = new();

    /// <summary>
    /// Year if mentioned in the query
    /// </summary>
    public int? Year { get; init; }

    /// <summary>
    /// Whether extraction was successful
    /// </summary>
    public bool IsValid => !string.IsNullOrWhiteSpace(Title) || !string.IsNullOrWhiteSpace(Author);
}
