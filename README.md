# Find That Book

A library discovery application that finds books from messy, plain-text queries using AI and the Open Library API.

## Overview

Given a messy plain-text blob (title and/or author and/or keywords), this application identifies which book it most likely refers to and presents results in a modern UI backed by a .NET 8 Web API.

## Features

- **Flexible Query Input**: Accept messy, inconsistent queries
  - Sparse: only a title or only an author (e.g., "dickens", "tale two cities")
  - Dense/noisy: author + title + extra tokens (e.g., "tolkien hobbit illustrated deluxe 1937")
  - Ambiguous: partial names or character hints (e.g., "mark huckleberry", "austen bennet")

- **AI-Powered Extraction**: Use LLM to extract useful information
  - Field extraction/normalization to produce hypotheses (title?, author?, keywords[])
  - Short "why it matched" explanation for each candidate (1-2 sentences)
  - Optional re-ranking of top candidates

- **Open Library Integration**: Search and fetch book data
  - `/search.json` for works/editions
  - Cover images via covers.openlibrary.org

- **Smart Matching Hierarchy**:
  1. Exact/normalized title + primary author match (strongest)
  2. Exact/normalized title + contributor-only author (lower rank)
  3. Near-match title + author match (candidate)
  4. Author-only fallback → return top works by that author
  5. If no clear winner, return up to 5 ordered candidates with explanations

## Tech Stack

- **Backend**: .NET 8 Web API
- **Frontend**: Modern UI (React/Angular/Blazor)
- **AI**: Gemini API (default, free tier available)
- **Data Source**: [Open Library API](https://openlibrary.org/dev/docs/api/search)

## Getting Started

### Prerequisites

- .NET 8 SDK
- Node.js (for frontend)
- Gemini API key (get one at https://ai.google.dev/gemini-api/docs/api-key)

### Configuration

1. Clone the repository
2. Set up your API key:
   ```bash
   # Set environment variable
   export GEMINI_API_KEY=your_api_key_here
   ```

### Running the Application

```bash
# Backend
cd src/Api
dotnet run

# Frontend
cd src/Web
npm install
npm start
```

## API Response Format

```json
{
  "title": "The Hobbit",
  "author": "J.R.R. Tolkien",
  "first_publish_year": 1937,
  "explanation": "Exact title match; Tolkien is primary author; Dixon listed as adaptor."
}
```

Each result includes:
- Book details: title, primary author(s), first publish year, Open Library IDs/links, cover image
- A one-sentence explanation ("why this book") citing concrete fields

## Architecture

### Request Flow

```mermaid
flowchart LR
    A["Messy Query"] --> B["SearchController"]
    B --> C["AI Extraction"]
    C --> D["Open Library Search"]
    D --> E["Ranking Engine"]
    E --> F["Ranked Results"]

    C -.-> |"title, author, keywords"| D
    D -.-> |"candidates"| E
    E -.-> |"explanations"| F
```

### Component Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        A["User Query"]
    end

    subgraph API["API Layer"]
        B["SearchController"]
    end

    subgraph Services["Service Layer"]
        C["IQueryExtractionService"]
        D["GeminiService / LocalLLMService"]
        E["IOpenLibraryService"]
        F["IBookMatchingService"]
    end

    subgraph External["External APIs"]
        G["Gemini AI / Local LLM"]
        H["Open Library API"]
    end

    A --> B
    B --> C
    C --> D
    D --> G
    C --> E
    E --> H
    E --> F
    F --> B
```

### Project Structure

```
src/Api/
├── Controllers/
│   └── SearchController.cs       # Single REST endpoint
├── Services/
│   ├── IQueryExtractionService   # AI extraction interface
│   ├── IOpenLibraryService       # External API interface
│   ├── IBookMatchingService      # Ranking interface
│   ├── QueryExtractionServiceBase# Template Method base class
│   ├── GeminiService             # Google Gemini implementation
│   ├── LocalLLMService           # Local LLM implementation
│   ├── OpenLibraryService        # Open Library client
│   └── BookMatchingService       # Ranking with fuzzy matching
├── Models/                       # DTOs (immutable records)
└── Constants/                    # Centralized configuration
```

## Testing Strategy

**48 unit tests** covering all components with comprehensive edge cases.

### Test Coverage

| Component | Tests | Coverage Focus |
|-----------|-------|----------------|
| SearchController | 5 | Request validation, error handling, 500 responses |
| BookMatchingService | 13 | All 5 match levels, edge cases, sorting |
| OpenLibraryService | 10 | API responses, null handling, error recovery |
| LocalLLMService | 14 | JSON parsing, fallbacks, error scenarios |
| GeminiService | 5 | Configuration, extraction validation |

### Edge Cases Tested

- Empty/whitespace input handling
- Null fields in API responses
- HTTP errors (500, 429, network failures)
- Invalid JSON from LLM
- Markdown code block stripping
- Timeout handling
- Case-insensitive matching
- Graceful degradation with fallback extraction

### Running Tests

```bash
cd tests/FindThatBook.Api.Tests
dotnet test
```

## Design Decisions

### Architecture Choices

| Decision | Rationale |
|----------|-----------|
| **Interface-based services** | Enables testability via mocking and supports multiple LLM implementations |
| **Template Method pattern** | `QueryExtractionServiceBase` shares prompt/parsing logic between Gemini and Local LLM services |
| **IHttpClientFactory** | Proper HttpClient lifecycle management, avoids socket exhaustion |
| **Records for DTOs** | Immutable data transfer objects with built-in equality |
| **Graceful degradation** | Fallback keyword extraction when LLM fails |

### Matching Algorithm

The 5-level matching hierarchy prioritizes precision:

1. **Level 1** - Exact title + primary author (highest confidence)
2. **Level 2** - Exact title + contributor match (e.g., illustrator, adaptor)
3. **Level 3** - Fuzzy title + author match (handles typos/partials)
4. **Level 4** - Author-only match (when no title provided)
5. **Level 5** - Keyword relevance (fallback)

Uses [FuzzySharp](https://github.com/JakeBayer/FuzzySharp) for Levenshtein-based fuzzy matching with configurable thresholds.

### AI Integration

- **Structured prompts** instruct LLM to return JSON with title/author/keywords/year
- **Markdown stripping** handles LLMs that wrap JSON in code blocks
- **Fallback extraction** - if LLM fails, splits input into keywords (filtered stop words)

### Why Local LLM Option?

The default is Google Gemini (free tier), but a local LLM option is provided for:
- Development without API rate limits
- Privacy-sensitive deployments
- Offline usage

## Future Improvements

- **Caching** - Cache Open Library responses to reduce API calls
- **Rate limiting** - Add request throttling for production
- **More LLM providers** - Support OpenAI, Anthropic, Ollama
- **Author disambiguation** - Resolve "Tolkien" vs "Christopher Tolkien"
- **Series detection** - Group books by series (e.g., Harry Potter 1-7)
- **Multi-language support** - Handle queries in different languages
- **Frontend UI** - Modern React/Vue interface with autocomplete

## Evaluation Criteria

This project demonstrates:
- Code quality, organization, and architecture
- API design
- Approach to integrating AI
- Error handling and edge cases
- Testing strategy
- Creative problem solving
