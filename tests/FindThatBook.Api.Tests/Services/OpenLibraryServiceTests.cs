using FindThatBook.Api.Models;
using FindThatBook.Api.Services;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text.Json;

namespace FindThatBook.Api.Tests.Services;

public class OpenLibraryServiceTests
{
    [Fact]
    public async Task SearchBooksAsync_ReturnsResults_WhenQueryValid()
    {
        // Arrange
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 1,
            Docs = new List<OpenLibraryBook>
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
            }
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync("hobbit", "tolkien");

        // Assert
        Assert.NotEmpty(results);
        Assert.Equal("The Hobbit", results[0].Title);
        Assert.Equal("J. R. R. Tolkien", results[0].PrimaryAuthor);
        Assert.Equal(1937, results[0].FirstPublishYear);
    }

    [Fact]
    public async Task SearchBooksAsync_ReturnsEmpty_WhenNoMatch()
    {
        // Arrange
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 0,
            Docs = new List<OpenLibraryBook>()
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync("xyznonexistentbook123", null);

        // Assert
        Assert.Empty(results);
    }

    [Fact]
    public void GetCoverUrl_FormatsCorrectly_WhenCoverIdProvided()
    {
        // Arrange
        var httpClient = new HttpClient();
        var service = new OpenLibraryService(httpClient);

        // Act
        var coverUrl = service.GetCoverUrl(10581294, "M");

        // Assert
        Assert.Equal("https://covers.openlibrary.org/b/id/10581294-M.jpg", coverUrl);
    }

    [Fact]
    public void GetCoverUrl_ReturnsNull_WhenNoCoverId()
    {
        // Arrange
        var httpClient = new HttpClient();
        var service = new OpenLibraryService(httpClient);

        // Act
        var coverUrl = service.GetCoverUrl(null);

        // Assert
        Assert.Null(coverUrl);
    }

    // Edge case tests
    [Theory]
    [InlineData("S")]
    [InlineData("M")]
    [InlineData("L")]
    public void GetCoverUrl_FormatsCorrectly_ForAllSizes(string size)
    {
        // Arrange
        var httpClient = new HttpClient();
        var service = new OpenLibraryService(httpClient);

        // Act
        var coverUrl = service.GetCoverUrl(12345, size);

        // Assert
        Assert.NotNull(coverUrl);
        Assert.Contains($"12345-{size}.jpg", coverUrl);
    }

    [Fact]
    public async Task SearchBooksAsync_HandlesNullFields_InResponse()
    {
        // Arrange - Book with null authors
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 1,
            Docs = new List<OpenLibraryBook>
            {
                new OpenLibraryBook
                {
                    Key = "/works/OL1W",
                    Title = "Test Book",
                    AuthorName = null,
                    FirstPublishYear = null,
                    CoverId = null
                }
            }
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync("test", null);

        // Assert
        Assert.NotEmpty(results);
        Assert.Equal("Test Book", results[0].Title);
        Assert.Null(results[0].PrimaryAuthor);
    }

    [Fact]
    public async Task SearchBooksAsync_HandlesKeywordsInSearch()
    {
        // Arrange
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 1,
            Docs = new List<OpenLibraryBook>
            {
                new OpenLibraryBook
                {
                    Key = "/works/OL1W",
                    Title = "Science Fiction Anthology",
                    AuthorName = new List<string> { "Various" }
                }
            }
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync(
            title: null,
            author: null,
            keywords: new List<string> { "science", "fiction" });

        // Assert
        Assert.NotEmpty(results);
    }

    [Fact]
    public async Task SearchBooksAsync_RespectsLimit()
    {
        // Arrange
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 100,
            Docs = new List<OpenLibraryBook>
            {
                new OpenLibraryBook { Key = "/works/OL1W", Title = "Book 1" },
                new OpenLibraryBook { Key = "/works/OL2W", Title = "Book 2" },
                new OpenLibraryBook { Key = "/works/OL3W", Title = "Book 3" }
            }
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync("test", null, null, limit: 3);

        // Assert
        Assert.Equal(3, results.Count);
    }

    [Fact]
    public async Task SearchBooksAsync_HandlesEmptyDocs()
    {
        // Arrange
        var mockResponse = new OpenLibrarySearchResponse
        {
            NumFound = 0,
            Docs = new List<OpenLibraryBook>() // Empty list
        };

        var httpClient = CreateMockHttpClient(JsonSerializer.Serialize(mockResponse));
        var service = new OpenLibraryService(httpClient);

        // Act
        var results = await service.SearchBooksAsync("nonexistent", null);

        // Assert
        Assert.Empty(results);
    }

    private static HttpClient CreateMockHttpClient(string responseContent)
    {
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(responseContent)
            });

        return new HttpClient(mockHandler.Object)
        {
            BaseAddress = new Uri("https://openlibrary.org")
        };
    }
}
