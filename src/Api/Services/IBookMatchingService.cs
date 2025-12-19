using FindThatBook.Api.Models;

namespace FindThatBook.Api.Services;

/// <summary>
/// Service for ranking book candidates and generating explanations
/// </summary>
public interface IBookMatchingService
{
    /// <summary>
    /// Ranks book candidates based on match quality with the extracted query
    /// </summary>
    /// <param name="query">The structured query extracted by AI</param>
    /// <param name="candidates">Book candidates from Open Library</param>
    /// <returns>Ranked list of book results with explanations</returns>
    List<BookSearchResult> RankCandidates(ExtractedQuery query, List<OpenLibraryBook> candidates);
}
