import type { BoardItem, ItemData } from '../model'
import { newId } from '../model'
import { registerItemType, type DrawEnv, type ItemTypeDefinition, type TextSlot } from '../registry'
import { familyOf, fontSizeOf } from '../textLayout'
import { fillWith, inkOn } from './drawText'

export type ParticipantKind = 'participant' | 'actor'
export type StepKind = 'sync' | 'async' | 'reply' | 'note'
export type FragmentKind = 'alt' | 'opt' | 'loop' | 'par'

export interface Participant {
  id: string
  name: string
  kind?: ParticipantKind
}
export interface Step {
  id: string
  kind: StepKind
  from: string
  to?: string
  text?: string
}
export interface Fragment {
  id: string
  kind: FragmentKind
  label?: string
  from: string
  to: string
  branches?: { step: string; label?: string }[]
}

export const STEP_KINDS: StepKind[] = ['sync', 'async', 'reply', 'note']
export const FRAGMENT_KINDS: FragmentKind[] = ['alt', 'opt', 'loop', 'par']
const MAX_PARTICIPANTS = 20
const MAX_STEPS = 200
const MIN_SCREEN_SIZE = 4
const BAR = 10

const list = <T,>(value: unknown): T[] => (Array.isArray(value) ? (value as T[]).filter((v) => v && typeof (v as { id?: unknown }).id === 'string') : [])
export const participantsOf = (item: BoardItem): Participant[] => list<Participant>(item.data.participants)
export const stepsOf = (item: BoardItem): Step[] => list<Step>(item.data.steps)
export const fragmentsOf = (item: BoardItem): Fragment[] => list<Fragment>(item.data.fragments)

const isSelf = (step: Step) => step.kind !== 'note' && step.from === step.to

/** Sizes, from the item's text size. */
function metrics(item: BoardItem) {
  const font = fontSizeOf(item.data.style)
  const text = Math.round(font * 0.78)
  return { text, head: Math.round(font * 2.6), row: Math.round(font * 2.3), fragHead: Math.round(font * 1.6), gap: Math.round(font * 0.9) }
}

export interface Placed {
  /** Each participant's lifeline x, by id. */
  x: Map<string, number>
  column: number
  /** Each step's line (its middle), by id; a self message's top. */
  y: Map<string, number>
  rowOf: Map<string, { top: number; h: number }>
  activations: { participant: string; top: number; bottom: number; depth: number }[]
  fragments: { fragment: Fragment; top: number; bottom: number; left: number; right: number; dividers: { y: number; label?: string }[] }[]
  height: number
}

