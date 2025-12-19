using System.Text.RegularExpressions;
using FindThatBook.Api.Constants;
using FindThatBook.Api.Models;
using FuzzySharp;

namespace FindThatBook.Api.Services;

/// <summary>
/// Service for ranking book candidates and generating explanations
/// </summary>
public class BookMatchingService : IBookMatchingService
{
    private const int FuzzyMatchThreshold = 80;
    private const int MaxResults = 5;

    public List<BookSearchResult> RankCandidates(ExtractedQuery query, List<OpenLibraryBook> candidates)
    {
        if (candidates.Count == 0)
        {
            return new List<BookSearchResult>();
        }

        var results = new List<(OpenLibraryBook book, int matchLevel, string explanation)>();

        foreach (var book in candidates)
        {
            var (matchLevel, explanation) = DetermineMatchLevel(query, book);
            results.Add((book, matchLevel, explanation));
        }

        // Sort by match level (lower is better), then by edition count (higher is better)
        results = results
            .OrderBy(r => r.matchLevel)
            .ThenByDescending(r => r.book.EditionCount ?? 0)
            .Take(MaxResults)
            .ToList();

        return results.Select(r => CreateBookSearchResult(r.book, r.matchLevel, r.explanation)).ToList();
    }

    private (int matchLevel, string explanation) DetermineMatchLevel(ExtractedQuery query, OpenLibraryBook book)
    {
        var queryTitle = NormalizeString(query.Title);
        var queryAuthor = NormalizeString(query.Author);
        var bookTitle = NormalizeString(book.Title);
        var primaryAuthor = NormalizeString(book.PrimaryAuthor);

        // Level 1: Exact title + primary author match
        if (!string.IsNullOrEmpty(queryTitle) && !string.IsNullOrEmpty(queryAuthor))
        {
            var titleMatch = IsExactOrContainsMatch(bookTitle, queryTitle);
            var primaryAuthorMatch = IsAuthorMatch(primaryAuthor, queryAuthor);

            if (titleMatch && primaryAuthorMatch)
            {
                return (1, $"Exact title match; {book.PrimaryAuthor} is primary author.");
            }
        }

        // Level 2: Exact title + contributor match
        if (!string.IsNullOrEmpty(queryTitle) && !string.IsNullOrEmpty(queryAuthor))
        {
            var titleMatch = IsExactOrContainsMatch(bookTitle, queryTitle);
            var isContributor = book.AuthorName?.Skip(1).Any(a => IsAuthorMatch(NormalizeString(a), queryAuthor)) ?? false;

            if (titleMatch && isContributor)
            {
                var contributorName = book.AuthorName?.Skip(1).FirstOrDefault(a => IsAuthorMatch(NormalizeString(a), queryAuthor));
                return (2, $"Exact title match; {contributorName} listed as contributor.");
            }
        }

        // Level 3: Near-match title + author (requires BOTH title AND author in query)
        if (!string.IsNullOrEmpty(queryTitle) && !string.IsNullOrEmpty(queryAuthor))
        {
            var titleScore = Fuzz.PartialRatio(queryTitle, bookTitle);
            var authorScore = Fuzz.PartialRatio(queryAuthor, primaryAuthor);

            if (titleScore >= FuzzyMatchThreshold && authorScore >= FuzzyMatchThreshold)
            {
                // Check if it's truly a near-match (not exact)
                var isExactTitle = IsExactOrContainsMatch(bookTitle, queryTitle);
                var isExactAuthor = IsAuthorMatch(primaryAuthor, queryAuthor);

                if (!isExactTitle || !isExactAuthor)
                {
                    return (3, $"Near match: title similarity {titleScore}%, author similarity {authorScore}%.");
                }
                // If both are exact, fall back to Level 1 logic
                return (1, $"Exact title match; {book.PrimaryAuthor} is primary author.");
            }
        }

        // Level 4: Author-only fallback (no title provided)
        if (string.IsNullOrEmpty(queryTitle) && !string.IsNullOrEmpty(queryAuthor))
        {
            var authorMatch = IsAuthorMatch(primaryAuthor, queryAuthor);
            if (authorMatch)
            {
                return (4, $"Author match: works by {book.PrimaryAuthor}.");
            }
        }

        // Level 5: Multiple candidates / no clear match (title-only or weak matches)
        return (5, GenerateLevel5Explanation(query, book));
    }

    private string GenerateLevel5Explanation(ExtractedQuery query, OpenLibraryBook book)
    {
        var reasons = new List<string>();

        if (!string.IsNullOrEmpty(query.Title) && !string.IsNullOrEmpty(book.Title))
        {
            var titleScore = Fuzz.PartialRatio(NormalizeString(query.Title), NormalizeString(book.Title));
            if (titleScore > 50)
            {
                reasons.Add($"title similarity {titleScore}%");
            }
        }

        if (!string.IsNullOrEmpty(query.Author) && !string.IsNullOrEmpty(book.PrimaryAuthor))
        {
            var authorScore = Fuzz.PartialRatio(NormalizeString(query.Author), NormalizeString(book.PrimaryAuthor));
            if (authorScore > 50)
            {
                reasons.Add($"author similarity {authorScore}%");
            }
        }

        if (reasons.Count > 0)
        {
            return $"Possible match: {string.Join(", ", reasons)}.";
        }

        return "Candidate based on search relevance.";
    }

    private BookSearchResult CreateBookSearchResult(OpenLibraryBook book, int matchLevel, string explanation)
    {
        var workKey = book.Key ?? "";
        var openLibraryUrl = $"{OpenLibraryConstants.BaseUrl}{workKey}";
        var coverUrl = book.CoverId.HasValue
            ? $"{OpenLibraryConstants.CoverBaseUrl}/{book.CoverId}-M.jpg"
            : null;

        return new BookSearchResult
        {
            Title = book.Title ?? "Unknown Title",
            Author = book.PrimaryAuthor ?? "Unknown Author",
            FirstPublishYear = book.FirstPublishYear,
            CoverUrl = coverUrl,
            OpenLibraryUrl = openLibraryUrl,
            WorkKey = workKey,
            Explanation = explanation,
            MatchLevel = matchLevel
        };
    }

    private static string NormalizeString(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        // Lowercase and remove extra whitespace
        var normalized = input.ToLowerInvariant().Trim();

        // Remove common articles and punctuation
        normalized = Regex.Replace(normalized, @"^(the|a|an)\s+", "");
        normalized = Regex.Replace(normalized, @"[^\w\s]", "");
        normalized = Regex.Replace(normalized, @"\s+", " ");

        return normalized;
    }

    private static bool IsExactOrContainsMatch(string bookValue, string queryValue)
    {
        if (string.IsNullOrEmpty(queryValue))
        {
            return false;
        }

        return bookValue.Contains(queryValue) || queryValue.Contains(bookValue);
    }

    private static bool IsAuthorMatch(string bookAuthor, string queryAuthor)
    {
        if (string.IsNullOrEmpty(queryAuthor) || string.IsNullOrEmpty(bookAuthor))
        {
            return false;
        }

        // Check if query author is contained in book author or vice versa
        return bookAuthor.Contains(queryAuthor) ||
               queryAuthor.Contains(bookAuthor) ||
               Fuzz.PartialRatio(bookAuthor, queryAuthor) >= 85;
    }
}
