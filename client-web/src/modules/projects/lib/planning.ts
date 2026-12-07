import type { IterationDto, SprintDto } from '../models'
import { flattenColumns } from './boards'

/**
 * The neighbours of a row dragged from `from` and dropped on the row at `to` (it takes that row's place), or null when
 * nothing moves. The backend ranks the row between them; an undefined side is an open end.
 */
export function dropNeighbours<T>(list: T[], from: number, to: number): { after?: T; before?: T } | null {
  if (from === to || from < 0 || to < 0 || to >= list.length) return null
  const rest = list.filter((_, i) => i !== from)
  // Dropped below its old place it lands after the target, above it before; without the row both are `rest[to]`'s gap.
  return { after: rest[to - 1], before: rest[to] }
}

/** The iteration tree depth-first, each with its depth: the order of the settings list and of selects. */
export function flattenIterations(tree: IterationDto[]) {
  return flattenColumns(tree)
}

export const sprintsOf = (tree: IterationDto[]) => flattenIterations(tree).map((f) => f.column).filter((i) => i.isSprint)

const byStart = (a: IterationDto, b: IterationDto) => (a.startDate ?? '').localeCompare(b.startDate ?? '')

/** The sprint `projects/:key/sprints` opens: the active one, else the next planned one, else none. */
export function defaultSprint(tree: IterationDto[]): IterationDto | undefined {
  const sprints = sprintsOf(tree).sort(byStart)
  return sprints.find((s) => s.state === 'active') ?? sprints.find((s) => s.state === 'planned')
}

/** Options for an iteration select: every iteration by its path; closed ones disabled unless it is the current value. */
export function iterationOptions(tree: IterationDto[], currentId: string | null | undefined) {
  return flattenIterations(tree).map(({ column: i }) => ({ value: i.id, label: i.path, disabled: i.state === 'closed' && i.id !== currentId }))
}

/** Where a closing sprint's unfinished items may go: the other sprints still open, the next one first. */
export function closeTargets(tree: IterationDto[], closing: IterationDto): IterationDto[] {
  return sprintsOf(tree)
    .filter((s) => s.id !== closing.id && s.state !== 'closed')
    .sort(byStart)
}

export interface CapacityBar {
  /** Null: the unassigned work. */
  userId: string | null
  capacity: number
  planned: number
  /** Planned against capacity, 0–100 for the bar. */
  percent: number
  over: boolean
}

/** Planned work against capacity per member (members with either), the unassigned work, and the sprint's total. */
export function capacityBars(sprint: SprintDto): { members: CapacityBar[]; total: CapacityBar } {
  const ids = [...new Set([...sprint.capacity.map((c) => c.userId), ...sprint.planned.map((p) => p.userId)])]
  const bar = (userId: string | null, capacity: number, planned: number): CapacityBar => ({
    userId,
    capacity,
    planned,
    percent: capacity > 0 ? Math.min(100, Math.round((planned / capacity) * 100)) : planned > 0 ? 100 : 0,
    over: planned > capacity,
  })
  return {
    members: ids.map((id) =>
      bar(
        id,
        sprint.capacity.find((c) => c.userId === id)?.capacityHours ?? 0,
        sprint.planned.find((p) => p.userId === id)?.remainingWork ?? 0,
      ),
    ),
    total: bar(null, sprint.totalCapacityHours, sprint.totalRemainingWork),
  }
}
