import type { Point } from '../geometry'
import type { BoardItem, ItemData } from '../model'
import { newId } from '../model'
import { patchOf, type ItemPatch } from '../commands'
import { registerItemType, type ItemTypeDefinition, type TextSlot } from '../registry'
import { familyOf, fontSizeOf } from '../textLayout'
import { fillWith, inkOn } from './drawText'

/** A table's column, as the document keeps it. A foreign key is not a flag: it comes from the references. */
export interface DbColumn {
  id: string
  name: string
  type?: string
  pk?: boolean
  nn?: boolean
  uk?: boolean
  identity?: boolean
  default?: string
  check?: string
  comment?: string
}

/** A reference between two tables: a connector's `data.reference`, child (`from`) columns to parent (`to`) ones. */
export interface DbReference {
  columns: { from: string; to: string }[]
  name?: string
  onDelete?: string
  onUpdate?: string
}

export const HEADER = 34
const PAD = 10
const BADGE = 22
const MAX_COLUMNS = 200
const MIN_SCREEN_SIZE = 4

export const NAME_KEY = 'name'
const nameKey = (id: string) => `n:${id}`
const typeKey = (id: string) => `t:${id}`

export const columnsOf = (item: BoardItem): DbColumn[] =>
  Array.isArray(item.data.columns) ? (item.data.columns as DbColumn[]).filter((c) => c && typeof c.id === 'string') : []

/** A row's height: the table's text size and a little room. */
export const rowHeight = (item: BoardItem): number => Math.round((fontSizeOf(item.data.style) * 4) / 3)
const textSize = (item: BoardItem): number => Math.round(rowHeight(item) * 0.58)

const titleOf = (item: BoardItem): string => {
  const name = typeof item.data.name === 'string' ? item.data.name : ''
  return typeof item.data.schema === 'string' && item.data.schema ? `${item.data.schema}.${name}` : name
}

/** Each table's foreign key columns, from the connectors whose `reference` names them. */
export function foreignKeysOf(items: Iterable<BoardItem>): Map<string, Set<string>> {
  const found = new Map<string, Set<string>>()
  for (const item of items) {
    const reference = item.data.reference as DbReference | undefined
    const table = (item.data.from as { item?: string } | undefined)?.item
    if (!reference?.columns || !table) continue
    const set = found.get(table) ?? new Set<string>()
    for (const pair of reference.columns) set.add(pair.from)
    found.set(table, set)
  }
  return found
}

/** The small flags after a column's type. */
const flagsOf = (column: DbColumn): string[] =>
  [column.uk && 'UK', column.identity && 'AI', column.check && 'CK', column.default && 'DF'].filter((f): f is string => !!f)

/** A name not used by another column, for a new one. */
function freeName(columns: DbColumn[]): string {
  const used = new Set(columns.map((c) => c.name.toLowerCase()))
  for (let n = columns.length + 1; ; n++) if (!used.has(`column_${n}`)) return `column_${n}`
}

export const withColumns = (item: BoardItem, columns: DbColumn[]): ItemData => ({ ...item.data, columns })

/** The table with a new column after `afterId` (or at the end), and that column's id. */
export function addColumn(item: BoardItem, afterId?: string): { data: ItemData; id: string } | null {
  const columns = columnsOf(item)
  if (columns.length >= MAX_COLUMNS) return null
  const column: DbColumn = { id: newId(), name: freeName(columns) }
  const at = afterId ? columns.findIndex((c) => c.id === afterId) + 1 : columns.length
  return { data: withColumns(item, [...columns.slice(0, at || columns.length), column, ...columns.slice(at || columns.length)]), id: column.id }
}

/** A key badge: a small key drawn at (x, y), gold for a primary key, blue for a foreign one. */
function drawKey(ctx: CanvasRenderingContext2D, x: number, y: number, size: number, color: string) {
  const r = size * 0.22
  ctx.strokeStyle = color
  ctx.lineWidth = Math.max(1.2, size * 0.1)
  ctx.beginPath()
  ctx.arc(x + r, y, r, 0, Math.PI * 2)
  ctx.moveTo(x + r * 2, y)
  ctx.lineTo(x + size * 0.85, y)
  ctx.moveTo(x + size * 0.7, y)
  ctx.lineTo(x + size * 0.7, y + r)
  ctx.stroke()
}

