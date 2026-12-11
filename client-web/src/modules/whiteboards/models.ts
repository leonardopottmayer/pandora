// Mirrors of the Whiteboards API (backend/src/Modules/Whiteboards/.../Dtos/BoardDtos.cs).

/** A board document; the engine reads and writes it (format version 1). */
export interface BoardDocument {
  version: 1
  board?: Record<string, unknown>
  items: Record<string, unknown>[]
}

export interface BoardSummaryDto {
  id: string
  name: string
  archived: boolean
  itemCount: number
  createdAt: string
  updatedAt: string | null
  hasPicture: boolean
}

/** A board with its document and the version the next save must name. */
export interface BoardDto {
  id: string
  name: string
  archived: boolean
  itemCount: number
  createdAt: string
  updatedAt: string | null
  version: number
  document: BoardDocument
}

/** A template the user saved from a board, with its document (the gallery draws its preview from it). */
export interface UserTemplateDto {
  id: string
  name: string
  itemCount: number
  createdAt: string
  updatedAt: string | null
  document: BoardDocument
}