/** Where everything goes: the columns across the width, then the steps down, room left for fragment headers. */
export function placeSequence(item: BoardItem): Placed {
  const m = metrics(item)
  const people = participantsOf(item)
  const steps = stepsOf(item)
  const fragments = fragmentsOf(item)
  const column = item.w / Math.max(1, people.length)
  const x = new Map(people.map((p, i) => [p.id, column * (i + 0.5)]))
  const index = new Map(steps.map((s, i) => [s.id, i]))
  const valid = fragments.filter((f) => index.has(f.from) && index.has(f.to) && index.get(f.from)! <= index.get(f.to)!)
  const span = (f: Fragment) => index.get(f.to)! - index.get(f.from)!

  const y = new Map<string, number>()
  const rowOf = new Map<string, { top: number; h: number }>()
  const tops = new Map<string, number>()
  const bottoms = new Map<string, number>()
  const dividers = new Map<string, { y: number; label?: string }[]>()
  let at = m.head + m.gap
  steps.forEach((step, i) => {
    // Outer fragments open first; each takes a header row.
    for (const f of valid.filter((f) => index.get(f.from) === i).sort((a, b) => span(b) - span(a))) {
      tops.set(f.id, at)
      at += m.fragHead
    }
    for (const f of valid) {
      for (const branch of f.branches ?? []) {
        if (branch.step !== step.id) continue
        dividers.set(f.id, [...(dividers.get(f.id) ?? []), { y: at, label: branch.label }])
        at += m.fragHead
      }
    }
    const h = isSelf(step) ? Math.round(m.row * 1.6) : m.row
    rowOf.set(step.id, { top: at, h })
    y.set(step.id, isSelf(step) ? at + m.row * 0.55 : at + h * 0.6)
    at += h
    // Inner fragments close first.
    for (const f of valid.filter((f) => index.get(f.to) === i).sort((a, b) => span(a) - span(b))) {
      at += 6
      bottoms.set(f.id, at)
    }
  })

  // Activation bars: a sync call opens one on its target, the next reply from it closes the latest.
  const activations: Placed['activations'] = []
  const open = new Map<string, { top: number; depth: number }[]>()
  const lastSeen = new Map<string, number>()
  for (const step of steps) {
    const at = y.get(step.id)!
    lastSeen.set(step.from, at)
    if (step.to) lastSeen.set(step.to, at)
    if (step.kind === 'note' || !step.to) continue
    if (isSelf(step)) {
      if (step.kind === 'sync') {
        const depth = open.get(step.from)?.length ?? 0
        activations.push({ participant: step.from, top: at + m.row * 0.45, bottom: at + m.row * 0.9, depth })
      }
      continue
    }
    if (step.kind === 'sync') {
      const stack = open.get(step.to) ?? []
      stack.push({ top: at, depth: stack.length })
      open.set(step.to, stack)
    } else if (step.kind === 'reply') {
      const bar = open.get(step.from)?.pop()
      if (bar) activations.push({ participant: step.from, top: bar.top, bottom: at, depth: bar.depth })
    }
  }
  for (const [participant, stack] of open)
    for (const bar of stack) activations.push({ participant, top: bar.top, bottom: Math.max(bar.top + m.row / 2, lastSeen.get(participant) ?? 0), depth: bar.depth })

  // A fragment spans the columns its steps touch, indented inside the fragments around it.
  const placedFragments: Placed['fragments'] = []
  for (const f of valid) {
    if (!tops.has(f.id) || !bottoms.has(f.id)) continue
    const from = index.get(f.from)!
    const to = index.get(f.to)!
    const inside = steps.slice(from, to + 1)
    const xs = inside.flatMap((s) => [x.get(s.from), s.to ? x.get(s.to) : undefined]).filter((v): v is number => v !== undefined)
    const selfRight = inside.some(isSelf) ? column * 0.35 : 0
    const depth = valid.filter((o) => o !== f && index.get(o.from)! <= from && index.get(o.to)! >= to && span(o) > span(f)).length
    const pad = Math.min(column * 0.42, 100) - depth * 8
    placedFragments.push({
      fragment: f,
      top: tops.get(f.id)!,
      bottom: bottoms.get(f.id)!,
      left: Math.max(2, Math.min(...xs) - pad),
      right: Math.min(item.w - 2, Math.max(...xs) + Math.max(pad, selfRight)),
      dividers: dividers.get(f.id) ?? [],
    })
  }
  return { x, column, y, rowOf, activations, fragments: placedFragments, height: Math.max(at + m.gap * 2, m.head * 2) }
}

/** Where a message meets a lifeline: the side of the outermost open bar there. */
function edge(placed: Placed, participant: string, at: number, toward: number): number {
  const center = placed.x.get(participant) ?? 0
  const bars = placed.activations.filter((a) => a.participant === participant && a.top <= at + 0.5 && a.bottom >= at - 0.5)
  if (!bars.length) return center
  const depth = Math.max(...bars.map((b) => b.depth))
  const left = center - BAR / 2 + depth * (BAR / 2)
  return toward > center ? left + BAR : left
}

function arrowHead(ctx: CanvasRenderingContext2D, x: number, y: number, dir: number, size: number, filled: boolean) {
  ctx.beginPath()
  ctx.moveTo(x - dir * size, y - size * 0.5)
  ctx.lineTo(x, y)
  ctx.lineTo(x - dir * size, y + size * 0.5)
  if (filled) {
    ctx.closePath()
    ctx.fill()
  } else ctx.stroke()
}

function drawActor(ctx: CanvasRenderingContext2D, cx: number, top: number, h: number) {
  const r = h * 0.13
  ctx.beginPath()
  ctx.arc(cx, top + r, r, 0, Math.PI * 2)
  ctx.moveTo(cx, top + r * 2)
  ctx.lineTo(cx, top + h * 0.55)
  ctx.moveTo(cx - h * 0.22, top + h * 0.36)
  ctx.lineTo(cx + h * 0.22, top + h * 0.36)
  ctx.moveTo(cx - h * 0.18, top + h * 0.8)
  ctx.lineTo(cx, top + h * 0.55)
  ctx.lineTo(cx + h * 0.18, top + h * 0.8)
  ctx.stroke()
}

function noteBox(item: BoardItem, placed: Placed, step: Step) {
  const row = placed.rowOf.get(step.id)!
  const a = placed.x.get(step.from) ?? 0
  const b = step.to ? (placed.x.get(step.to) ?? a) : a
  const half = Math.min(placed.column * 0.42, 90)
  const left = Math.max(2, Math.min(a, b) - half)
  const right = Math.min(item.w - 2, Math.max(a, b) + half)
  return { x: left, y: row.top + 4, w: right - left, h: row.h - 8 }
}

