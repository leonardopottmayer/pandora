import type { Point, Rect } from '../geometry'
import { newId, type BoardItem, type ItemData } from '../model'
import { registerItemType, type ItemTypeDefinition, type TextFit, type TextSlot } from '../registry'
import { plainText, richText, type RichText } from '../text'
import { familyOf, fontSizeOf, linesHeight } from '../textLayout'
import { drawText, fillWith, inkOn, textLayout } from './drawText'

export interface JourneyStage {
  id: string
  name: string
}

export type LaneKind = 'text' | 'emotion'
export const LANE_KINDS: LaneKind[] = ['text', 'emotion']

export interface JourneyLane {
  id: string
  name: string
  kind: LaneKind
  color?: string
}

export const MAX_STAGES = 20
export const MAX_LANES = 12
export const MAX_CELL = 500

const TITLE_HEIGHT = 40
const HEAD_HEIGHT = 36
const LABEL_WIDTH = 140
const PADDING = 8
const MIN_LANE = 56
const EMOTION_LANE = 150
const DOT = 7
const MIN_SCREEN_SIZE = 4

const list = <T,>(value: unknown): T[] => (Array.isArray(value) ? (value as T[]) : [])
export const stagesOf = (item: BoardItem): JourneyStage[] => list<JourneyStage>(item.data.stages)
export const lanesOf = (item: BoardItem): JourneyLane[] => list<JourneyLane>(item.data.lanes)
const cellsOf = (item: BoardItem): Record<string, Record<string, string>> =>
  item.data.cells && typeof item.data.cells === 'object' ? (item.data.cells as Record<string, Record<string, string>>) : {}
export const cellOf = (item: BoardItem, lane: string, stage: string): string => {
  const value = cellsOf(item)[lane]?.[stage]
  return typeof value === 'string' ? value : ''
}
export const scoreOf = (item: BoardItem, stage: string): number => {
  const value = (item.data.scores as Record<string, unknown> | undefined)?.[stage]
  return typeof value === 'number' ? Math.max(-2, Math.min(2, value)) : 0
}
const titleOf = (item: BoardItem): string => (typeof item.data.title === 'string' ? item.data.title : '')

// The canvas lays text out by its array: one array per string keeps the layout cache warm.
// ponytail: grows with every distinct cell text seen; cleared past 2,000.
const texts = new Map<string, RichText>()
export function asRich(text: string): RichText {
  let rich = texts.get(text)
  if (!rich) {
    if (texts.size > 2000) texts.clear()
    texts.set(text, (rich = richText(text)))
  }
  return rich
}

const withText = (item: BoardItem, text: string): BoardItem => ({ ...item, data: { ...item.data, text: asRich(text), style: { ...item.data.style, align: 'left' } } })

/** The stage columns' left edges and width, right of the lane names. */
function columns(item: BoardItem): { x: (i: number) => number; w: number } {
  const n = Math.max(1, stagesOf(item).length)
  const w = Math.max(1, (item.w - LABEL_WIDTH) / n)
  return { x: (i) => LABEL_WIDTH + i * w, w }
}

const cellBox = (x: number, y: number, w: number, h: number): Rect => ({ x: x + PADDING, y: y + PADDING, w: Math.max(1, w - PADDING * 2), h: Math.max(1, h - PADDING * 2) })

/** Each lane's top and height: a text lane as tall as its tallest cell, an emotion lane fixed. */
export function laneRows(item: BoardItem, fit: TextFit): { lane: JourneyLane; y: number; h: number }[] {
  const { w } = columns(item)
  const rows: { lane: JourneyLane; y: number; h: number }[] = []
  let y = TITLE_HEIGHT + HEAD_HEIGHT
  for (const lane of lanesOf(item)) {
    let h = lane.kind === 'emotion' ? EMOTION_LANE : MIN_LANE
    if (lane.kind === 'text') {
      for (const stage of stagesOf(item)) {
        const text = cellOf(item, lane.id, stage.id)
        if (!text) continue
        const { lines, size } = textLayout(withText(item, text), cellBox(0, 0, w, Infinity), fit.layout, fit.measure, fit.family)
        h = Math.max(h, Math.ceil(linesHeight(lines, size) + PADDING * 2))
      }
    }
    rows.push({ lane, y, h })
    y += h
  }
  return rows
}

