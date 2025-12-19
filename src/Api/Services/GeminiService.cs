using Mscc.GenerativeAI;

namespace FindThatBook.Api.Services;

/// <summary>
/// Query extraction service using Google Gemini API
/// </summary>
public class GeminiService : QueryExtractionServiceBase
{
    private readonly GenerativeModel _model;
    private readonly ILogger<GeminiService> _logger;

    public GeminiService(IConfiguration configuration, ILogger<GeminiService> logger)
    {
        _logger = logger;

        var apiKey = configuration["GEMINI_API_KEY"]
            ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
            ?? throw new InvalidOperationException("GEMINI_API_KEY not configured");

        var googleAI = new GoogleAI(apiKey);
        _model = googleAI.GenerativeModel(model: Model.Gemini20Flash);
    }

    protected override async Task<string> CallLLMAsync(string prompt)
    {
        var response = await _model.GenerateContent(prompt);
        return response.Text?.Trim() ?? "";
    }

    protected override void LogResponse(string response)
    {
        _logger.LogInformation("Gemini response: {Response}", response);
    }

    protected override void LogWarning(Exception ex)
    {
        _logger.LogWarning(ex, "Failed to extract query from Gemini, using fallback");
    }
}
