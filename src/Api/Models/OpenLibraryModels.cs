using System.Text.Json.Serialization;

namespace FindThatBook.Api.Models;

/// <summary>
/// Open Library search API response
/// </summary>
public record OpenLibrarySearchResponse
{
    [JsonPropertyName("numFound")]
    public int NumFound { get; init; }

    [JsonPropertyName("start")]
    public int Start { get; init; }

    [JsonPropertyName("docs")]
    public List<OpenLibraryBook> Docs { get; init; } = new();
}

/// <summary>
/// Book document from Open Library search
/// </summary>
public record OpenLibraryBook
{
    [JsonPropertyName("key")]
    public string? Key { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("author_name")]
    public List<string>? AuthorName { get; init; }

    [JsonPropertyName("author_key")]
    public List<string>? AuthorKey { get; init; }

    [JsonPropertyName("first_publish_year")]
    public int? FirstPublishYear { get; init; }

    [JsonPropertyName("cover_i")]
    public int? CoverId { get; init; }

    [JsonPropertyName("edition_count")]
    public int? EditionCount { get; init; }

    [JsonPropertyName("subject")]
    public List<string>? Subjects { get; init; }

    /// <summary>
    /// Gets the primary author (first in list)
    /// </summary>
    public string? PrimaryAuthor => AuthorName?.FirstOrDefault();

    /// <summary>
    /// Gets the primary author key (first in list)
    /// </summary>
    public string? PrimaryAuthorKey => AuthorKey?.FirstOrDefault();
}

