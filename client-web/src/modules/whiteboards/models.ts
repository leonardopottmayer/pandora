import type { BoardDocument } from './engine/model'

export interface BoardSummaryDto {
  id: string
  name: string
  archived: boolean
  itemCount: number
  createdAt: string
  updatedAt: string | null
}

export interface BoardDto extends BoardSummaryDto {
  version: number
  document: BoardDocument
}

export interface BoardVersionDto {
  version: number
}
