// Mirrors of the Whiteboards API (backend/src/Modules/Whiteboards/.../Dtos/BoardDtos.cs).

import type { BoardDocument } from './engine/model'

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
/** A template that comes in a pack; `template` (`pack.key`) creates a board from it. */
export interface PackTemplateDto {
  template: string
  packName: string
  name: string
  itemCount: number
  document: BoardDocument
}

export interface UserTemplateDto {
  id: string
  name: string
  itemCount: number
  createdAt: string
  updatedAt: string | null
  document: BoardDocument
}

/** A pack of shapes or icons the user can use: Pandora's own, or one of theirs. */
export interface PackDto {
  id: string
  key: string
  name: string
  description: string | null
  access: string
  revision: number
  isOwn: boolean
}

/** A pack's item with its catalog data; a shape's is its size and colors (`w`, `h`, `fill`, `stroke`). */
export interface PackItemDto {
  kind: 'shape' | 'icon' | string
  key: string
  name: string
  tags: string[]
  data: Record<string, unknown>
}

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
