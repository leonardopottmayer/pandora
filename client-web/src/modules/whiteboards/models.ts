import type { BoardDocument } from './engine/model'

export interface BoardSummaryDto {
  id: string
  name: string
  archived: boolean
  itemCount: number
  createdAt: string
  updatedAt: string | null
  /** The web took a picture of it (spec Q6): its thumbnail. */
  hasPicture: boolean
}

/** A template a board starts from: built-in (id a name, as `kanban`) or the user's (id a board id). */
export interface BoardTemplateDto {
  id: string
  name: string
  builtIn: boolean
  itemCount: number
  hasPicture: boolean
  updatedAt: string | null
}

export interface BoardDto extends BoardSummaryDto {
  version: number
  document: BoardDocument
  kind: 'board' | 'template'
  /** The document version its last picture shows; null when it has none. */
  pictureVersion: number | null
}

export interface BoardVersionDto {
  version: number
}