/** The box a step's text is edited in. */
function textBoxOf(item: BoardItem, placed: Placed, step: Step) {
  const row = placed.rowOf.get(step.id)!
  if (step.kind === 'note') return noteBox(item, placed, step)
  const a = placed.x.get(step.from) ?? 0
  if (isSelf(step)) return { x: a + 8, y: row.top, w: Math.max(80, placed.column * 0.9), h: placed.y.get(step.id)! - row.top }
  const b = placed.x.get(step.to ?? step.from) ?? a
  return { x: Math.min(a, b), y: row.top, w: Math.max(40, Math.abs(b - a)), h: placed.y.get(step.id)! - row.top }
}

function draw(item: BoardItem, env: DrawEnv) {
  const { ctx, host } = env
  const m = metrics(item)
  const placed = placeSequence(item)
  const family = familyOf(item.data.style, host.fontFamily)
  const fill = String(item.data.style?.fill ?? 'blue')
  // The board's own foreground, for lines and text on it.
  const ink = inkOn(host.color, 'canvas')
  const line = host.color('gray')
  const readable = !env.lod && m.text * env.zoom >= MIN_SCREEN_SIZE
  const people = participantsOf(item)
  const thin = 1 / Math.max(env.zoom, 0.5)
  ctx.save()
  ctx.lineWidth = Math.max(1, thin)
  ctx.textBaseline = 'middle'

  // Fragments behind everything else.
  for (const f of placed.fragments) {
    ctx.strokeStyle = line
    ctx.setLineDash([])
    ctx.strokeRect(f.left, f.top, f.right - f.left, f.bottom - f.top)
    const tabW = m.text * 3.2
    ctx.beginPath()
    ctx.moveTo(f.left, f.top + m.fragHead)
    ctx.lineTo(f.left + tabW - 6, f.top + m.fragHead)
    ctx.lineTo(f.left + tabW, f.top + m.fragHead - 6)
    ctx.lineTo(f.left + tabW, f.top)
    ctx.stroke()
    ctx.setLineDash([6, 4])
    for (const d of f.dividers) {
      ctx.beginPath()
      ctx.moveTo(f.left, d.y)
      ctx.lineTo(f.right, d.y)
      ctx.stroke()
    }
    ctx.setLineDash([])
  }

  // Heads and lifelines.
  const boxW = Math.min(placed.column - 16, 170)
  for (const p of people) {
    const cx = placed.x.get(p.id)!
    ctx.strokeStyle = line
    ctx.setLineDash([5, 4])
    ctx.beginPath()
    ctx.moveTo(cx, m.head)
    ctx.lineTo(cx, item.h)
    ctx.stroke()
    ctx.setLineDash([])
    if (p.kind === 'actor') {
      ctx.strokeStyle = ink
      drawActor(ctx, cx, 2, m.head - m.text - 6)
      if (readable) {
        ctx.fillStyle = ink
        ctx.textAlign = 'center'
        ctx.font = `600 ${m.text}px ${family}`
        ctx.fillText(p.name, cx, m.head - m.text / 2 - 1, placed.column - 8)
      }
      continue
    }
    fillWith(item, env, fill, { x: cx - boxW / 2, y: 0, w: boxW, h: m.head })
    ctx.strokeStyle = line
    ctx.strokeRect(cx - boxW / 2, 0, boxW, m.head)
    if (readable) {
      ctx.fillStyle = inkOn(host.color, fill)
      ctx.textAlign = 'center'
      ctx.font = `600 ${m.text}px ${family}`
      ctx.fillText(p.name, cx, m.head / 2, boxW - 10)
    }
  }

  // Activation bars over the lifelines.
  for (const a of placed.activations) {
    const left = placed.x.get(a.participant)! - BAR / 2 + a.depth * (BAR / 2)
    ctx.fillStyle = host.color('canvas')
    ctx.fillRect(left, a.top, BAR, a.bottom - a.top)
    ctx.strokeStyle = line
    ctx.strokeRect(left, a.top, BAR, a.bottom - a.top)
  }

  // Steps.
  const head = Math.max(7, m.text * 0.6)
  for (const step of stepsOf(item)) {
    if (!placed.y.has(step.id)) continue
    const at = placed.y.get(step.id)!
    ctx.strokeStyle = ink
    ctx.fillStyle = ink
    if (step.kind === 'note') {
      const box = noteBox(item, placed, step)
      fillWith(item, env, 'yellow', box)
      ctx.strokeStyle = line
      ctx.strokeRect(box.x, box.y, box.w, box.h)
      if (readable && step.text) {
        ctx.fillStyle = inkOn(host.color, 'yellow')
        ctx.textAlign = 'center'
        ctx.font = `400 ${m.text}px ${family}`
        ctx.fillText(step.text, box.x + box.w / 2, box.y + box.h / 2, box.w - 8)
      }
      continue
    }
    ctx.setLineDash(step.kind === 'reply' ? [6, 4] : [])
    if (isSelf(step)) {
      const start = edge(placed, step.from, at, Infinity)
      const back = at + m.row * 0.45
      const out = start + Math.max(30, placed.column * 0.18)
      ctx.beginPath()
      ctx.moveTo(start, at)
      ctx.lineTo(out, at)
      ctx.lineTo(out, back)
      ctx.lineTo(edge(placed, step.from, back, Infinity), back)
      ctx.stroke()
      ctx.setLineDash([])
      arrowHead(ctx, edge(placed, step.from, back, Infinity), back, -1, head, step.kind === 'sync')
      if (readable && step.text) {
        ctx.textAlign = 'left'
        ctx.font = `400 ${m.text}px ${family}`
        ctx.fillText(step.text, out + 6, at + m.row * 0.22, placed.column * 0.75)
      }
      continue
    }
    const target = placed.x.get(step.to!) ?? 0
    const source = placed.x.get(step.from) ?? 0
    const a = edge(placed, step.from, at, target)
    const b = edge(placed, step.to!, at, source)
    const dir = Math.sign(b - a) || 1
    ctx.beginPath()
    ctx.moveTo(a, at)
    ctx.lineTo(b, at)
    ctx.stroke()
    ctx.setLineDash([])
    arrowHead(ctx, b, at, dir, head, step.kind === 'sync')
    if (readable && step.text) {
      ctx.textAlign = 'center'
      ctx.font = `400 ${m.text}px ${family}`
      ctx.fillText(step.text, (a + b) / 2, at - m.text * 0.75, Math.abs(b - a) + placed.column * 0.4)
    }
  }
  // Fragment labels last, each on the board's color, so no line or bar crosses them.
  if (readable) {
    const label = (text: string, x: number, y: number, weight: number) => {
      ctx.font = `${weight} ${m.text}px ${family}`
      const w = env.measure(text, ctx.font)
      ctx.fillStyle = host.color('canvas')
      ctx.fillRect(x - 2, y - m.text * 0.6, w + 4, m.text * 1.2)
      ctx.fillStyle = ink
      ctx.fillText(text, x, y)
    }
    ctx.textAlign = 'left'
    for (const f of placed.fragments) {
      label(f.fragment.kind, f.left + 6, f.top + m.fragHead / 2, 700)
      if (f.fragment.label) label(`[${f.fragment.label}]`, f.left + m.text * 3.2 + 8, f.top + m.fragHead / 2, 400)
      for (const d of f.dividers) if (d.label) label(`[${d.label}]`, f.left + 8, d.y + m.fragHead / 2, 400)
    }
  }
  ctx.restore()
}

