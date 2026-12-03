const RECENT_KEY = 'pandora.search_recent'
const RECENT_MAX = 5

/** Lowercase and without accents, so "transacoes" finds "Transações". */
function fold(text: string): string {
  return text.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
}

/** Every word typed has to appear somewhere in the entry's text, in any order. */
export function matches(query: string, text: string): boolean {
  const haystack = fold(text)
  return fold(query).split(/\s+/).every((word) => haystack.includes(word))
}

export function loadRecent(): string[] {
  try {
    const list: unknown = JSON.parse(localStorage.getItem(RECENT_KEY) ?? '[]')
    return Array.isArray(list) ? list.filter((p): p is string => typeof p === 'string') : []
  } catch {
    return []
  }
}

/** The screen paths visited last, newest first. */
export function saveRecent(path: string): void {
  try {
    localStorage.setItem(RECENT_KEY, JSON.stringify([path, ...loadRecent().filter((p) => p !== path)].slice(0, RECENT_MAX)))
  } catch {
    // Without storage the search just has no recent screens.
  }
}
