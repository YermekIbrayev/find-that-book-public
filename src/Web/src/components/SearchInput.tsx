import { useState, type FormEvent } from 'react';

interface SearchInputProps {
  onSearch: (query: string) => void;
  isLoading: boolean;
}

export function SearchInput({ onSearch, isLoading }: SearchInputProps) {
  const [query, setQuery] = useState('');

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    const trimmed = query.trim();
    if (trimmed) {
      onSearch(trimmed);
    }
  };

  return (
    <form className="search-form" onSubmit={handleSubmit}>
      <input
        type="text"
        className="search-input"
        value={query}
        onChange={(e) => setQuery(e.target.value)}
        placeholder="Enter book title, author, or description..."
        disabled={isLoading}
      />
      <button
        type="submit"
        className="search-button"
        disabled={isLoading || !query.trim()}
      >
        {isLoading ? 'Searching...' : 'Find Book'}
      </button>
    </form>
  );
}