const participantKey = (id: string) => `p:${id}`
const stepKey = (id: string) => `s:${id}`

function freeName(people: Participant[]): string {
  const used = new Set(people.map((p) => p.name.toLowerCase()))
  for (let n = people.length + 1; ; n++) if (!used.has(`participant ${n}`)) return `Participant ${n}`
}

/** The diagram with one more participant at the end, and its id. */
export function addParticipant(item: BoardItem): { data: ItemData; id: string } | null {
  const people = participantsOf(item)
  if (people.length >= MAX_PARTICIPANTS) return null
  const p: Participant = { id: newId(), name: freeName(people), kind: 'participant' }
  return { data: { ...item.data, participants: [...people, p] }, id: p.id }
}

/**
 * The diagram with one more message after `afterId` (or at the end), and its id. It carries on from the message
 * before: from where that one arrived, to the next participant along.
 */
export function addMessage(item: BoardItem, afterId?: string): { data: ItemData; id: string } | null {
  const people = participantsOf(item)
  const steps = stepsOf(item)
  if (!people.length || steps.length >= MAX_STEPS) return null
  const at = afterId ? steps.findIndex((s) => s.id === afterId) + 1 || steps.length : steps.length
  const before = steps.slice(0, at).reverse().find((s) => s.kind !== 'note')
  const from = before?.to && people.some((p) => p.id === before.to) ? before.to : people[0].id
  const next = people[(people.findIndex((p) => p.id === from) + 1) % people.length].id
  const step: Step = { id: newId(), kind: 'sync', from, to: next, text: '' }
  return { data: { ...item.data, steps: [...steps.slice(0, at), step, ...steps.slice(at)] }, id: step.id }
}

