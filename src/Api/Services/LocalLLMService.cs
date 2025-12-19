using System.Text;
using System.Text.Json;
using FindThatBook.Api.Models;
using Microsoft.Extensions.Options;

namespace FindThatBook.Api.Services;

/// <summary>
/// Query extraction service using a local LLM server
/// </summary>
public class LocalLLMService : QueryExtractionServiceBase
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LocalLLMService> _logger;
    private readonly LocalLLMOptions _options;
    private readonly string _baseUrl;

    public LocalLLMService(IConfiguration configuration, ILogger<LocalLLMService> logger, HttpClient httpClient, IOptions<LocalLLMOptions> options)
    {
        _logger = logger;
        _httpClient = httpClient;
        _options = options.Value;

        // BaseAddress is configured in Program.cs via AddHttpClient
        // but tests may provide a pre-configured client
        if (_httpClient.BaseAddress == null)
        {
            _baseUrl = configuration["LOCAL_LLM_URL"]
                ?? Environment.GetEnvironmentVariable("LOCAL_LLM_URL")
                ?? "http://spark-ab06.local:8010";
            _httpClient.BaseAddress = new Uri(_baseUrl);
        }
        else
        {
            _baseUrl = _httpClient.BaseAddress.ToString();
        }

        _logger.LogInformation("LocalLLMService initialized with base URL: {BaseUrl}", _baseUrl);
    }

    protected override async Task<string> CallLLMAsync(string prompt)
    {
        var requestBody = new
        {
            model = _options.Model,
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            max_tokens = _options.MaxTokens,
            temperature = _options.Temperature
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("/v1/chat/completions", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var responseDoc = JsonDocument.Parse(responseJson);

        var message = responseDoc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message");

        // Try content first, then reasoning_content (some models use this)
        var responseText = message.GetProperty("content").GetString() ?? "";
        if (string.IsNullOrWhiteSpace(responseText) && message.TryGetProperty("reasoning_content", out var reasoning))
        {
            responseText = reasoning.GetString() ?? "";
        }

        return responseText;
    }

    protected override void LogResponse(string response)
    {
        _logger.LogInformation("LLM response: {Response}", response);
    }

    protected override void LogWarning(Exception ex)
    {
        _logger.LogWarning(ex, "Failed to extract query from local LLM, using fallback");
    }
}
