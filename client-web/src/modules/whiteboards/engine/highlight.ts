/**
 * Syntax colors for code blocks (W6 D1): `highlight.js` core with the languages below, one chunk loaded the first time
 * a code block is drawn. Its HTML is read back into colored runs per line, kept in a cache by language and code.
 */
import type { HLJSApi, LanguageFn } from 'highlight.js'

/** The languages a code block offers, by id, with the name shown. `plaintext` is never highlighted. */
export const CODE_LANGUAGES: Record<string, string> = {
  plaintext: 'Plain text', bash: 'Bash', c: 'C', cpp: 'C++', csharp: 'C#', css: 'CSS', dockerfile: 'Dockerfile',
  go: 'Go', html: 'HTML', java: 'Java', javascript: 'JavaScript', json: 'JSON', kotlin: 'Kotlin', markdown: 'Markdown',
  php: 'PHP', python: 'Python', ruby: 'Ruby', rust: 'Rust', sql: 'SQL', swift: 'Swift', typescript: 'TypeScript', yaml: 'YAML',
}

export const languageOf = (value: unknown): string => (typeof value === 'string' && value in CODE_LANGUAGES ? value : 'plaintext')

/** A run of one color: `scope` is the highlight.js class without its prefix (`keyword`, `string`), or '' for plain. */
export interface CodeRun {
  text: string
  scope: string
}

let hljs: HLJSApi | null = null
let pending: Promise<void> | null = null
const listeners = new Set<() => void>()

async function load(): Promise<void> {
  const [core, ...languages] = await Promise.all([
    import('highlight.js/lib/core'),
    import('highlight.js/lib/languages/bash'),
    import('highlight.js/lib/languages/c'),
    import('highlight.js/lib/languages/cpp'),
    import('highlight.js/lib/languages/csharp'),
    import('highlight.js/lib/languages/css'),
    import('highlight.js/lib/languages/dockerfile'),
    import('highlight.js/lib/languages/go'),
    import('highlight.js/lib/languages/xml'),
    import('highlight.js/lib/languages/java'),
    import('highlight.js/lib/languages/javascript'),
    import('highlight.js/lib/languages/json'),
    import('highlight.js/lib/languages/kotlin'),
    import('highlight.js/lib/languages/markdown'),
    import('highlight.js/lib/languages/php'),
    import('highlight.js/lib/languages/python'),
    import('highlight.js/lib/languages/ruby'),
    import('highlight.js/lib/languages/rust'),
    import('highlight.js/lib/languages/sql'),
    import('highlight.js/lib/languages/swift'),
    import('highlight.js/lib/languages/typescript'),
    import('highlight.js/lib/languages/yaml'),
  ])
  const ids = ['bash', 'c', 'cpp', 'csharp', 'css', 'dockerfile', 'go', 'html', 'java', 'javascript', 'json', 'kotlin', 'markdown', 'php', 'python', 'ruby', 'rust', 'sql', 'swift', 'typescript', 'yaml']
  const api = core.default
  languages.forEach((module, i) => api.registerLanguage(ids[i], module.default as LanguageFn))
  hljs = api
}

/** Starts loading the highlighter once; listeners hear when it is ready (or failed: code stays plain). */
export function loadHighlighter(): Promise<void> {
  pending ??= load().then(
    () => listeners.forEach((listener) => listener()),
    () => listeners.forEach((listener) => listener()),
  )
  return pending
}

