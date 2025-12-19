import { useState } from 'react';
import { SearchInput } from './components/SearchInput';
import { BookResults } from './components/BookResults';
import { searchBooks } from './api';
import type { BookSearchResult } from './types';
import './App.css';

function App() {
  const [results, setResults] = useState<BookSearchResult[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [hasSearched, setHasSearched] = useState(false);

  const handleSearch = async (query: string) => {
    setIsLoading(true);
    setError(null);
    setHasSearched(true);

    try {
      const books = await searchBooks(query);
      setResults(books);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'An error occurred');
      setResults([]);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="app">
      <header className="header">
        <h1>Find That Book</h1>
        <p>Discover books from messy, plain-text queries</p>
      </header>

      <main className="main">
        <SearchInput onSearch={handleSearch} isLoading={isLoading} />
        <BookResults
          results={results}
          isLoading={isLoading}
          error={error}
          hasSearched={hasSearched}
        />
      </main>
    </div>
  );
}

export default App;
