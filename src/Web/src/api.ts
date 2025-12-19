import type { BookSearchRequest, BookSearchResult } from './types';

const API_BASE = 'http://localhost:5078';

/**
 * Search for books matching the given query
 */
export async function searchBooks(query: string): Promise<BookSearchResult[]> {
  const request: BookSearchRequest = { query };

  const response = await fetch(`${API_BASE}/api/search`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(request),
  });

  if (!response.ok) {
    const error = await response.json().catch(() => ({}));
    throw new Error(error.detail || `Search failed: ${response.status}`);
  }

  return response.json();
}
