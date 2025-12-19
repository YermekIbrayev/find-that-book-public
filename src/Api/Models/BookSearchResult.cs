namespace FindThatBook.Api.Models;

/// <summary>
/// Represents a book match result with explanation
/// </summary>
public record BookSearchResult
{
    /// <summary>
    /// Book title
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Primary author name
    /// </summary>
    public required string Author { get; init; }

    /// <summary>
    /// First publication year
    /// </summary>
    public int? FirstPublishYear { get; init; }

    /// <summary>
    /// URL to book cover image
    /// </summary>
    public string? CoverUrl { get; init; }

    /// <summary>
    /// Open Library work URL
    /// </summary>
    public required string OpenLibraryUrl { get; init; }

    /// <summary>
    /// Open Library work key (e.g., /works/OL45883W)
    /// </summary>
    public required string WorkKey { get; init; }

    /// <summary>
    /// One-sentence explanation of why this book matched
    /// </summary>
    public required string Explanation { get; init; }

    /// <summary>
    /// Match confidence level (1-5, where 1 is highest confidence)
    /// </summary>
    public int MatchLevel { get; init; }
}
