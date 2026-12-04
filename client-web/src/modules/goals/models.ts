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
  /** Oldest first (GO-4). */
  targets: GoalTargetDto[]
}

export interface GoalEntryDto {
  id: string
  goalId: string
  occurredOn: string
  occurredAt: string | null
  value: number
  note: string | null
  createdAt: string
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
}

export interface CreateGoalRequest extends GoalSettingsRequest {
  kind: GoalKind
  shape: GoalShape
  rule: GoalRule
  period: GoalPeriod | null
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
