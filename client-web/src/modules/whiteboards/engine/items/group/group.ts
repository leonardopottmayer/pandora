import { registerItemType, type ItemTypeDefinition } from '../../registry'

/**
 * A group (spec Q4): no box of its own, the store makes it the box around its members. It draws nothing; a click on a
 * member selects it, and it moves, orders, copies and deletes its members as one.
 */
export const groupType: ItemTypeDefinition = {
  type: 'group',
  defaultSize: { w: 1, h: 1 },
  create: () => ({}),
  draw: () => {},
  hitTest: () => false,
  textBox: () => null,
  styles: [],
  container: 'group',
  fixedRotation: true,
}

export const registerGroup = (): void => registerItemType(groupType)