/** Calls back when the highlighter arrives; returns the unsubscribe. */
export function onHighlighter(listener: () => void): () => void {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

/** Tabs as four spaces: a code block is drawn on a grid of equal characters. */
export const codeLines = (code: string): string[] => code.replace(/\t/g, '    ').split(/\r?\n/)

const ENTITIES: Record<string, string> = { '&amp;': '&', '&lt;': '<', '&gt;': '>', '&quot;': '"', '&#x27;': "'", '&#39;': "'" }
const decode = (html: string) => html.replace(/&(amp|lt|gt|quot|#x27|#39);/g, (e) => ENTITIES[e])

/** highlight.js's HTML as runs per line; a span's scope is its first class, the innermost span wins. */
export function runsFromHtml(html: string): CodeRun[][] {
  const lines: CodeRun[][] = [[]]
  const scopes: string[] = []
  const push = (text: string) => {
    const parts = decode(text).split('\n')
    parts.forEach((part, i) => {
      if (i > 0) lines.push([])
      if (part) lines[lines.length - 1].push({ text: part, scope: scopes[scopes.length - 1] ?? '' })
    })
  }
  const tag = /<span class="([^"]*)">|<\/span>/g
  let at = 0
  for (let m = tag.exec(html); m; m = tag.exec(html)) {
    push(html.slice(at, m.index))
    if (m[1] !== undefined) scopes.push(m[1].split(' ')[0].replace(/^hljs-/, ''))
    else scopes.pop()
    at = tag.lastIndex
  }
  push(html.slice(at))
  return lines
}

const MAX_CACHED = 600
const cache = new Map<string, CodeRun[][]>()

/**
 * The code's lines as colored runs. Before the highlighter is ready (it starts loading here), or for plain text, each
 * line is one plain run; those are not cached, so the colors come once it arrives.
 */
export function highlighted(code: string, language: string): CodeRun[][] {
  const lang = languageOf(language)
  const plain = () => codeLines(code).map((line) => (line ? [{ text: line, scope: '' }] : []))
  if (lang === 'plaintext') return plain()
  if (!hljs) {
    void loadHighlighter()
    return plain()
  }
  const key = `${lang}\n${code}`
  let runs = cache.get(key)
  if (!runs) {
    try {
      runs = runsFromHtml(hljs.highlight(code.replace(/\t/g, '    '), { language: lang, ignoreIllegals: true }).value)
    } catch {
      runs = plain()
    }
    // ponytail: drop-all eviction; an LRU if boards with hundreds of edited blocks thrash it.
    if (cache.size >= MAX_CACHED) cache.clear()
    cache.set(key, runs)
  }
  return runs
}

/** The colors of each scope, for a light and a dark block; '' is plain text. */
const LIGHT: Record<string, string> = {
  '': '#24292f', keyword: '#cf222e', built_in: '#8250df', type: '#8250df', literal: '#0550ae', number: '#0550ae',
  string: '#0a3069', regexp: '#0a3069', comment: '#6e7781', doc: '#6e7781', meta: '#953800', title: '#8250df',
  attr: '#0550ae', attribute: '#0550ae', variable: '#953800', params: '#24292f', symbol: '#0550ae', tag: '#116329',
  name: '#116329', selector: '#116329', property: '#0550ae', section: '#0550ae', bullet: '#953800', subst: '#24292f',
  addition: '#116329', deletion: '#82071e', operator: '#cf222e', punctuation: '#24292f', template: '#0a3069',
}

const DARK: Record<string, string> = {
  '': '#d4d4d4', keyword: '#569cd6', built_in: '#4ec9b0', type: '#4ec9b0', literal: '#569cd6', number: '#b5cea8',
  string: '#ce9178', regexp: '#d16969', comment: '#6a9955', doc: '#6a9955', meta: '#c586c0', title: '#dcdcaa',
  attr: '#9cdcfe', attribute: '#9cdcfe', variable: '#9cdcfe', params: '#9cdcfe', symbol: '#b5cea8', tag: '#569cd6',
  name: '#569cd6', selector: '#d7ba7d', property: '#9cdcfe', section: '#569cd6', bullet: '#d7ba7d', subst: '#d4d4d4',
  addition: '#b5cea8', deletion: '#ce9178', operator: '#d4d4d4', punctuation: '#d4d4d4', template: '#ce9178',
}

export const CODE_BACKGROUND = { light: '#f6f8fa', dark: '#1e1e1e' }

export const scopeColor = (scope: string, dark: boolean): string => {
  const colors = dark ? DARK : LIGHT
  return colors[scope] ?? colors['']
}
