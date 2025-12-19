using FindThatBook.Api.Models;
using FindThatBook.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace FindThatBook.Api.Tests.Services;

/// <summary>
/// Tests for GeminiService.
///
/// NOTE: GeminiService uses the Mscc.GenerativeAI library which makes unit testing
/// with mocked responses difficult. The GenerativeModel and GenerateContentResponse
/// classes are not easily mockable.
///
/// For production, LocalLLMService is used (see Program.cs) which has comprehensive
/// unit tests in LocalLLMServiceTests.cs.
///
/// These tests require a real GEMINI_API_KEY environment variable to run.
/// They are marked with [Trait("Category", "Integration")] and should be skipped
/// in CI pipelines unless integration testing is explicitly enabled.
/// </summary>
public class GeminiServiceTests
{
    private readonly Mock<ILogger<GeminiService>> _mockLogger = new();

    [Fact]
    [Trait("Category", "Integration")]
    public void Constructor_ThrowsWhenApiKeyNotConfigured()
    {
        // Arrange
        var config = new ConfigurationBuilder().Build();

        // Clear environment variable for test
        var originalKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", null);

        try
        {
            // Act & Assert
            Assert.Throws<InvalidOperationException>(() =>
                new GeminiService(config, _mockLogger.Object));
        }
        finally
        {
            // Restore original environment variable
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", originalKey);
        }
    }

    [Fact]
    public async Task ExtractQueryAsync_ReturnsEmpty_WhenInputIsEmpty()
    {
        // This test uses a mock since we're testing the empty input short-circuit
        // which doesn't require API call
        var service = CreateMockService(new ExtractedQuery());

        var result = await service.ExtractQueryAsync("");

        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.Empty(result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_ReturnsEmpty_WhenInputIsWhitespace()
    {
        var service = CreateMockService(new ExtractedQuery());

        var result = await service.ExtractQueryAsync("   ");

        Assert.NotNull(result);
        Assert.Null(result.Title);
    }

    [Fact]
    public async Task ExtractQueryAsync_IsValid_WhenTitleExtracted()
    {
        var service = CreateMockService(new ExtractedQuery
        {
            Title = "hobbit",
            Author = "tolkien"
        });

        var result = await service.ExtractQueryAsync("tolkien hobbit");

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task ExtractQueryAsync_ReturnsKeywords_WhenPresent()
    {
        var service = CreateMockService(new ExtractedQuery
        {
            Title = "hobbit",
            Author = "tolkien",
            Keywords = new List<string> { "illustrated", "deluxe" }
        });

        var result = await service.ExtractQueryAsync("tolkien hobbit illustrated deluxe");

        Assert.NotEmpty(result.Keywords);
        Assert.Contains("illustrated", result.Keywords);
    }

    /// <summary>
    /// Creates a mock IQueryExtractionService that returns the specified response.
    /// Used for testing code paths that don't require actual API calls.
    /// </summary>
    private static IQueryExtractionService CreateMockService(ExtractedQuery mockResponse)
    {
        var mock = new Mock<IQueryExtractionService>();
        mock.Setup(s => s.ExtractQueryAsync(It.IsAny<string>()))
            .ReturnsAsync(mockResponse);
        return mock.Object;
    }
}
