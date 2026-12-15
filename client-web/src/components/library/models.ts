// The library (Files) as every module sees it: Files' own screens and the picker modules attach from.

/** The catalog's coarse kinds of file, which the library shares. */
export type FileCategory = 'video' | 'audio' | 'image' | 'document' | 'ebook' | 'archive' | 'code' | 'other'

/** The long fields of the library's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set(['sizeBytes'])

/** A page of files without a total. */
export interface LibraryFilePage {
  items: LibraryFile[]
  hasMore: boolean
}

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
