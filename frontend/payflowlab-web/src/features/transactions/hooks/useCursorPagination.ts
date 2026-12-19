import { useState } from 'react'

/**
 * Back-and-forth navigation over a forward-only cursor API: remembers the cursor of every page visited,
 * so "previous" needs no backend support. The first page has no cursor.
 */
export function useCursorPagination() {
  const [cursors, setCursors] = useState<(string | undefined)[]>([undefined])

  return {
    /** Cursor for the current page; undefined on the first page. */
    cursor: cursors[cursors.length - 1],
    /** Zero-based index of the current page. */
    pageIndex: cursors.length - 1,
    hasPrevious: cursors.length > 1,
    goToNext: (nextCursor: string) => setCursors((previous) => [...previous, nextCursor]),
    goToPrevious: () => setCursors((previous) => (previous.length > 1 ? previous.slice(0, -1) : previous)),
    reset: () => setCursors([undefined]),
  }
}