/**
 * A database table: a header with its name, then one row per column with its key badge, name (bold when NOT NULL),
 * type and flags. Its height follows its columns; names and types are edited in place.
 */
export const dbTableType: ItemTypeDefinition = {
  type: 'dbtable',
  defaultSize: { w: 280, h: HEADER + 24 * 2 },
  create: () => ({
    name: 'table',
    columns: [
      { id: newId(), name: 'id', type: 'bigint', pk: true, nn: true, identity: true },
      { id: newId(), name: 'name', type: 'varchar(120)', nn: true },
    ],
    style: { fill: 'blue' },
  }),
  draw(item, env) {
    const { ctx, host } = env
    const fill = String(item.data.style?.fill ?? 'blue')
    const row = rowHeight(item)
    const size = textSize(item)
    const family = familyOf(item.data.style, host.fontFamily)
    fillWith(item, env, 'white', { x: 0, y: 0, w: item.w, h: item.h })
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: HEADER })
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = 1 / env.zoom
    ctx.strokeRect(0, 0, item.w, item.h)

    const readable = size * env.zoom >= MIN_SCREEN_SIZE
    ctx.save()
    ctx.beginPath()
    ctx.rect(0, 0, item.w, item.h)
    ctx.clip()
    ctx.textBaseline = 'middle'
    if (readable) {
      ctx.fillStyle = inkOn(host.color, fill)
      ctx.font = `600 ${size + 2}px ${family}`
      ctx.textAlign = 'left'
      ctx.fillText(titleOf(item), PAD, HEADER / 2)
    }

    const ink = inkOn(host.color, 'white')
    const muted = host.color('gray')
    const foreign = env.foreignKeys?.get(item.id)
    columnsOf(item).forEach((column, i) => {
      const top = HEADER + i * row
      const mid = top + row / 2
      if (i > 0) {
        ctx.strokeStyle = 'rgba(127, 127, 127, 0.25)'
        ctx.beginPath()
        ctx.moveTo(0, top)
        ctx.lineTo(item.w, top)
        ctx.stroke()
      }
      if (env.lod || !readable) {
        ctx.fillStyle = 'rgba(127, 127, 127, 0.35)'
        ctx.fillRect(BADGE + PAD, mid - size / 4, Math.min(item.w * 0.4, column.name.length * size * 0.55), size / 2)
        return
      }
      const isFk = !!foreign?.has(column.id)
      if (column.pk) drawKey(ctx, PAD - 4, mid, size, '#d4a017')
      if (isFk) drawKey(ctx, PAD - 4 + (column.pk ? size * 0.5 : 0), mid + (column.pk ? size * 0.3 : 0), size, '#3b82f6')
      ctx.textAlign = 'left'
      ctx.fillStyle = ink
      ctx.font = `${column.nn || column.pk ? 600 : 400} ${size}px ${family}`
      ctx.fillText(column.name, BADGE + PAD, mid)

      // The flags at the right edge, the type before them.
      ctx.textAlign = 'right'
      const flagFont = `600 ${Math.round(size * 0.72)}px ${family}`
      ctx.font = flagFont
      ctx.fillStyle = muted
      let right = item.w - PAD
      for (const flag of flagsOf(column).reverse()) {
        ctx.fillText(flag, right, mid)
        right -= env.measure(flag, flagFont) + 5
      }
      ctx.font = `400 ${size}px ${family}`
      ctx.fillText(column.type ?? '', right, mid)
    })
    ctx.restore()
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  titles(item) {
    const row = rowHeight(item)
    const split = BADGE + PAD + (item.w - BADGE - PAD * 2) * 0.5
    const slots: TextSlot[] = [{ key: NAME_KEY, box: { x: 0, y: 0, w: item.w, h: HEADER } }]
    columnsOf(item).forEach((column, i) => {
      const y = HEADER + i * row
      slots.push({ key: nameKey(column.id), box: { x: BADGE + PAD, y, w: split - BADGE - PAD, h: row } })
      slots.push({ key: typeKey(column.id), box: { x: split, y, w: item.w - split, h: row } })
    })
    return slots
  },
  titleText(item, key) {
    if (key === NAME_KEY) return typeof item.data.name === 'string' ? item.data.name : ''
    const column = columnsOf(item).find((c) => c.id === key.slice(2))
    return (key.startsWith('n:') ? column?.name : column?.type) ?? ''
  },
  withTitle(item, key, title) {
    const text = title.replace(/\n/g, ' ').trim().slice(0, 100)
    if (key === NAME_KEY) return text ? { ...item.data, name: text } : item.data
    const id = key.slice(2)
    const columns = columnsOf(item)
    if (key.startsWith('t:')) return withColumns(item, columns.map((c) => (c.id === id ? { ...c, type: text || undefined } : c)))
    // A column keeps a name of its own: an empty or taken one is left as it was.
    if (!text || columns.some((c) => c.id !== id && c.name.toLowerCase() === text.toLowerCase())) return item.data
    return withColumns(item, columns.map((c) => (c.id === id ? { ...c, name: text } : c)))
  },
  nextTitle(item, key, way) {
    const columns = columnsOf(item)
    const at = columns.findIndex((c) => c.id === key.slice(2))
    if (way === 'enter') {
      if (key === NAME_KEY && !columns.length) {
        const added = addColumn(item)
        return added && { data: added.data, key: nameKey(added.id) }
      }
      if (at < 0 || at < columns.length - 1) return null
      const added = addColumn(item)
      return added && { data: added.data, key: nameKey(added.id) }
    }
    // Tab: header → first name, name → type → next name; Shift+Tab goes back.
    const order = [NAME_KEY, ...columns.flatMap((c) => [nameKey(c.id), typeKey(c.id)])]
    const next = order[order.indexOf(key) + (way === 'back' ? -1 : 1)]
    return next ? { key: next } : null
  },
  styles: ['fill', 'fontSize', 'font', 'addColumn', 'removeColumn', 'details'],
  fixedRotation: true,
  autoHeight: true,
  fitHeight: (item) => HEADER + Math.max(1, columnsOf(item).length) * rowHeight(item),
  // ponytail: the bar removes the last column; the panel (T3) removes, moves and flags any column.
  commands: {
    addColumn: (item) => addColumn(item)?.data ?? item.data,
    removeColumn: (item) => withColumns(item, columnsOf(item).slice(0, -1)),
  },
}

