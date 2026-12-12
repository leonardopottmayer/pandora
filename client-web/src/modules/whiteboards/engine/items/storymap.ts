import type { Point, Rect } from '../geometry'
import { newId, type BoardItem, type ItemData } from '../model'
import { registerItemType, type ItemTypeDefinition, type TextFit, type TextSlot } from '../registry'
import { plainText, richText } from '../text'
import { familyOf, fontSizeOf, linesHeight } from '../textLayout'
import { drawText, fillWith, inkOn, textLayout } from './drawText'
import { asRich, label } from './journey'

export interface MapActivity {
  id: string
  name: string
  color?: string
}
export interface MapStep {
  id: string
  activity: string
  name: string
}
export interface MapRelease {
  id: string
  name: string
}
export interface MapStory {
  id: string
  step: string
  release: string
  text: string
}

export const MAX_ACTIVITIES = 30
export const MAX_STEPS = 100
export const MAX_RELEASES = 10
export const MAX_STORIES = 500
export const MAX_TEXT = 300

const TITLE_HEIGHT = 40
const ACTIVITY_HEIGHT = 52
const STEP_HEIGHT = 48
const LABEL_WIDTH = 120
const GAP = 8
const PAD = 8
const MIN_CARD = 40
const ADD_HEIGHT = 22
const MIN_SCREEN_SIZE = 4

const list = <T,>(value: unknown): T[] => (Array.isArray(value) ? (value as T[]) : [])
export const activitiesOf = (item: BoardItem): MapActivity[] => list<MapActivity>(item.data.activities)
export const stepsOf = (item: BoardItem): MapStep[] => list<MapStep>(item.data.steps)
export const releasesOf = (item: BoardItem): MapRelease[] => list<MapRelease>(item.data.releases)
export const storiesOf = (item: BoardItem): MapStory[] => list<MapStory>(item.data.stories)
const titleOf = (item: BoardItem): string => (typeof item.data.title === 'string' ? item.data.title : '')

/** A column: one step under its activity (an activity without steps keeps an empty column). */
interface Column {
  activity: MapActivity
  step: MapStep | null
}

function columnsOf(item: BoardItem): Column[] {
  const steps = stepsOf(item)
  return activitiesOf(item).flatMap((activity): Column[] => {
    const own = steps.filter((s) => s.activity === activity.id)
    return own.length ? own.map((step) => ({ activity, step })) : [{ activity, step: null }]
  })
}

const withText = (item: BoardItem, text: string): BoardItem => ({ ...item, data: { ...item.data, text: asRich(text), style: { ...item.data.style, align: 'left' } } })

interface Card {
  story: MapStory
  index: number
  box: Rect
}

/** Where everything sits: the column width, each release band's top and height, every story card's box. */
export function mapLayout(item: BoardItem, fit: TextFit) {
  const columns = columnsOf(item)
  const w = Math.max(1, (item.w - LABEL_WIDTH) / Math.max(1, columns.length))
  const x = (c: number) => LABEL_WIDTH + c * w
  const cardW = Math.max(1, w - GAP * 2)
  const stories = storiesOf(item)
  const bands: { release: MapRelease; y: number; h: number }[] = []
  const cards: Card[] = []
  let y = TITLE_HEIGHT + ACTIVITY_HEIGHT + STEP_HEIGHT
  for (const release of releasesOf(item)) {
    let tallest = 0
    columns.forEach((column, c) => {
      let top = y + GAP
      stories.forEach((story, index) => {
        if (!column.step || story.step !== column.step.id || story.release !== release.id) return
        const { lines, size } = textLayout(withText(item, story.text || ' '), { x: 0, y: 0, w: Math.max(1, cardW - PAD * 2), h: Infinity }, fit.layout, fit.measure, fit.family)
        const h = Math.max(MIN_CARD, Math.ceil(linesHeight(lines, size) + PAD * 2))
        cards.push({ story, index, box: { x: x(c) + GAP, y: top, w: cardW, h } })
        top += h + GAP
      })
      tallest = Math.max(tallest, top - y)
    })
    const h = tallest + ADD_HEIGHT + GAP
    bands.push({ release, y, h })
    y += h
  }
  return { columns, w, x, bands, cards, bottom: y }
}

