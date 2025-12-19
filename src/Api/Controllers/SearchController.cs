using FindThatBook.Api.Models;
using FindThatBook.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FindThatBook.Api.Controllers;

/// <summary>
/// Controller for book search operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IQueryExtractionService _queryExtractionService;
    private readonly IOpenLibraryService _openLibraryService;
    private readonly IBookMatchingService _bookMatchingService;
    private readonly ILogger<SearchController> _logger;

    public SearchController(
        IQueryExtractionService queryExtractionService,
        IOpenLibraryService openLibraryService,
        IBookMatchingService bookMatchingService,
        ILogger<SearchController> logger)
    {
        _queryExtractionService = queryExtractionService;
        _openLibraryService = openLibraryService;
        _bookMatchingService = bookMatchingService;
        _logger = logger;
    }

    /// <summary>
    /// Searches for books matching the given query
    /// </summary>
    /// <param name="request">The search request containing the messy query</param>
    /// <returns>List of book matches with explanations</returns>
    [HttpPost]
    [ProducesResponseType(typeof(IEnumerable<BookSearchResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<BookSearchResult>>> Search([FromBody] BookSearchRequest request)
    {
        // Validate request
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid query",
                Detail = "Query cannot be empty or whitespace",
                Status = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            _logger.LogInformation("Processing search query: {Query}", request.Query);

            // Step 1: Extract structured data from messy query using AI
            var extractedQuery = await _queryExtractionService.ExtractQueryAsync(request.Query);
            _logger.LogInformation("Extracted: Title={Title}, Author={Author}, Keywords={Keywords}",
                extractedQuery.Title, extractedQuery.Author, string.Join(", ", extractedQuery.Keywords));

            // Step 2: Search Open Library for candidates (pass keywords for fallback search)
            var candidates = await _openLibraryService.SearchBooksAsync(
                extractedQuery.Title,
                extractedQuery.Author,
                extractedQuery.Keywords,
                limit: 10);

            _logger.LogInformation("Found {Count} candidates from Open Library", candidates.Count);

            // Step 3: Rank candidates using matching service
            var results = _bookMatchingService.RankCandidates(extractedQuery, candidates);

            _logger.LogInformation("Returning {Count} ranked results", results.Count);

            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing search query: {Query}", request.Query);

            return StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
            {
                Title = "Search failed",
                Detail = "An error occurred while processing your search. Please try again.",
                Status = StatusCodes.Status500InternalServerError
            });
        }
    }
}