/** Where a stage's emotion point sits in an emotion lane's row. */
function emotionPoint(item: BoardItem, i: number, score: number, row: { y: number; h: number }): Point {
  const { x, w } = columns(item)
  const half = row.h / 2 - DOT * 2
  return { x: x(i) + w / 2, y: row.y + row.h / 2 - (score / 2) * half }
}

const fitOf = (env: { layout: TextFit['layout']; measure: TextFit['measure']; host: { fontFamily: string } }): TextFit => ({ layout: env.layout, measure: env.measure, family: env.host.fontFamily })

/** Draws one line of text cut to `w` with an ellipsis. */
export function label(ctx: CanvasRenderingContext2D, measure: TextFit['measure'], text: string, x: number, y: number, w: number, font: string) {
  ctx.font = font
  let shown = text
  if (measure(shown, font) > w) {
    while (shown && measure(`${shown}…`, font) > w) shown = shown.slice(0, -1)
    shown = shown ? `${shown}…` : ''
  }
  ctx.fillText(shown, x, y)
}

// ── Edits (the side panel) ───────────────────────────────────────────────────────────────────────────────────

export const withStages = (item: BoardItem, stages: JourneyStage[]): ItemData => {
  const ids = new Set(stages.map((s) => s.id))
  const cells = Object.fromEntries(Object.entries(cellsOf(item)).map(([lane, row]) => [lane, Object.fromEntries(Object.entries(row).filter(([s]) => ids.has(s)))]))
  const scores = Object.fromEntries(Object.entries((item.data.scores as Record<string, number>) ?? {}).filter(([s]) => ids.has(s)))
  return { ...item.data, stages, cells, scores }
}

export const withLanes = (item: BoardItem, lanes: JourneyLane[]): ItemData => {
  const texts = new Set(lanes.filter((l) => l.kind === 'text').map((l) => l.id))
  return { ...item.data, lanes, cells: Object.fromEntries(Object.entries(cellsOf(item)).filter(([lane]) => texts.has(lane))) }
}

export const newStage = (name: string): JourneyStage => ({ id: newId(), name })
export const newLane = (name: string, kind: LaneKind = 'text'): JourneyLane => ({ id: newId(), name, kind })

function withCell(item: BoardItem, lane: string, stage: string, text: string): ItemData {
  const cells = { ...cellsOf(item) }
  const row = { ...(cells[lane] ?? {}) }
  if (text) row[stage] = text.slice(0, MAX_CELL)
  else delete row[stage]
  cells[lane] = row
  return { ...item.data, cells }
}

const sample = (): ItemData => {
  const stages = ['Discover', 'Sign up', 'First use', 'Get help', 'Renew'].map(newStage)
  const [actions, thoughts, emotion, pains, ideas] = [
    { ...newLane('Actions'), color: 'blue' },
    { ...newLane('Thoughts'), color: 'yellow' },
    { ...newLane('Emotion', 'emotion'), color: 'purple' },
    { ...newLane('Pain points'), color: 'red' },
    { ...newLane('Opportunities'), color: 'green' },
  ]
  const at = (texts: string[]) => Object.fromEntries(texts.map((t, i) => [stages[i].id, t]).filter(([, t]) => t))
  return {
    title: 'Customer journey',
    stages,
    lanes: [actions, thoughts, emotion, pains, ideas],
    cells: {
      [actions.id]: at(['Reads a review', 'Creates an account', 'Imports data', 'Opens a ticket', 'Gets the renewal email']),
      [thoughts.id]: at(['Will this fit my team?', 'Too many fields', 'That was quick', 'Why so slow?', 'Worth it']),
      [pains.id]: at(['', 'Long form', '', 'Slow answers', '']),
      [ideas.id]: at(['', 'Sign in with Google', 'Sample data', 'Chat support', 'Yearly discount']),
    },
    scores: Object.fromEntries([1, -1, 2, -2, 1].map((s, i) => [stages[i].id, s])),
    style: { fill: 'white', fontSize: 's' },
  }
}

