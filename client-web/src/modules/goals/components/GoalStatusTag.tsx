import { useTranslation } from 'react-i18next'
import { Tag } from 'antd'
import { toneOf, type GoalStatus, type ProjectionStatus, type Tone } from '../lib/goals'

const TAG_COLOR: Record<Tone, string> = { ok: 'success', info: 'processing', warn: 'warning', bad: 'error', neutral: 'default' }

/** GO-7 / GO-9 in the budgets' colors: green done, yellow at risk, red past it. */
export function GoalStatusTag({ status }: { status: GoalStatus | ProjectionStatus }) {
  const { t } = useTranslation()
  return (
    <Tag color={TAG_COLOR[toneOf(status)]} className="!m-0">
      {t(`goals.status.${status}`)}
    </Tag>
  )
}
