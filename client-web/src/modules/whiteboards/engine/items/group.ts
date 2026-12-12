import { union } from '../geometry'
import { registerItemType, type ItemTypeDefinition } from '../registry'

/**
 * Items picked and moved as one. It has no box of its own (the store makes it the box around its members) and draws
 * nothing; a click on a member picks it.
 */
export const groupType: ItemTypeDefinition = {
  type: 'group',
  defaultSize: { w: 1, h: 1 },
  create: () => ({}),
  draw: () => {},
  hitTest: () => false,
  textBox: () => null,
  container: 'group',
  fixedRotation: true,
  place(item, board) {
    const box = union(board.membersOf(item.id).map((m) => ({ x: m.x, y: m.y, w: m.w, h: m.h }))) ?? { x: 0, y: 0, w: 0, h: 0 }
    return { ...item, ...box, rotation: 0 }
  },
}

export const registerGroup = (): void => registerItemType(groupType)