/**
 * A customer journey map: stages across, lanes down. A text lane holds a note per stage (edited on the board), an
 * emotion lane a score from −2 to 2 per stage drawn as a curve; with the map selected its points are dragged up and down.
 * Names are edited on the board too; the side panel adds, removes and orders stages and lanes.
 */
export const journeyType: ItemTypeDefinition = {
  type: 'journey',
  defaultSize: { w: 1100, h: 600 },
  styles: ['fill', 'fontSize', 'font', 'details'],
  create: sample,
  plainText: true,
  fixedRotation: true,
  autoHeight: true,
  fitHeight: (item, fit) => {
    const rows = laneRows(item, fit)
    return rows.length ? rows[rows.length - 1].y + rows[rows.length - 1].h : TITLE_HEIGHT + HEAD_HEIGHT + MIN_LANE
  },
  draw(item, env) {
    const { ctx, host } = env
    const fill = String(item.data.style?.fill ?? 'white')
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    const ink = inkOn(host.color, fill)
    const size = fontSizeOf(item.data.style)
    const family = familyOf(item.data.style, host.fontFamily)
    const fit = fitOf(env)
    const stages = stagesOf(item)
    const { x, w } = columns(item)
    const rows = laneRows(item, fit)
    const readable = size * env.zoom >= MIN_SCREEN_SIZE

    // Lane tints, then the lines.
    for (const { lane, y, h } of rows) {
      if (!lane.color) continue
      ctx.globalAlpha = 0.14
      ctx.fillStyle = host.color(lane.color)
      ctx.fillRect(0, y, item.w, h)
      ctx.globalAlpha = 1
    }
    ctx.fillStyle = 'rgba(127, 127, 127, 0.16)'
    ctx.fillRect(LABEL_WIDTH, TITLE_HEIGHT, item.w - LABEL_WIDTH, HEAD_HEIGHT)
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = 1 / env.zoom
    ctx.beginPath()
    ctx.moveTo(0, TITLE_HEIGHT)
    ctx.lineTo(item.w, TITLE_HEIGHT)
    for (const { y } of rows) {
      ctx.moveTo(0, y)
      ctx.lineTo(item.w, y)
    }
    for (let i = 0; i <= stages.length; i++) {
      ctx.moveTo(x(i), TITLE_HEIGHT)
      ctx.lineTo(x(i), item.h)
    }
    ctx.rect(0, 0, item.w, item.h)
    ctx.stroke()

    if (readable) {
      ctx.fillStyle = ink
      ctx.textAlign = 'left'
      ctx.textBaseline = 'middle'
      label(ctx, env.measure, titleOf(item), PADDING + 4, TITLE_HEIGHT / 2, item.w - PADDING * 2, `600 16px ${family}`)
      stages.forEach((stage, i) => label(ctx, env.measure, stage.name, x(i) + PADDING, TITLE_HEIGHT + HEAD_HEIGHT / 2, w - PADDING * 2, `600 ${size}px ${family}`))
      for (const { lane, y } of rows) label(ctx, env.measure, lane.name, PADDING, y + PADDING + size * 0.65, LABEL_WIDTH - PADDING * 2, `600 ${size}px ${family}`)
    }

    for (const row of rows) {
      if (row.lane.kind === 'text') {
        stages.forEach((stage, i) => {
          const text = cellOf(item, row.lane.id, stage.id)
          if (text) drawText(withText(item, text), cellBox(x(i), row.y, w, row.h), fill, env, true)
        })
        continue
      }
      // The emotion curve: a line through the stages' points, the neutral line behind it.
      ctx.strokeStyle = host.color('gray')
      ctx.setLineDash([4 / env.zoom, 4 / env.zoom])
      ctx.beginPath()
      ctx.moveTo(LABEL_WIDTH, row.y + row.h / 2)
      ctx.lineTo(item.w, row.y + row.h / 2)
      ctx.stroke()
      ctx.setLineDash([])
      const points = stages.map((stage, i) => emotionPoint(item, i, scoreOf(item, stage.id), row))
      ctx.strokeStyle = host.color(row.lane.color ?? 'purple')
      ctx.lineWidth = 2.5
      ctx.beginPath()
      points.forEach((p, i) => (i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y)))
      ctx.stroke()
      stages.forEach((stage, i) => {
        const score = scoreOf(item, stage.id)
        ctx.fillStyle = host.color(score > 0 ? 'green' : score < 0 ? 'red' : 'gray')
        ctx.beginPath()
        ctx.arc(points[i].x, points[i].y, DOT, 0, Math.PI * 2)
        ctx.fill()
      })
    }
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  slots(item, fit) {
    const { x, w } = columns(item)
    const slots: TextSlot[] = []
    for (const row of laneRows(item, fit)) {
      if (row.lane.kind !== 'text') continue
      stagesOf(item).forEach((stage, i) => slots.push({ key: `${row.lane.id}:${stage.id}`, box: cellBox(x(i), row.y, w, row.h) }))
    }
    return slots
  },
  slotText(item, key) {
    const [lane, stage] = key.split(':')
    const text = cellOf(item, lane, stage)
    return text ? richText(text) : []
  },
  withSlotText(item, key, text) {
    const [lane, stage] = key.split(':')
    return withCell(item, lane, stage, plainText(text).trim())
  },
  titles(item) {
    const { x, w } = columns(item)
    // ponytail: lane names are found without the text layout, so a tall lane's name box is its first line only.
    let y = TITLE_HEIGHT + HEAD_HEIGHT
    const lanes = lanesOf(item).map((lane) => {
      const box = { x: 0, y, w: LABEL_WIDTH, h: MIN_LANE / 2 }
      y += lane.kind === 'emotion' ? EMOTION_LANE : MIN_LANE
      return { key: `lane:${lane.id}`, box }
    })
    return [
      { key: 'title', box: { x: 0, y: 0, w: item.w, h: TITLE_HEIGHT } },
      ...stagesOf(item).map((stage, i) => ({ key: `stage:${stage.id}`, box: { x: x(i), y: TITLE_HEIGHT, w, h: HEAD_HEIGHT } })),
      ...lanes,
    ]
  },
  titleText(item, key) {
    if (key === 'title') return titleOf(item)
    const [kind, id] = key.split(':')
    return (kind === 'stage' ? stagesOf(item) : lanesOf(item)).find((s) => s.id === id)?.name ?? ''
  },
  withTitle(item, key, title) {
    const name = title.replace(/\n/g, ' ').slice(0, 100)
    if (key === 'title') return { ...item.data, title: title.replace(/\n/g, ' ').slice(0, 200) }
    const [kind, id] = key.split(':')
    if (kind === 'stage') return { ...item.data, stages: stagesOf(item).map((s) => (s.id === id ? { ...s, name } : s)) }
    return { ...item.data, lanes: lanesOf(item).map((l) => (l.id === id ? { ...l, name } : l)) }
  },
  divider: {
    selectedOnly: true,
    // The emotion points: index = lane row × stages + stage.
    at(item, p, tolerance, fit) {
      const stages = stagesOf(item)
      const rows = laneRows(item, fit)
      for (let r = 0; r < rows.length; r++) {
        if (rows[r].lane.kind !== 'emotion') continue
        for (let i = 0; i < stages.length; i++) {
          const q = emotionPoint(item, i, scoreOf(item, stages[i].id), rows[r])
          if (Math.hypot(p.x - q.x, p.y - q.y) <= DOT + tolerance) return r * stages.length + i
        }
      }
      return null
    },
    cursor: () => 'ns-resize',
    move(item, index, p, _start, fit) {
      const stages = stagesOf(item)
      const row = laneRows(item, fit)[Math.floor(index / stages.length)]
      const stage = stages[index % stages.length]
      if (!row || !stage) return item.data
      const half = row.h / 2 - DOT * 2
      const score = Math.max(-2, Math.min(2, Math.round((((row.y + row.h / 2 - p.y) / half) * 2))))
      return { ...item.data, scores: { ...((item.data.scores as Record<string, number>) ?? {}), [stage.id]: score } }
    },
  },
}

export const registerJourney = (): void => registerItemType(journeyType)
