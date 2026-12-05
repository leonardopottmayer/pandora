import { useTranslation } from 'react-i18next'
import dayjs, { type Dayjs } from 'dayjs'
import { EVERY_DAY, type GoalDto } from '../models'

type GoalShapeInfo = Pick<GoalDto, 'kind' | 'rule' | 'period' | 'unit' | 'weekdays' | 'deadline'> & Partial<Pick<GoalDto, 'currency'>>

/** Values in the goal's terms (minutes as hours, days marked, a grade out of 5) and the goal as a sentence. */
export function useGoalFormat() {
  const { t, i18n } = useTranslation()
  const nf = new Intl.NumberFormat(i18n.language, { maximumFractionDigits: 2 })

  function amount(goal: Pick<GoalDto, 'kind' | 'unit'> & Partial<Pick<GoalDto, 'currency'>>, value: number): string {
    // G2: a goal with a source is money in its currency.
    if (goal.currency) return new Intl.NumberFormat(i18n.language, { style: 'currency', currency: goal.currency }).format(value)
    switch (goal.kind) {
      case 'duration': {
        const h = Math.floor(value / 60)
        const m = Math.round(value % 60)
        return h ? (m ? `${h}h ${m}min` : `${h}h`) : `${m}min`
      }
      case 'check':
        return t('goals.units.days', { count: value, value: nf.format(value) })
      case 'scale':
        return `${nf.format(value)}/5`
      default:
        return goal.unit ? `${nf.format(value)} ${goal.unit}` : nf.format(value)
    }
  }

  /** "At least 3 L a day, mon, tue, wed, thu, fri". */
  function sentence(goal: GoalShapeInfo, target: number | null, targetMax: number | null): string {
    const tgt = target === null ? '…' : amount(goal, target)
    let text: string
    if (goal.kind === 'check' && goal.period === 'day') text = t('goals.sentence.everyDay')
    else if (goal.rule === 'reach')
      text = t('goals.sentence.reach', { target: tgt, deadline: goal.deadline ? dayjs(goal.deadline).format('DD/MM/YYYY') : '…' })
    else
      text = t(`goals.sentence.${goal.rule}`, {
        target: tgt,
        max: targetMax === null ? '…' : amount(goal, targetMax),
        per: t(`goals.per.${goal.period}`),
      })
    if (goal.period === 'day' && goal.weekdays !== EVERY_DAY)
      text += `, ${[0, 1, 2, 3, 4, 5, 6].filter((i) => goal.weekdays & (1 << i)).map((i) => t(`goals.wd.${i}`)).join(', ')}`
    return text
  }

  /** "jan/27": a month on a deadline or a projection. */
  const monthYear = (d: Dayjs) =>
    new Intl.DateTimeFormat(i18n.language, { month: 'short', year: '2-digit' }).format(d.toDate()).replace(/\.|\sde\s/g, (m) => (m === '.' ? '' : '/'))

  return { amount, number: (v: number) => nf.format(v), sentence, monthYear }
}
