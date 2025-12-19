/**
 * Request payload for book search API
 */
export interface BookSearchRequest {
  query: string;
}

/**
 * Book search result from API
 */
export interface BookSearchResult {
  title: string;
  author: string;
  firstPublishYear: number | null;
  coverUrl: string | null;
  openLibraryUrl: string;
  workKey: string;
  explanation: string;
  matchLevel: number;
}
