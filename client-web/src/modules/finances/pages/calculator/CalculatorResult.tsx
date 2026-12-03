import { Suspense, lazy } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Skeleton, Table, Typography, theme } from 'antd'
import type { Dayjs } from 'dayjs'
import { monthsOf, type Scenario, type Solution } from '../../lib/calculator'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import { StatTile } from '../../components/StatTile'
import { usePeriodLabels, yearly } from './labels'

const Plot = lazy(() => import('../../components/charts/Plot'))

const brl = (v: number) => formatMoney(v, 'BRL')

function solvedValue(s: Scenario, t: (k: string) => string, { pct, duration }: ReturnType<typeof usePeriodLabels>) {
  switch (s.solveFor) {
    case 'contribution':
      return brl(s.contribution)
    case 'initial':
      return brl(s.initial)
    case 'months':
      return duration(monthsOf(s))
    case 'rate':
      return `${pct(s.rate)} ${t(`finances.calculator.rateUnit.${s.rateKind === 'pre' ? s.ratePeriod : s.rateKind}`)}`
    default:
      return null
  }
}

export function CalculatorResult({ solution, start }: { solution: Solution; start: Dayjs }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const labels = usePeriodLabels(start)
  const { scenario, simulation, unreachable, equivalentTaxedRate } = solution
  const { final } = simulation

  if (unreachable) return <Alert type="warning" showIcon message={t('finances.calculator.unreachable')} />

  const solved = solvedValue(scenario, t, labels)
  const contributed = t('finances.calculator.contributed')
  const interest = t('finances.calculator.interest')
  const points = yearly(simulation.rows)
  const milestones = [
    simulation.interestBeatsContribution && t('finances.calculator.milestoneInterest', {
      when: labels.calendar(simulation.interestBeatsContribution), after: labels.duration(simulation.interestBeatsContribution),
    }),
    simulation.goalReached !== null && scenario.goal > 0 && t('finances.calculator.milestoneGoal', {
      when: labels.calendar(simulation.goalReached), after: labels.duration(simulation.goalReached),
    }),
    equivalentTaxedRate !== null && t('finances.calculator.equivalent', { rate: labels.pct(equivalentTaxedRate) }),
    scenario.withdrawal > 0 && (simulation.withdrawalMonths === null
      ? t('finances.calculator.withdrawalForever', { amount: brl(scenario.withdrawal) })
      : t('finances.calculator.withdrawalLasts', { amount: brl(scenario.withdrawal), duration: labels.duration(simulation.withdrawalMonths) })),
    final.net > 0 && t('finances.calculator.perpetual', { amount: brl(simulation.perpetualWithdrawal) }),
  ].filter(Boolean) as string[]

  return (
    <div className="flex min-w-0 flex-col gap-6">
      {solved && (
        <div className="rounded-xl px-4 py-3" style={{ border: `1px solid ${token.colorPrimaryBorder}`, background: token.colorPrimaryBg }}>
          <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">
            {t(`finances.calculator.solved.${scenario.solveFor}`)}
          </Typography.Text>
          <div className="text-3xl font-semibold tabular-nums">{solved}</div>
        </div>
      )}

      <div className="flex flex-wrap gap-3">
        <StatTile label={t('finances.calculator.net')} value={brl(final.net)} note={t('finances.calculator.netReal', { amount: brl(final.netReal) })} />
        <StatTile label={t('finances.calculator.gross')} value={brl(final.gross)} note={t('finances.calculator.taxNote', { amount: brl(final.tax) })} />
        <StatTile
          label={contributed}
          value={brl(final.contributed)}
          note={t('finances.calculator.interestNote', { amount: brl(final.gross - final.contributed) })}
        />
      </div>

      {milestones.length > 0 && (
        <ul className="m-0 flex flex-col gap-1 pl-5">
          {milestones.map((m) => <li key={m}>{m}</li>)}
        </ul>
      )}

      {points.length > 0 && (
        <div className="h-72 rounded-xl p-3" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
          <Suspense fallback={<Skeleton active paragraph={{ rows: 4 }} />}>
            <Plot
              type="area"
              config={{
                data: points.flatMap((r) => [
                  { period: labels.calendar(r.month), type: contributed, value: r.contributed },
                  { period: labels.calendar(r.month), type: interest, value: Math.max(0, r.gross - r.contributed) },
                ]),
                xField: 'period',
                yField: 'value',
                colorField: 'type',
                stack: true,
                scale: { color: { domain: [contributed, interest], range: [token.colorTextQuaternary, token.colorSuccess] } },
                axis: { x: { labelAutoRotate: false, labelAutoHide: true }, y: { labelFormatter: (v: number) => formatMoneyCompact(v, 'BRL') } },
                tooltip: { items: [{ channel: 'y', valueFormatter: brl }] },
                legend: { color: { position: 'top' } },
              }}
            />
          </Suspense>
        </div>
      )}

      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table
          rowKey="month"
          size="small"
          pagination={false}
          scroll={{ x: 800, y: 360 }}
          dataSource={points}
          columns={[
            { title: t('finances.calculator.period'), key: 'period', render: (_, r) => labels.duration(r.month), width: 150 },
            { title: contributed, dataIndex: 'contributed', align: 'right', render: brl, width: 130 },
            { title: t('finances.calculator.gross'), dataIndex: 'gross', align: 'right', render: brl, width: 130 },
            { title: t('finances.calculator.taxShort'), dataIndex: 'tax', align: 'right', render: brl, width: 130 },
            { title: t('finances.calculator.net'), dataIndex: 'net', align: 'right', render: brl, width: 130 },
            { title: t('finances.calculator.today'), dataIndex: 'netReal', align: 'right', render: brl, width: 130 },
          ]}
          className="tabular-nums"
        />
      </div>
    </div>
  )
}