/**
 * A UML sequence diagram the board lays out: participants across, lifelines down, the steps in order with their
 * activation bars, fragments around them. Names and texts are edited in place; Enter on the last step adds the next.
 */
export const sequenceType: ItemTypeDefinition = {
  type: 'sequence',
  defaultSize: { w: 440, h: 220 },
  create: () => {
    const user = newId()
    const system = newId()
    return {
      participants: [
        { id: user, name: 'User', kind: 'actor' },
        { id: system, name: 'System', kind: 'participant' },
      ],
      steps: [
        { id: newId(), kind: 'sync', from: user, to: system, text: 'request' },
        { id: newId(), kind: 'reply', from: system, to: user, text: 'response' },
      ],
      style: { fill: 'blue' },
    }
  },
  draw,
  hitTest: (item, p, tolerance) => p.x >= -tolerance && p.y >= -tolerance && p.x <= item.w + tolerance && p.y <= item.h + tolerance,
  textBox: () => null,
  titles(item) {
    const placed = placeSequence(item)
    const m = metrics(item)
    const slots: TextSlot[] = participantsOf(item).map((p) => ({
      key: participantKey(p.id),
      box: { x: placed.x.get(p.id)! - placed.column / 2, y: 0, w: placed.column, h: m.head },
    }))
    for (const step of stepsOf(item)) if (placed.rowOf.has(step.id)) slots.push({ key: stepKey(step.id), box: textBoxOf(item, placed, step) })
    return slots
  },
  titleText(item, key) {
    const id = key.slice(2)
    if (key.startsWith('p:')) return participantsOf(item).find((p) => p.id === id)?.name ?? ''
    return stepsOf(item).find((s) => s.id === id)?.text ?? ''
  },
  withTitle(item, key, title) {
    const text = title.replace(/\n/g, ' ').trim()
    const id = key.slice(2)
    if (key.startsWith('p:')) {
      if (!text) return item.data
      return { ...item.data, participants: participantsOf(item).map((p) => (p.id === id ? { ...p, name: text.slice(0, 100) } : p)) }
    }
    return { ...item.data, steps: stepsOf(item).map((s) => (s.id === id ? { ...s, text: text.slice(0, 200) } : s)) }
  },
  nextTitle(item, key, way) {
    const people = participantsOf(item)
    const steps = stepsOf(item)
    if (way === 'enter') {
      if (key.startsWith('p:')) {
        if (people[people.length - 1]?.id !== key.slice(2)) return null
        const added = addParticipant(item)
        return added && { data: added.data, key: participantKey(added.id) }
      }
      const added = addMessage(item, key.slice(2))
      return added && { data: added.data, key: stepKey(added.id) }
    }
    const order = [...people.map((p) => participantKey(p.id)), ...steps.map((s) => stepKey(s.id))]
    const next = order[order.indexOf(key) + (way === 'back' ? -1 : 1)]
    return next ? { key: next } : null
  },
  styles: ['fill', 'fontSize', 'font', 'addParticipant', 'addMessage', 'details'],
  fixedRotation: true,
  autoHeight: true,
  fitHeight: (item) => placeSequence(item).height,
  commands: {
    addParticipant: (item) => addParticipant(item)?.data ?? item.data,
    addMessage: (item) => addMessage(item)?.data ?? item.data,
  },
}

export const registerSequence = (): void => registerItemType(sequenceType)

/**
 * The diagram with these participants and steps, made whole again: steps that lost a participant go, and so do
 * fragments and branches that lost a step or now run backwards.
 */
export function withParts(item: BoardItem, participants: Participant[], steps: Step[], fragments: Fragment[] = fragmentsOf(item)): ItemData {
  const ids = new Set(participants.map((p) => p.id))
  const kept = steps.filter((s) => ids.has(s.from) && (s.to ? ids.has(s.to) : s.kind === 'note'))
  const index = new Map(kept.map((s, i) => [s.id, i]))
  const at = (id: string) => index.get(id) ?? -1
  const whole = fragments
    .filter((f) => at(f.from) >= 0 && at(f.to) >= at(f.from))
    .map((f) => {
      const branches = f.branches?.filter((b) => at(b.step) > at(f.from) && at(b.step) <= at(f.to))
      return { ...f, branches: branches?.length ? branches : undefined }
    })
  return { ...item.data, participants, steps: kept, fragments: whole.length ? whole : undefined }
}