export const registerDbTable = (): void => registerItemType(dbTableType)

/** A connector's reference, when it has one. */
export const referenceOf = (item: BoardItem): DbReference | null => {
  const reference = item.data.reference as DbReference | undefined
  return reference && Array.isArray(reference.columns) ? reference : null
}

/**
 * What a reference's columns make of it: the parent end is "one" when every FK column is NOT NULL (else zero or one),
 * the child end "one" when the FK columns are unique together (else many), and it is identifying when they are all
 * in the child's primary key.
 */
export function referenceShape(reference: DbReference, child: BoardItem): { parentEnd: string; childEnd: string; identifying: boolean } {
  const columns = columnsOf(child)
  const fk = reference.columns.map((p) => columns.find((c) => c.id === p.from)).filter((c): c is DbColumn => !!c)
  const ids = new Set(fk.map((c) => c.id))
  const pk = columns.filter((c) => c.pk)
  const uniques = (Array.isArray(child.data.uniques) ? child.data.uniques : []) as { columns?: string[] }[]
  const sameSet = (list: string[]) => list.length === ids.size && list.every((id) => ids.has(id))
  const unique =
    (fk.length === 1 && !!fk[0].uk) || (pk.length > 0 && sameSet(pk.map((c) => c.id))) || uniques.some((u) => sameSet(u.columns ?? []))
  return {
    parentEnd: fk.length && fk.every((c) => c.nn || c.pk) ? 'er-one' : 'er-zero-one',
    childEnd: unique ? 'er-zero-one' : 'er-zero-many',
    identifying: fk.length > 0 && fk.every((c) => c.pk),
  }
}

