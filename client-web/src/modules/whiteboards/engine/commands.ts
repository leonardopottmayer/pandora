import type { BoardItem } from './model'
import type { ItemStore } from './store'

/** A change to the board with its inverse (spec §5). Commands keep only what they touch, never a copy of the board. */
export interface Command {
  apply(store: ItemStore): void
  revert(store: ItemStore): void
}

export class AddItems implements Command {
  private readonly items: BoardItem[]
  constructor(items: BoardItem[]) {
    this.items = items
  }
  apply(store: ItemStore) {
    this.items.forEach((item) => store.set(item))
  }
  revert(store: ItemStore) {
    this.items.forEach((item) => store.remove(item.id))
  }
}

export class RemoveItems implements Command {
  private readonly items: BoardItem[]
  constructor(items: BoardItem[]) {
    this.items = items
  }
  apply(store: ItemStore) {
    this.items.forEach((item) => store.remove(item.id))
  }
  revert(store: ItemStore) {
    this.items.forEach((item) => store.set(item))
  }
}

export interface ItemPatch {
  id: string
  before: Partial<BoardItem>
  after: Partial<BoardItem>
}

/** Changes fields of items. Generic: any field of any type, so a new type needs no command of its own. */
export class PatchItems implements Command {
  readonly patches: ItemPatch[]
  constructor(patches: ItemPatch[]) {
    this.patches = patches
  }
  apply(store: ItemStore) {
    this.patches.forEach((p) => patch(store, p.id, p.after))
  }
  revert(store: ItemStore) {
    this.patches.forEach((p) => patch(store, p.id, p.before))
  }
}

export class Batch implements Command {
  private readonly commands: Command[]
  constructor(commands: Command[]) {
    this.commands = commands
  }
  apply(store: ItemStore) {
    this.commands.forEach((c) => c.apply(store))
  }
  revert(store: ItemStore) {
    ;[...this.commands].reverse().forEach((c) => c.revert(store))
  }
}

function patch(store: ItemStore, id: string, fields: Partial<BoardItem>) {
  const item = store.get(id)
  if (item) store.set({ ...item, ...fields } as BoardItem)
}

/** Builds a patch from the fields to change, reading their current values as the "before". */
export function patchOf(item: BoardItem, after: Partial<BoardItem>): ItemPatch {
  const before: Partial<BoardItem> = {}
  for (const key of Object.keys(after)) before[key] = item[key]
  return { id: item.id, before, after }
}

const LIMIT = 500

/**
 * Undo and redo over the commands, the last {@link LIMIT} kept. `settle` runs after each new command and returns what
 * follows from it (the trees laid out again, W3 D2), applied and recorded in the same undo step.
 */
export class History {
  private done: Command[] = []
  private undone: Command[] = []

  private readonly store: ItemStore
  private readonly settle?: (store: ItemStore) => Command | null
  constructor(store: ItemStore, settle?: (store: ItemStore) => Command | null) {
    this.store = store
    this.settle = settle
  }

  /** Applies a command and records it. */
  run(command: Command): void {
    command.apply(this.store)
    this.record(command)
  }

  /** Records a command already applied (a drag applied live, recorded once when it ends). */
  record(command: Command): void {
    const follow = this.settle?.(this.store)
    if (follow) {
      follow.apply(this.store)
      command = new Batch([command, follow])
    }
    this.done.push(command)
    if (this.done.length > LIMIT) this.done.shift()
    this.undone = []
  }

  undo(): boolean {
    const command = this.done.pop()
    if (!command) return false
    command.revert(this.store)
    this.undone.push(command)
    return true
  }

  redo(): boolean {
    const command = this.undone.pop()
    if (!command) return false
    command.apply(this.store)
    this.done.push(command)
    return true
  }

  get canUndo(): boolean {
    return this.done.length > 0
  }

  get canRedo(): boolean {
    return this.undone.length > 0
  }
}
