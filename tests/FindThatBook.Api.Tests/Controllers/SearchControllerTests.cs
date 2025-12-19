using FindThatBook.Api.Controllers;
using FindThatBook.Api.Models;
using FindThatBook.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace FindThatBook.Api.Tests.Controllers;

public class SearchControllerTests
{
    private readonly Mock<ILogger<SearchController>> _mockLogger = new();

    [Fact]
    public async Task Search_ReturnsResults_WhenValidQuery()
    {
        // Arrange
        var mockQueryExtraction = new Mock<IQueryExtractionService>();
        mockQueryExtraction.Setup(s => s.ExtractQueryAsync(It.IsAny<string>()))
            .ReturnsAsync(new ExtractedQuery
            {
                Title = "hobbit",
                Author = "tolkien"
            });

        var mockOpenLibrary = new Mock<IOpenLibraryService>();
        mockOpenLibrary.Setup(s => s.SearchBooksAsync(
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<List<string>?>(),
                It.IsAny<int>()))
            .ReturnsAsync(new List<OpenLibraryBook>
            {
                new OpenLibraryBook
                {
                    Key = "/works/OL45883W",
                    Title = "The Hobbit",
                    AuthorName = new List<string> { "J. R. R. Tolkien" },
                    FirstPublishYear = 1937,
                    CoverId = 10581294
                }
            });
        mockOpenLibrary.Setup(s => s.GetCoverUrl(It.IsAny<int?>(), It.IsAny<string>()))
            .Returns("https://covers.openlibrary.org/b/id/10581294-M.jpg");

        var mockMatching = new Mock<IBookMatchingService>();
        mockMatching.Setup(s => s.RankCandidates(It.IsAny<ExtractedQuery>(), It.IsAny<List<OpenLibraryBook>>()))
            .Returns(new List<BookSearchResult>
            {
                new BookSearchResult
                {
                    Title = "The Hobbit",
                    Author = "J. R. R. Tolkien",
                    FirstPublishYear = 1937,
                    CoverUrl = "https://covers.openlibrary.org/b/id/10581294-M.jpg",
                    OpenLibraryUrl = "https://openlibrary.org/works/OL45883W",
                    WorkKey = "/works/OL45883W",
                    Explanation = "Exact title match; Tolkien is primary author.",
                    MatchLevel = 1
                }
            });

        var controller = new SearchController(
            mockQueryExtraction.Object,
            mockOpenLibrary.Object,
            mockMatching.Object,
            _mockLogger.Object);

        var request = new BookSearchRequest { Query = "tolkien hobbit" };

        // Act
        var result = await controller.Search(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var results = Assert.IsAssignableFrom<IEnumerable<BookSearchResult>>(okResult.Value);
        Assert.Single(results);
        Assert.Equal("The Hobbit", results.First().Title);
    }

    [Fact]
    public async Task Search_ReturnsBadRequest_WhenEmptyQuery()
    {
        // Arrange
        var controller = new SearchController(
            Mock.Of<IQueryExtractionService>(),
            Mock.Of<IOpenLibraryService>(),
            Mock.Of<IBookMatchingService>(),
            _mockLogger.Object);

        var request = new BookSearchRequest { Query = "" };

        // Act
        var result = await controller.Search(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Search_ReturnsBadRequest_WhenWhitespaceQuery()
    {
        // Arrange
        var controller = new SearchController(
            Mock.Of<IQueryExtractionService>(),
            Mock.Of<IOpenLibraryService>(),
            Mock.Of<IBookMatchingService>(),
            _mockLogger.Object);

        var request = new BookSearchRequest { Query = "   " };

        // Act
        var result = await controller.Search(request);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task Search_ReturnsEmptyList_WhenNoMatches()
    {
        // Arrange
        var mockQueryExtraction = new Mock<IQueryExtractionService>();
        mockQueryExtraction.Setup(s => s.ExtractQueryAsync(It.IsAny<string>()))
            .ReturnsAsync(new ExtractedQuery
            {
                Title = "xyznonexistent",
                Author = null
            });

        var mockOpenLibrary = new Mock<IOpenLibraryService>();
        mockOpenLibrary.Setup(s => s.SearchBooksAsync(
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<List<string>?>(),
                It.IsAny<int>()))
            .ReturnsAsync(new List<OpenLibraryBook>());

        var mockMatching = new Mock<IBookMatchingService>();
        mockMatching.Setup(s => s.RankCandidates(It.IsAny<ExtractedQuery>(), It.IsAny<List<OpenLibraryBook>>()))
            .Returns(new List<BookSearchResult>());

        var controller = new SearchController(
            mockQueryExtraction.Object,
            mockOpenLibrary.Object,
            mockMatching.Object,
            _mockLogger.Object);

        var request = new BookSearchRequest { Query = "xyznonexistent" };

        // Act
        var result = await controller.Search(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var results = Assert.IsAssignableFrom<IEnumerable<BookSearchResult>>(okResult.Value);
        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_Returns500_WhenServiceThrowsException()
    {
        // Arrange
        var mockQueryExtraction = new Mock<IQueryExtractionService>();
        mockQueryExtraction.Setup(s => s.ExtractQueryAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Service unavailable"));

        var controller = new SearchController(
            mockQueryExtraction.Object,
            Mock.Of<IOpenLibraryService>(),
            Mock.Of<IBookMatchingService>(),
            _mockLogger.Object);

        var request = new BookSearchRequest { Query = "tolkien hobbit" };

        // Act
        var result = await controller.Search(request);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        var problemDetails = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("Search failed", problemDetails.Title);
    }
}
