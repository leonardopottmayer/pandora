// Mirrors of the Goals DTOs and requests (docs/modules/goals/en/product-plan.md).

export const GOAL_KINDS = ['quantity', 'duration', 'check', 'value', 'scale'] as const
export type GoalKind = (typeof GOAL_KINDS)[number]

export const GOAL_SHAPES = ['recurring', 'deadline'] as const
export type GoalShape = (typeof GOAL_SHAPES)[number]

export const GOAL_RULES = ['at-least', 'at-most', 'between', 'reach'] as const
export type GoalRule = (typeof GOAL_RULES)[number]

export const GOAL_PERIODS = ['day', 'week', 'month', 'quarter', 'year'] as const
export type GoalPeriod = (typeof GOAL_PERIODS)[number]

export const GOAL_DISPLAYS = ['ring', 'bar', 'number', 'streak'] as const
export type GoalDisplay = (typeof GOAL_DISPLAYS)[number]

/** Where a goal's number comes from (G2): the user's entries or a Finances figure. */
export const GOAL_SOURCES = ['manual', 'budget', 'contributions', 'balance'] as const
export type GoalSource = (typeof GOAL_SOURCES)[number]

/** GO-14: whether the source can be read now. */
export type GoalSourceStatus = 'ok' | 'unavailable' | 'missing'

/** Bit 0 = Monday … bit 6 = Sunday. */
export const EVERY_DAY = 127

export interface GoalTargetDto {
  startsOn: string
  target: number
  targetMax: number | null
}

export interface GoalDto {
  id: string
  name: string
  kind: GoalKind
  shape: GoalShape
  rule: GoalRule
  period: GoalPeriod | null
  unit: string | null
  color: string | null
  icon: string | null
  weekdays: number
  pace: boolean
  display: GoalDisplay
  startsOn: string
  deadline: string | null
  archivedAt: string | null
  /** Oldest first (GO-4); a budget goal's are the budget's, 0 where there is no budget (GO-11). */
  targets: GoalTargetDto[]
  source: GoalSource
  /** The budget's category or the account. */
  sourceRef: string | null
  currency: string | null
  sourceStatus: GoalSourceStatus
  /** GO-15: "HH:mm", in the user's time zone, sorted. */
  reminderTimes: string[]
  /** GO-18: the shortcuts of a quantity or duration goal. */
  quickValues: number[]
}

export interface GoalEntryDto {
  id: string
  goalId: string
  occurredOn: string
  occurredAt: string | null
  value: number
  note: string | null
  createdAt: string
  /** A day's Finances figure (G2): read-only, its id is throwaway. */
  computed?: boolean
}

interface GoalSettingsRequest {
  name: string
  unit: string | null
  color: string | null
  icon: string | null
  weekdays: number
  pace: boolean
  display: GoalDisplay
  deadline: string | null
  target: number
  targetMax: number | null
  reminderTimes: string[]
  quickValues: number[]
}

export interface CreateGoalRequest extends GoalSettingsRequest {
  kind: GoalKind
  shape: GoalShape
  rule: GoalRule
  period: GoalPeriod | null
  source: GoalSource
  sourceRef: string | null
  currency: string | null
}

/** What a goal can follow in Finances; a source the user cannot read comes empty. */
export interface GoalSourceOptions {
  budgets: { categoryId: string; name: string; currency: string; amount: number }[]
  accounts: { id: string; name: string; currency: string }[]
  currencies: string[]
}

export interface UpdateGoalRequest extends GoalSettingsRequest {
  /** The first day of the goal's current period: a changed target holds from it on (GO-4). */
  targetFrom: string
}

export interface AddEntryRequest {
  occurredOn: string
  occurredAt: string | null
  value: number | null
  note: string | null
}

/** The decimal and long fields of this module's responses, written as strings by the backend (`withNumbers`). */
export const NUMBER_FIELDS: ReadonlySet<string> = new Set([
  'amount', 'quickValues', 'target', 'targetMax', 'value',
])
