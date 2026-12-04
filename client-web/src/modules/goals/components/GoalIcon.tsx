import type { GoalDto } from '../models'
import { GOAL_ICONS, KIND_ICONS } from '../lib/icons'

/** The goal's icon, or one for its kind when it has none. */
export function GoalIcon({ goal, color, size = 32 }: { goal: Pick<GoalDto, 'icon' | 'kind'>; color: string; size?: number }) {
  return (
    <span
      aria-hidden
      className="grid shrink-0 place-items-center rounded-lg"
      // The user's color as a faint fill under the icon in full color, readable in both themes.
      style={{ width: size, height: size, background: `${color.slice(0, 7)}29`, color, fontSize: size * 0.5 }}
    >
      {(goal.icon && GOAL_ICONS[goal.icon]) || KIND_ICONS[goal.kind]}
    </span>
  )
}
