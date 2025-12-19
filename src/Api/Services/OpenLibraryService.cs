using System.Net.Http.Json;
using System.Web;
using FindThatBook.Api.Constants;
using FindThatBook.Api.Models;

namespace FindThatBook.Api.Services;

/// <summary>
/// Service for searching and fetching book data from Open Library API
/// </summary>
public class OpenLibraryService : IOpenLibraryService
{
    private readonly HttpClient _httpClient;

    public OpenLibraryService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        if (_httpClient.BaseAddress == null)
        {
            _httpClient.BaseAddress = new Uri(OpenLibraryConstants.BaseUrl);
        }
    }

    public async Task<List<OpenLibraryBook>> SearchBooksAsync(string? title, string? author, List<string>? keywords = null, int limit = 10)
    {
        var queryParams = new List<string>();

        if (!string.IsNullOrWhiteSpace(title))
        {
            queryParams.Add($"title={HttpUtility.UrlEncode(title)}");
        }

        if (!string.IsNullOrWhiteSpace(author))
        {
            queryParams.Add($"author={HttpUtility.UrlEncode(author)}");
        }

        // If neither title nor author, use keywords for general search
        if (queryParams.Count == 0 && keywords != null && keywords.Count > 0)
        {
            var keywordQuery = string.Join(" ", keywords);
            queryParams.Add($"q={HttpUtility.UrlEncode(keywordQuery)}");
        }

        // If still no query params, return empty
        if (queryParams.Count == 0)
        {
            return new List<OpenLibraryBook>();
        }

        queryParams.Add($"limit={limit}");

        var queryString = string.Join("&", queryParams);
        var url = $"/search.json?{queryString}";

        try
        {
            var response = await _httpClient.GetFromJsonAsync<OpenLibrarySearchResponse>(url);
            return response?.Docs ?? new List<OpenLibraryBook>();
        }
        catch (HttpRequestException)
        {
            return new List<OpenLibraryBook>();
        }
    }

    public string? GetCoverUrl(int? coverId, string size = "M")
    {
        if (coverId == null)
        {
            return null;
        }

        // Validate size parameter
        var validSizes = new[] { "S", "M", "L" };
        if (!validSizes.Contains(size.ToUpper()))
        {
            size = "M";
        }

        return $"{OpenLibraryConstants.CoverBaseUrl}/{coverId}-{size.ToUpper()}.jpg";
    }
}