/**
 * The references a change left naming columns that are gone: each loses those pairs, and one left with none is no
 * longer a reference (its connector goes too), as the backend keeps them.
 */
export function brokenReferences(items: BoardItem[], find: (id: string) => BoardItem | undefined): { patches: ItemPatch[]; removed: BoardItem[] } {
  const patches: ItemPatch[] = []
  const removed: BoardItem[] = []
  const ids = (id: unknown) => new Set(columnsOf(find(String(id)) ?? ({ data: {} } as BoardItem)).map((c) => c.id))
  for (const item of items) {
    const reference = referenceOf(item)
    if (!reference) continue
    const from = ids((item.data.from as { item?: string } | undefined)?.item)
    const to = ids((item.data.to as { item?: string } | undefined)?.item)
    const columns = reference.columns.filter((p) => from.has(p.from) && to.has(p.to))
    if (columns.length === reference.columns.length) continue
    if (!columns.length) removed.push(item)
    else patches.push(patchOf(item, { data: { ...item.data, reference: { ...reference, columns } } }))
  }
  return { patches, removed }
}

/** The column whose row is under a board point, or null (the header, or outside the rows). */
export function columnAt(table: BoardItem, p: Point): DbColumn | null {
  const index = Math.floor((p.y - table.y - HEADER) / rowHeight(table))
  return p.y >= table.y + HEADER && index >= 0 ? (columnsOf(table)[index] ?? null) : null
}

/** Where a reference meets a table: the column's row, on the side facing `toward` (tables never turn). */
export function columnPort(table: BoardItem, columnId: string, toward: Point): { point: Point; dir: Point } {
  const index = Math.max(0, columnsOf(table).findIndex((c) => c.id === columnId))
  const y = table.y + HEADER + (index + 0.5) * rowHeight(table)
  const right = toward.x >= table.x + table.w / 2
  return { point: { x: right ? table.x + table.w : table.x, y }, dir: { x: right ? 1 : -1, y: 0 } }
}

/** A serial column's plain integer type, for the column that refers to it. */
const plainType = (type: string | undefined): string | undefined =>
  type && ({ serial: 'integer', bigserial: 'bigint', smallserial: 'smallint' } as Record<string, string>)[type.toLowerCase()] || type

/**
 * The reference a drag from `child` (starting at `start`) to `parent` (dropped at `drop`) makes. Dropped on a parent
 * column, it refers to that column, else to the parent's primary key; started on a child column with one target, that
 * column is the foreign key, else new NOT NULL columns named `<parent>_<column>` are added to the child (returned as
 * `childData`). Null when the parent has nothing to refer to.
 */
export function newReference(child: BoardItem, parent: BoardItem, start: Point, drop: Point): { reference: DbReference; childData?: ItemData } | null {
  const dropped = columnAt(parent, drop)
  const targets = dropped ? [dropped] : columnsOf(parent).filter((c) => c.pk)
  if (!targets.length) return null
  const started = columnAt(child, start)
  if (started && targets.length === 1) return { reference: { columns: [{ from: started.id, to: targets[0].id }] } }

  const columns = [...columnsOf(child)]
  const pairs = targets.map((target) => {
    const base = `${String(parent.data.name ?? 'parent')}_${target.name}`.slice(0, 95)
    let name = base
    for (let n = 2; columns.some((c) => c.name.toLowerCase() === name.toLowerCase()); n++) name = `${base}_${n}`
    const column: DbColumn = { id: newId(), name, ...(plainType(target.type) ? { type: plainType(target.type) } : {}), nn: true }
    columns.push(column)
    return { from: column.id, to: target.id }
  })
  return { reference: { columns: pairs }, childData: withColumns(child, columns) }
}
