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

/** How an earlier state of a board was kept (W8): web edits, before an agent's change, before a restore, by hand. */
export type BoardHistorySource = 'edit' | 'agent' | 'restore' | 'named'

/** An entry of a board's history, without its document. */
export interface BoardHistoryEntryDto {
  number: number
  createdAt: string
  source: BoardHistorySource
  /** On the entry kept before a restore: the version that restore brought back. */
  restoredFrom: number | null
  name: string | null
  itemCount: number
}

export interface BoardHistoryVersionDto extends BoardHistoryEntryDto {
  document: BoardDocument
}
