// Mirrors the Files backend DTOs (docs/modules/files/en/product-plan.md §6) and the agent's bridge (§4.5).

export type SelectionMode = 'include' | 'exclude'

/** A selection mark: the deepest marked ancestor of a folder decides whether it is cataloged. `/` is the root. */
export interface Mark {
  path: string
  mode: SelectionMode
}

export interface FilesPreferences {
  isEnabled: boolean
}

export interface Root {
  id: string
  deviceId: string
  name: string
  localPath: string
  caseSensitive: boolean
  includeHidden: boolean
  /** Daily, in the device's local time (`"03:00:00"`); null scans only on demand. */
  scanTime: string | null
  status: 'active' | 'removed'
  lastCompletedScanAt: string | null
  entryCount: number
  marks: Mark[]
}

export interface RootSettings {
  name: string
  scanTime: string | null
  includeHidden: boolean
  /** Null on a new root takes the device platform's default. */
  caseSensitive: boolean | null
}

export interface NewRoot extends RootSettings {
  deviceId: string
  localPath: string
}

export type FilterAction = 'include' | 'exclude'
export type FilterTarget = 'file' | 'folder'
export type FilterMatcher = 'extension' | 'glob' | 'starts-with' | 'ends-with' | 'contains' | 'regex'

/** The scope is the most specific of scopePath (needs rootId) → rootId → deviceId → the whole account. */
export interface FilterInput {
  deviceId: string | null
  rootId: string | null
  scopePath: string | null
  name: string
  action: FilterAction
  appliesTo: FilterTarget
  matcher: FilterMatcher
  pattern: string
  caseSensitive: boolean | null
  isEnabled: boolean
}

export interface Filter extends FilterInput {
  id: string
  isBuiltin: boolean
}

export interface FilterPreview {
  count: number
  sample: { id: string; rootId: string; relativePath: string }[]
}

/**
 * What a file's bytes say (F2). Every field is optional; `{}` means read, nothing found. `takenAt` is the
 * camera's clock, without a time zone (`"2024-07-10T14:00:00"`).
 */
export interface FileMetadata {
  takenAt?: string | null
  camera?: string | null
  latitude?: number | null
  longitude?: number | null
  width?: number | null
  height?: number | null
  durationSeconds?: number | null
  title?: string | null
  artist?: string | null
  album?: string | null
  pages?: number | null
}

export type EntryStatus = 'present' | 'missing' | 'excluded'
export type FileCategory = 'video' | 'audio' | 'image' | 'document' | 'ebook' | 'archive' | 'code' | 'other'

export interface Entry {
  id: string
  rootId: string
  kind: 'file' | 'directory'
  relativePath: string
  parentPath: string
  name: string
  extension: string | null
  category: FileCategory | null
  sizeBytes: number
  modifiedAt: string | null
  /** Null until the agent reads the file, and for files it does not read. */
  metadata: FileMetadata | null
  status: EntryStatus
  missingSince: string | null
  keptAt: string | null
  firstSeenAt: string
}

/** A page without a total. */
export interface Page<T> {
  items: T[]
  hasMore: boolean
}

/** By the shorter side, so a video filmed upright counts as what it was filmed in. */
export type Resolution = 'sd' | 'hd' | 'full-hd' | '4k'

export interface SearchCriteria {
  q?: string
  rootId?: string
  category?: FileCategory
  status?: EntryStatus | 'all'
  /** Days (`YYYY-MM-DD`), both inclusive, by the camera's clock. */
  takenFrom?: string
  takenTo?: string
  resolution?: Resolution
  /** Seconds. */
  minDuration?: number
  maxDuration?: number
}

export type ScanStatus = 'running' | 'completed' | 'aborted' | 'held'

export interface Scan {
  id: string
  rootId: string
  status: ScanStatus
  startedAt: string
  lastBatchAt: string | null
  finishedAt: string | null
  seen: number
  created: number
  changed: number
  moved: number
  missing: number
  excluded: number
  error: string | null
}

/** A node of the review tree: a root at the top (path `/`), then folders and entries counting what waits below. */
export interface ReviewNode {
  rootId: string
  name: string
  path: string
  count: number
  hasChildren: boolean
  entryId: string | null
  status: 'missing' | 'excluded' | null
  kind: 'file' | 'directory' | null
}

export interface ReviewDecision {
  entryIds: string[]
  folders: { rootId: string; path: string }[]
}

// ── The agent, through the desktop bridge ──

/** A folder from `files.listFolders`; `catalogPath` is set when listing inside a root. */
export interface AgentFolder {
  name: string
  path: string
  catalogPath: string | null
}

export interface ScanProgress {
  rootId: string
  scanId: string | null
  state: 'running' | 'completed' | 'held' | 'aborted' | 'failed'
  walked: number
  fingerprinted: number
  error: string | null
}

/** `files.status`: what this PC's agent knows. */
export interface AgentStatus {
  /** False when the server rejected the device key (not paired, or revoked). */
  paired: boolean
  enabled: boolean | null
  roots: { id: string }[]
  running: ScanProgress | null
  lastError: string | null
}

/** The decimal and long fields of this module's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set([
  'sizeBytes',
])

// ── Library ──

/** A library file. `hasThumbnail`: an image the server could read, served small at `/thumbnail`. */
export interface LibraryFile {
  id: string
  folderId: string | null
  name: string
  extension: string | null
  contentType: string
  category: FileCategory
  sizeBytes: number
  width: number | null
  height: number | null
  hasThumbnail: boolean
  tagIds: string[]
  /** How many places use it. */
  usageCount: number | null
  createdAt: string
  updatedAt: string | null
}

/** Where a module uses a library file; `url` opens it in Pandora. */
export interface LibraryUsage {
  fileId: string
  module: string
  label: string
  url: string | null
}

export interface LibraryFileDetail {
  file: LibraryFile
  originalFileName: string
  usages: LibraryUsage[]
}

/** `module` marks a module's own folder (finances, notes, projects, whiteboards). */
export interface LibraryFolder {
  id: string
  parentId: string | null
  name: string
  module: string | null
  fileCount: number
}

export interface LibraryTree {
  folders: LibraryFolder[]
  rootFileCount: number
  totalFileCount: number
}

export interface LibraryTag {
  id: string
  name: string
  color: string | null
}

export interface LibraryCriteria {
  folderId?: string
  root?: boolean
  q?: string
  category?: FileCategory
  tagIds?: string[]
  unused?: boolean
}

export interface LibraryFileChange {
  name?: string
  folderId?: string
  toRoot?: boolean
  tagIds?: string[]
}