/** The "+" under a cell's cards: a click there adds a story. */
function addBox(layout: ReturnType<typeof mapLayout>, c: number, band: { y: number; h: number }): Rect {
  return { x: layout.x(c) + GAP, y: band.y + band.h - ADD_HEIGHT - GAP / 2, w: layout.w - GAP * 2, h: ADD_HEIGHT }
}

const inside = (r: Rect, p: Point) => p.x >= r.x && p.y >= r.y && p.x <= r.x + r.w && p.y <= r.y + r.h

// ── Edits ───────────────────────────────────────────────────────────────────────────────────────────────────────

/** Moves a story to the cell under `p` (by its column and release band), before the first card lower than `p`. */
export function moveStory(item: BoardItem, index: number, p: Point, fit: TextFit): ItemData {
  const layout = mapLayout(item, fit)
  const stories = storiesOf(item)
  const story = stories[index]
  const c = Math.max(0, Math.min(layout.columns.length - 1, Math.floor((p.x - LABEL_WIDTH) / layout.w)))
  const step = layout.columns[c]?.step
  const band = layout.bands.find((b) => p.y < b.y + b.h) ?? layout.bands[layout.bands.length - 1]
  if (!story || !step || !band) return item.data
  const moved = { ...story, step: step.id, release: band.release.id }
  const rest = stories.filter((_, i) => i !== index)
  const before = layout.cards.find((card) => card.index !== index && card.story.step === step.id && card.story.release === band.release.id && card.box.y + card.box.h / 2 > p.y)
  const at = before ? rest.indexOf(before.story) : rest.length
  return { ...item.data, stories: [...rest.slice(0, at), moved, ...rest.slice(at)] }
}

/** Takes out activities, steps or releases with what hangs from them. */
export function withParts(item: BoardItem, parts: { activities?: MapActivity[]; steps?: MapStep[]; releases?: MapRelease[] }): ItemData {
  const activities = parts.activities ?? activitiesOf(item)
  const ids = new Set(activities.map((a) => a.id))
  const steps = (parts.steps ?? stepsOf(item)).filter((s) => ids.has(s.activity))
  const releases = parts.releases ?? releasesOf(item)
  const stepIds = new Set(steps.map((s) => s.id))
  const releaseIds = new Set(releases.map((r) => r.id))
  return { ...item.data, activities, steps, releases, stories: storiesOf(item).filter((s) => stepIds.has(s.step) && releaseIds.has(s.release)) }
}

const sample = (): ItemData => {
  const activities: MapActivity[] = [
    { id: newId(), name: 'Find a product', color: 'blue' },
    { id: newId(), name: 'Buy it', color: 'green' },
    { id: newId(), name: 'Get it', color: 'orange' },
  ]
  const step = (a: number, name: string): MapStep => ({ id: newId(), activity: activities[a].id, name })
  const steps = [step(0, 'Search'), step(0, 'Compare'), step(1, 'Add to cart'), step(1, 'Pay'), step(2, 'Track'), step(2, 'Return')]
  const releases: MapRelease[] = [{ id: newId(), name: 'MVP' }, { id: newId(), name: 'Release 2' }]
  const story = (s: number, r: number, text: string): MapStory => ({ id: newId(), step: steps[s].id, release: releases[r].id, text })
  return {
    title: 'User story map',
    activities,
    steps,
    releases,
    stories: [
      story(0, 0, 'Search by name'), story(1, 0, 'See price and photos'), story(2, 0, 'Add one item'), story(3, 0, 'Pay by card'),
      story(4, 0, 'Email with status'), story(0, 1, 'Filters'), story(1, 1, 'Side by side'), story(3, 1, 'Pay by Pix'),
      story(4, 1, 'Live map'), story(5, 1, 'Start a return'),
    ],
    style: { fill: 'white', fontSize: 's' },
  }
}

