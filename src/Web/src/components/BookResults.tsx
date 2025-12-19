import type { BookSearchResult } from '../types';

interface BookResultsProps {
  results: BookSearchResult[];
  isLoading: boolean;
  error: string | null;
  hasSearched: boolean;
}

export function BookResults({ results, isLoading, error, hasSearched }: BookResultsProps) {
  if (isLoading) {
    return <div className="loading">Searching for books...</div>;
  }

  if (error) {
    return <div className="error">{error}</div>;
  }

  if (!hasSearched) {
    return (
      <div className="placeholder">
        Enter a book title, author name, or description to find matching books.
      </div>
    );
  }

  if (results.length === 0) {
    return <div className="no-results">No books found. Try a different search.</div>;
  }

  return (
    <div className="results">
      {results.map((book) => (
        <div key={book.workKey} className="book-card">
          <div className="book-cover">
            {book.coverUrl ? (
              <img src={book.coverUrl} alt={`Cover of ${book.title}`} />
            ) : (
              <div className="no-cover">No Cover</div>
            )}
          </div>
          <div className="book-info">
            <h3 className="book-title">
              <a href={book.openLibraryUrl} target="_blank" rel="noopener noreferrer">
                {book.title}
              </a>
            </h3>
            <p className="book-author">{book.author}</p>
            {book.firstPublishYear && (
              <p className="book-year">First published: {book.firstPublishYear}</p>
            )}
            <p className="book-explanation">{book.explanation}</p>
            <span className={`match-level level-${book.matchLevel}`}>
              Match Level {book.matchLevel}
            </span>
          </div>
        </div>
      ))}
    </div>
  );
}
