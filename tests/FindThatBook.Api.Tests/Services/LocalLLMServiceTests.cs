using System.Net;
using System.Text;
using FindThatBook.Api.Models;
using FindThatBook.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace FindThatBook.Api.Tests.Services;

public class LocalLLMServiceTests
{
    private readonly Mock<ILogger<LocalLLMService>> _mockLogger = new();

    [Fact]
    public async Task ExtractQueryAsync_ReturnsEmpty_WhenInputIsEmpty()
    {
        // Arrange
        var service = CreateService(CreateMockHandler("{}"));

        // Act
        var result = await service.ExtractQueryAsync("");

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.Empty(result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_ReturnsEmpty_WhenInputIsWhitespace()
    {
        // Arrange
        var service = CreateService(CreateMockHandler("{}"));

        // Act
        var result = await service.ExtractQueryAsync("   ");

        // Assert
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
    }

    [Fact]
    public async Task ExtractQueryAsync_ParsesCorrectly_WhenValidResponse()
    {
        // Arrange
        var llmResponse = CreateLLMResponse(@"{""title"": ""hobbit"", ""author"": ""tolkien"", ""keywords"": [""illustrated""]}");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("tolkien hobbit illustrated");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("hobbit", result.Title);
        Assert.Equal("tolkien", result.Author);
        Assert.Contains("illustrated", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_StripsMarkdownJsonPrefix_WhenPresent()
    {
        // Arrange
        var llmResponse = CreateLLMResponse(@"```json
{""title"": ""hobbit"", ""author"": ""tolkien""}
```");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("tolkien hobbit");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("hobbit", result.Title);
        Assert.Equal("tolkien", result.Author);
    }

    [Fact]
    public async Task ExtractQueryAsync_StripsMarkdownPrefix_WhenPresent()
    {
        // Arrange
        var llmResponse = CreateLLMResponse(@"```
{""title"": ""dune"", ""author"": ""herbert""}
```");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("herbert dune");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("dune", result.Title);
        Assert.Equal("herbert", result.Author);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenHttpError()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("tolkien hobbit illustrated");

        // Assert - fallback returns keywords from input
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
        Assert.Contains("tolkien", result.Keywords);
        Assert.Contains("hobbit", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenInvalidJson()
    {
        // Arrange
        var llmResponse = CreateLLMResponse("this is not valid json at all");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("dune frank herbert");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_FallbackFiltersStopWords()
    {
        // Arrange
        var handler = new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var service = CreateService(handler);

        // Act - input contains stop words: "the", "a", "book", "about"
        var result = await service.ExtractQueryAsync("the book about tolkien and hobbit");

        // Assert - stop words should be filtered
        Assert.NotEmpty(result.Keywords);
        Assert.DoesNotContain("the", result.Keywords);
        Assert.DoesNotContain("book", result.Keywords);
        Assert.DoesNotContain("about", result.Keywords);
        Assert.DoesNotContain("and", result.Keywords);
        Assert.Contains("tolkien", result.Keywords);
        Assert.Contains("hobbit", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_ExtractsYear_WhenPresent()
    {
        // Arrange
        var llmResponse = CreateLLMResponse(@"{""title"": ""hobbit"", ""year"": 1937}");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("hobbit 1937");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("hobbit", result.Title);
        Assert.Equal(1937, result.Year);
    }

    [Fact]
    public async Task ExtractQueryAsync_HandlesNullKeywords()
    {
        // Arrange
        var llmResponse = CreateLLMResponse(@"{""title"": ""dune"", ""keywords"": null}");
        var service = CreateService(CreateMockHandler(llmResponse));

        // Act
        var result = await service.ExtractQueryAsync("dune");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("dune", result.Title);
        Assert.NotNull(result.Keywords);
        Assert.Empty(result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenTimeout()
    {
        // Arrange - handler that throws timeout exception
        var handler = new MockHttpMessageHandler(_ =>
            throw new TaskCanceledException("Request timed out"));
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("tolkien hobbit");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
        Assert.Contains("tolkien", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenRateLimited()
    {
        // Arrange - 429 Too Many Requests
        var handler = new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("dune herbert");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
        Assert.Contains("dune", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenNetworkError()
    {
        // Arrange - network failure
        var handler = new MockHttpMessageHandler(_ =>
            throw new HttpRequestException("Connection refused"));
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("1984 orwell");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
        Assert.Contains("1984", result.Keywords);
        Assert.Contains("orwell", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenMalformedJsonStructure()
    {
        // Arrange - valid JSON but unexpected structure (missing choices array)
        var handler = CreateMockHandler(@"{""error"": ""unexpected response format""}");
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("pride prejudice austen");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
        Assert.Contains("pride", result.Keywords);
    }

    [Fact]
    public async Task ExtractQueryAsync_UsesFallback_WhenEmptyChoicesArray()
    {
        // Arrange - valid structure but empty choices
        var handler = CreateMockHandler(@"{""choices"": []}");
        var service = CreateService(handler);

        // Act
        var result = await service.ExtractQueryAsync("catch 22 heller");

        // Assert - fallback returns keywords
        Assert.NotNull(result);
        Assert.Null(result.Title);
        Assert.Null(result.Author);
        Assert.NotEmpty(result.Keywords);
    }

    private LocalLLMService CreateService(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://test-llm")
        };
        var config = new ConfigurationBuilder().Build();
        var options = Options.Create(new LocalLLMOptions());
        return new LocalLLMService(config, _mockLogger.Object, httpClient, options);
    }

    private static MockHttpMessageHandler CreateMockHandler(string responseContent)
    {
        return new MockHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
            });
    }

    private static string CreateLLMResponse(string extractedJson)
    {
        return $@"{{
            ""choices"": [{{
                ""message"": {{
                    ""content"": {System.Text.Json.JsonSerializer.Serialize(extractedJson)}
                }}
            }}]
        }}";
    }

    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_handler(request));
        }
    }
}
