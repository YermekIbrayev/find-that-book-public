using FindThatBook.Api.Models;
using FindThatBook.Api.Services;

namespace FindThatBook.Api.Tests.Services;

public class BookMatchingServiceTests
{
    [Fact]
    public void RankCandidates_ReturnsLevel1_WhenExactTitlePrimaryAuthor()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "The Hobbit",
            Author = "Tolkien"
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL45883W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien" },
                AuthorKey = new List<string> { "OL26320A" },
                FirstPublishYear = 1937,
                CoverId = 10581294
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.Single(results);
        Assert.Equal(1, results[0].MatchLevel);
        Assert.Contains("exact", results[0].Explanation.ToLower());
    }

    [Fact]
    public void RankCandidates_ReturnsLevel2_WhenExactTitleContributor()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "The Hobbit",
            Author = "Dixon" // Dixon is a contributor, not primary author
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL45883W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien", "Charles Dixon" },
                AuthorKey = new List<string> { "OL26320A", "OL12345A" },
                FirstPublishYear = 1937
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.Single(results);
        Assert.Equal(2, results[0].MatchLevel);
        Assert.Contains("contributor", results[0].Explanation.ToLower());
    }

    [Fact]
    public void RankCandidates_ReturnsLevel3_WhenNearMatch()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "Hobit", // Misspelled
            Author = "Tolkin" // Misspelled
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL45883W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien" },
                AuthorKey = new List<string> { "OL26320A" },
                FirstPublishYear = 1937
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.Single(results);
        Assert.Equal(3, results[0].MatchLevel);
        Assert.Contains("near", results[0].Explanation.ToLower());
    }

    [Fact]
    public void RankCandidates_ReturnsLevel4_WhenAuthorOnly()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = null,
            Author = "Tolkien"
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL45883W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien" },
                FirstPublishYear = 1937
            },
            new OpenLibraryBook
            {
                Key = "/works/OL27482W",
                Title = "The Lord of the Rings",
                AuthorName = new List<string> { "J. R. R. Tolkien" },
                FirstPublishYear = 1954
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.Equal(4, r.MatchLevel));
        Assert.Contains("author", results[0].Explanation.ToLower());
    }

    [Fact]
    public void RankCandidates_ReturnsLevel5_WhenMultipleCandidates()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "Ring",
            Author = null
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL1W",
                Title = "The Ring",
                AuthorName = new List<string> { "Author A" }
            },
            new OpenLibraryBook
            {
                Key = "/works/OL2W",
                Title = "Ring of Fire",
                AuthorName = new List<string> { "Author B" }
            },
            new OpenLibraryBook
            {
                Key = "/works/OL3W",
                Title = "Ring Around",
                AuthorName = new List<string> { "Author C" }
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.True(results.Count <= 5);
        Assert.All(results, r => Assert.Equal(5, r.MatchLevel));
    }

    [Fact]
    public void RankCandidates_GeneratesExplanation_WithMatchReason()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "The Hobbit",
            Author = "Tolkien"
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL45883W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien" },
                FirstPublishYear = 1937
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.Single(results);
        Assert.NotEmpty(results[0].Explanation);
        Assert.True(
            results[0].Explanation.Contains("Tolkien") ||
            results[0].Explanation.Contains("title") ||
            results[0].Explanation.Contains("author"),
            "Explanation should mention match criteria");
    }

    // Edge case tests
    [Fact]
    public void RankCandidates_ReturnsEmpty_WhenCandidatesEmpty()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery { Title = "Test", Author = "Author" };

        // Act
        var results = service.RankCandidates(query, new List<OpenLibraryBook>());

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void RankCandidates_HandlesEmptyQuery()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery { Title = null, Author = null };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook { Key = "/works/OL1W", Title = "Test Book" }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.NotNull(results);
        // Should still return results (low confidence)
    }

    [Fact]
    public void RankCandidates_HandlesNullAuthorsInCandidate()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery { Title = "Test", Author = "Someone" };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL1W",
                Title = "Test",
                AuthorName = null
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.NotNull(results);
    }

    [Fact]
    public void RankCandidates_HandlesCaseInsensitiveMatching()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "THE HOBBIT",
            Author = "TOLKIEN"
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL1W",
                Title = "the hobbit",
                AuthorName = new List<string> { "tolkien" }
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.NotEmpty(results);
        Assert.True(results[0].MatchLevel <= 3, "Should match despite case differences");
    }

    [Fact]
    public void RankCandidates_HandlesEmptyAuthorsList()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery { Title = "Test", Author = "Author" };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL1W",
                Title = "Test",
                AuthorName = new List<string>() // Empty list
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        Assert.NotNull(results);
    }

    [Fact]
    public void RankCandidates_SortsResultsByMatchLevel()
    {
        // Arrange
        var service = new BookMatchingService();
        var query = new ExtractedQuery
        {
            Title = "Hobbit",
            Author = "Tolkien"
        };
        var candidates = new List<OpenLibraryBook>
        {
            new OpenLibraryBook
            {
                Key = "/works/OL1W",
                Title = "Something Else",
                AuthorName = new List<string> { "Other Author" }
            },
            new OpenLibraryBook
            {
                Key = "/works/OL2W",
                Title = "The Hobbit",
                AuthorName = new List<string> { "J. R. R. Tolkien" }
            }
        };

        // Act
        var results = service.RankCandidates(query, candidates);

        // Assert
        if (results.Count > 1)
        {
            Assert.True(results[0].MatchLevel <= results[1].MatchLevel,
                "Results should be sorted by match level (best first)");
        }
    }
}
