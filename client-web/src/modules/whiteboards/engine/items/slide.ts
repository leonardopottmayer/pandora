import type { BoardItem } from '../model'
import { registerItemType, type ItemTypeDefinition } from '../registry'
import { frameType } from './frame'

export const slideNotes = (item: BoardItem): string => (typeof item.data.notes === 'string' ? item.data.notes : '')

/**
 * A presentation slide: a frame kept at 16:9 with a fill, speaker `notes` and an `order`. It holds items as a frame
 * does; a board with slides presents them and not its frames.
 */
export const slideType: ItemTypeDefinition = {
  ...frameType,
  type: 'slide',
  styles: ['fill', 'details'],
  defaultSize: { w: 960, h: 540 },
  keepRatio: true,
  create: () => ({ title: '', style: { fill: 'white' } }),
}

export const registerSlide = (): void => registerItemType(slideType)