/**
 * A user story map: activities across the top, their steps under them, release bands down, story cards in each step ×
 * release cell. Names and stories are edited on the board; a "+" in a cell adds a story; with the map selected, cards
 * are dragged between cells. The side panel adds, orders and removes activities, steps and releases.
 */
export const storyMapType: ItemTypeDefinition = {
  type: 'storymap',
  defaultSize: { w: 1200, h: 600 },
  styles: ['fill', 'fontSize', 'font', 'details'],
  create: sample,
  plainText: true,
  fixedRotation: true,
  autoHeight: true,
  fitHeight: (item, fit) => Math.ceil(mapLayout(item, fit).bottom),
  draw(item, env) {
    const { ctx, host } = env
    const fill = String(item.data.style?.fill ?? 'white')
    fillWith(item, env, fill, { x: 0, y: 0, w: item.w, h: item.h })
    const ink = inkOn(host.color, fill)
    const size = fontSizeOf(item.data.style)
    const family = familyOf(item.data.style, host.fontFamily)
    const layout = mapLayout(item, { layout: env.layout, measure: env.measure, family: host.fontFamily })
    const { columns, w, x, bands, cards } = layout
    const readable = size * env.zoom >= MIN_SCREEN_SIZE

    // Activity cards span their steps; step cards one column each.
    let c = 0
    for (const activity of activitiesOf(item)) {
      const span = columns.filter((col) => col.activity.id === activity.id).length
      if (!span) continue
      const box = { x: x(c) + GAP / 2, y: TITLE_HEIGHT + GAP / 2, w: w * span - GAP, h: ACTIVITY_HEIGHT - GAP }
      fillWith(item, env, activity.color ?? 'blue', box)
      if (readable) {
        ctx.fillStyle = inkOn(host.color, activity.color ?? 'blue')
        ctx.textAlign = 'left'
        ctx.textBaseline = 'middle'
        label(ctx, env.measure, activity.name, box.x + PAD, box.y + box.h / 2, box.w - PAD * 2, `600 ${size}px ${family}`)
      }
      c += span
    }
    columns.forEach((column, i) => {
      if (!column.step) return
      const box = { x: x(i) + GAP / 2, y: TITLE_HEIGHT + ACTIVITY_HEIGHT + GAP / 2, w: w - GAP, h: STEP_HEIGHT - GAP }
      ctx.fillStyle = 'rgba(127, 127, 127, 0.16)'
      ctx.fillRect(box.x, box.y, box.w, box.h)
      if (readable) {
        ctx.fillStyle = ink
        label(ctx, env.measure, column.step.name, box.x + PAD, box.y + box.h / 2, box.w - PAD * 2, `${size}px ${family}`)
      }
    })

    // Release bands: a line above each, its name on the left, a "+" in every cell.
    ctx.strokeStyle = host.color('gray')
    ctx.lineWidth = 1 / env.zoom
    for (const band of bands) {
      ctx.setLineDash([6 / env.zoom, 4 / env.zoom])
      ctx.beginPath()
      ctx.moveTo(0, band.y)
      ctx.lineTo(item.w, band.y)
      ctx.stroke()
      ctx.setLineDash([])
      if (!readable) continue
      ctx.fillStyle = ink
      ctx.textAlign = 'left'
      ctx.textBaseline = 'middle'
      label(ctx, env.measure, band.release.name, PAD, band.y + PAD + size * 0.65, LABEL_WIDTH - PAD * 2, `600 ${size}px ${family}`)
      ctx.fillStyle = host.color('muted')
      ctx.textAlign = 'center'
      ctx.font = `${size}px ${family}`
      columns.forEach((column, i) => {
        if (!column.step) return
        const add = addBox(layout, i, band)
        ctx.fillText('+', add.x + add.w / 2, add.y + add.h / 2)
      })
    }
    ctx.strokeRect(0, 0, item.w, item.h)

    if (readable) {
      ctx.fillStyle = ink
      ctx.textAlign = 'left'
      label(ctx, env.measure, titleOf(item), PAD + 4, TITLE_HEIGHT / 2, item.w - PAD * 2, `600 16px ${family}`)
    }
    for (const card of cards) {
      fillWith(item, env, 'yellow', card.box)
      if (card.story.text) drawText(withText(item, card.story.text), { x: card.box.x + PAD, y: card.box.y + PAD, w: card.box.w - PAD * 2, h: card.box.h - PAD * 2 }, 'yellow', env, true)
    }
  },
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  slots: (item, fit) =>
    mapLayout(item, fit).cards.map((card): TextSlot => ({ key: card.story.id, box: { x: card.box.x + PAD, y: card.box.y + PAD, w: card.box.w - PAD * 2, h: card.box.h - PAD * 2 } })),
  slotText(item, key) {
    const text = storiesOf(item).find((s) => s.id === key)?.text
    return text ? richText(text) : []
  },
  withSlotText: (item, key, text) => ({ ...item.data, stories: storiesOf(item).map((s) => (s.id === key ? { ...s, text: plainText(text).trim().slice(0, MAX_TEXT) } : s)) }),
  titles(item) {
    const columns = columnsOf(item)
    const w = Math.max(1, (item.w - LABEL_WIDTH) / Math.max(1, columns.length))
    const out: TextSlot[] = [{ key: 'title', box: { x: 0, y: 0, w: item.w, h: TITLE_HEIGHT } }]
    let c = 0
    for (const activity of activitiesOf(item)) {
      const span = columns.filter((col) => col.activity.id === activity.id).length
      out.push({ key: `activity:${activity.id}`, box: { x: LABEL_WIDTH + c * w, y: TITLE_HEIGHT, w: w * span, h: ACTIVITY_HEIGHT } })
      c += span
    }
    columns.forEach((column, i) => column.step && out.push({ key: `step:${column.step.id}`, box: { x: LABEL_WIDTH + i * w, y: TITLE_HEIGHT + ACTIVITY_HEIGHT, w, h: STEP_HEIGHT } }))
    // ponytail: release names are placed without the cards' layout: a band's name box is found on the first band only
    // when the item was not laid out yet; the engine always lays out before a title edit, so this stays exact.
    return out
  },
  titleText(item, key) {
    if (key === 'title') return titleOf(item)
    const [kind, id] = key.split(':')
    const pool: { id: string; name: string }[] = kind === 'activity' ? activitiesOf(item) : kind === 'step' ? stepsOf(item) : releasesOf(item)
    return pool.find((p) => p.id === id)?.name ?? ''
  },
  withTitle(item, key, title) {
    const name = title.replace(/\n/g, ' ').slice(0, 100)
    if (key === 'title') return { ...item.data, title: title.replace(/\n/g, ' ').slice(0, 200) }
    const [kind, id] = key.split(':')
    const rename = <T extends { id: string; name: string }>(pool: T[]) => pool.map((p) => (p.id === id ? { ...p, name } : p))
    if (kind === 'activity') return { ...item.data, activities: rename(activitiesOf(item)) }
    if (kind === 'step') return { ...item.data, steps: rename(stepsOf(item)) }
    return { ...item.data, releases: rename(releasesOf(item)) }
  },
  click(item, local, fit) {
    const layout = mapLayout(item, fit)
    for (const band of layout.bands) {
      for (let c = 0; c < layout.columns.length; c++) {
        const step = layout.columns[c].step
        if (!step || !inside(addBox(layout, c, band), local)) continue
        if (storiesOf(item).length >= MAX_STORIES) return null
        return { ...item.data, stories: [...storiesOf(item), { id: newId(), step: step.id, release: band.release.id, text: 'New story' }] }
      }
    }
    return null
  },
  divider: {
    selectedOnly: true,
    at(item, p, _tolerance, fit) {
      const card = mapLayout(item, fit).cards.find((c) => inside(c.box, p))
      return card ? card.index : null
    },
    cursor: () => 'grab',
    move: (item, index, p, _start, fit) => moveStory(item, index, p, fit),
  },
}

export const registerStoryMap = (): void => registerItemType(storyMapType)
