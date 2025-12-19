using FindThatBook.Api.Models;

namespace FindThatBook.Api.Services;

/// <summary>
/// Service for searching and fetching book data from Open Library API
/// </summary>
public interface IOpenLibraryService
{
    /// <summary>
    /// Searches Open Library for books matching the query
    /// </summary>
    /// <param name="title">Book title to search for</param>
    /// <param name="author">Author name to search for</param>
    /// <param name="keywords">Keywords for fallback search when title/author are null</param>
    /// <param name="limit">Maximum number of results</param>
    /// <returns>List of matching books</returns>
    Task<List<OpenLibraryBook>> SearchBooksAsync(string? title, string? author, List<string>? keywords = null, int limit = 10);

    /// <summary>
    /// Gets the cover image URL for a book
    /// </summary>
    /// <param name="coverId">The cover ID from search results</param>
    /// <param name="size">Size: S (small), M (medium), L (large)</param>
    /// <returns>Cover image URL or null if no cover</returns>
    string? GetCoverUrl(int? coverId, string size = "M");
}
