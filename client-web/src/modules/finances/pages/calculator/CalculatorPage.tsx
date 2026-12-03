import { Suspense, lazy, useEffect, useMemo, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { App, Button, Modal, Segmented, Select, Skeleton, Space, Table, theme } from 'antd'
import { CopyOutlined, DeleteOutlined, FundOutlined, WalletOutlined } from '@ant-design/icons'
import { useQueryClient } from '@tanstack/react-query'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePermission } from '@/modules/identity/hooks/useAccess'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { financeKeys } from '../../hooks/queryKeys'
import { usePositions } from '../../hooks/useInvestments'
import { DEFAULT_SCENARIO, fromApplication, solve, type Scenario } from '../../lib/calculator'
import { formatMoney, formatMoneyCompact } from '../../lib/format'
import { usePrivacyToggle } from '../../lib/privacy'
import { getInvestmentFlows } from '../../services/analytics.service'
import { getInvestmentsSummary } from '../../services/investments.service'
import { CalculatorResult } from './CalculatorResult'
import { usePeriodLabels, yearly } from './labels'
import { ScenarioForm } from './ScenarioForm'

const Plot = lazy(() => import('../../components/charts/Plot'))
const NAMES = ['A', 'B', 'C']
const brl = (v: number) => formatMoney(v, 'BRL')

/** The scenarios live in the link (`?s=`), so reloading or sharing it shows the same simulation. */
function readScenarios(raw: string | null): Scenario[] {
  try {
    const list = JSON.parse(raw ?? '') as Partial<Scenario>[]
    if (Array.isArray(list) && list.length > 0) return list.slice(0, 3).map((s) => ({ ...DEFAULT_SCENARIO, ...s }))
  } catch {
    // No or broken link state: start from the default.
  }
  return [DEFAULT_SCENARIO]
}

/** Investment calculator (calculator.md): solve for any of the five values, from typed values or the portfolio. */
export function CalculatorPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const privacyToggle = usePrivacyToggle()
  const queryClient = useQueryClient()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone)
  const start = today.startOf('month')
  const labels = usePeriodLabels(start)
  const canReadInvestments = usePermission('finances.investments.read')
  const canReadAnalytics = usePermission('finances.analytics.read')
  const canUsePortfolio = canReadInvestments && canReadAnalytics
  const [params, setParams] = useSearchParams()
  const scenarios = useMemo(() => readScenarios(params.get('s')), [params])
  const [active, setActive] = useState(0)
  // Bumped once values from outside the form reach the link, so the form remounts with them.
  const [version, setVersion] = useState(0)
  const external = useRef(false)
  useEffect(() => {
    if (!external.current) return
    external.current = false
    setVersion((v) => v + 1)
  }, [scenarios])
  const [picking, setPicking] = useState(false)
  const current = Math.min(active, scenarios.length - 1)

  const startMonth = start.month() + 1
  const solutions = useMemo(() => scenarios.map((s) => solve(s, startMonth)), [scenarios, startMonth])

  function save(next: Scenario[], fromOutside = false) {
    setParams((p) => {
      p.set('s', JSON.stringify(next))
      return p
    }, { replace: true })
    if (fromOutside) external.current = true
  }
  const update = (changed: Partial<Scenario>, fromOutside = false) =>
    save(scenarios.map((s, i) => (i === current ? { ...s, ...changed } : s)), fromOutside)

  async function loadPortfolio() {
    try {
      const [summary, flows] = await Promise.all([
        queryClient.fetchQuery({ queryKey: financeKeys.investmentsSummary(), queryFn: getInvestmentsSummary }),
        getInvestmentFlows('BRL', today.format('YYYY-MM-DD'), 12),
      ])
      const invested = summary.totals.find((x) => x.currency === 'BRL')?.value ?? 0
      const net = flows.reduce((sum, m) => sum + m.contributed - m.redeemed, 0)
      update({ initial: invested, initialCost: undefined, initialAgeMonths: undefined, contribution: Math.max(0, Math.round(net / 12)) }, true)
      message.success(t('finances.calculator.portfolioLoaded'))
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.calculator.portfolioError')))
    }
  }

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-7xl flex-col gap-6">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.calculator')} description={t('finances.calculator.subtitle')} />
        <Space wrap>
          {privacyToggle}
          {canUsePortfolio && (
            <>
              <Button icon={<FundOutlined />} onClick={() => setPicking(true)}>{t('finances.calculator.fromPosition')}</Button>
              <Button icon={<WalletOutlined />} onClick={loadPortfolio}>{t('finances.calculator.usePortfolio')}</Button>
            </>
          )}
        </Space>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <Segmented
          value={current}
          onChange={(v) => setActive(v as number)}
          options={scenarios.map((_, i) => ({ value: i, label: t('finances.calculator.scenario', { name: NAMES[i] }) }))}
        />
        {scenarios.length < 3 && (
          <Button icon={<CopyOutlined />} onClick={() => { save([...scenarios, scenarios[current]]); setActive(scenarios.length) }}>
            {t('finances.calculator.duplicate')}
          </Button>
        )}
        {scenarios.length > 1 && (
          <Button
            icon={<DeleteOutlined />}
            aria-label={t('finances.calculator.remove')}
            onClick={() => { save(scenarios.filter((_, i) => i !== current), true); setActive(0) }}
          />
        )}
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-[minmax(0,440px)_minmax(0,1fr)]">
        <div className="rounded-xl p-4" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
          <ScenarioForm key={`${current}-${version}`} value={scenarios[current]} onChange={(c) => update(c)} />
        </div>
        <CalculatorResult solution={solutions[current]} start={start} />
      </div>

      {scenarios.length > 1 && (
        <section className="flex flex-col gap-3">
          <h5 className="m-0 text-base font-semibold">{t('finances.calculator.compare')}</h5>
          <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
            <Table
              rowKey="key"
              size="small"
              pagination={false}
              scroll={{ x: 480 }}
              className="tabular-nums"
              dataSource={[
                { key: 'term', label: t('finances.calculator.term'), values: solutions.map((s) => (s.unreachable ? '—' : labels.duration(s.simulation.final.month))) },
                ...(['contributed', 'gross', 'tax', 'net', 'netReal'] as const).map((k) => ({
                  key: k,
                  label: t(`finances.calculator.compareRows.${k}`),
                  values: solutions.map((s) => (s.unreachable ? '—' : brl(s.simulation.final[k]))),
                })),
              ]}
              columns={[
                { title: '', dataIndex: 'label', width: 180 },
                ...scenarios.map((_, i) => ({
                  title: t('finances.calculator.scenario', { name: NAMES[i] }),
                  key: i,
                  align: 'right' as const,
                  render: (_: unknown, r: { values: string[] }) => r.values[i],
                })),
              ]}
            />
          </div>
          <div className="h-72 rounded-xl p-3" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
            <Suspense fallback={<Skeleton active paragraph={{ rows: 4 }} />}>
              <Plot
                type="line"
                config={{
                  data: solutions.flatMap((s, i) =>
                    s.unreachable ? [] : yearly(s.simulation.rows).map((r) => ({
                      month: r.month,
                      scenario: t('finances.calculator.scenario', { name: NAMES[i] }),
                      value: r.net,
                    })),
                  ),
                  xField: 'month',
                  yField: 'value',
                  colorField: 'scenario',
                  axis: {
                    x: { title: false, labelFormatter: (m: number) => labels.duration(m) },
                    y: { labelFormatter: (v: number) => formatMoneyCompact(v, 'BRL') },
                  },
                  tooltip: { title: (d: { month: number }) => labels.duration(d.month), items: [{ channel: 'y', valueFormatter: brl }] },
                  legend: { color: { position: 'top' } },
                }}
              />
            </Suspense>
          </div>
        </section>
      )}

      {picking && (
        <ApplicationPicker
          today={today.format('YYYY-MM-DD')}
          onClose={() => setPicking(false)}
          onPick={(values) => { update(values, true); setPicking(false) }}
        />
      )}
    </div>
  )
}

/** "Simular uma aplicação": an open fixed-income application in BRL with an index we can project. */
function ApplicationPicker({ today, onClose, onPick }: { today: string; onClose: () => void; onPick: (s: Partial<Scenario>) => void }) {
  const { t } = useTranslation()
  const { data, isLoading } = usePositions()
  const [id, setId] = useState<string>()
  const options = (data ?? [])
    .filter((p) => p.behavior === 'application' && p.status === 'open' && p.currency === 'BRL' && fromApplication(p, today))
    .map((p) => ({ value: p.id, label: `${p.assetName} · ${brl(p.currentValue)}`, position: p }))
  const chosen = options.find((o) => o.value === id)?.position

  return (
    <Modal
      open
      title={t('finances.calculator.fromPosition')}
      onCancel={onClose}
      onOk={() => chosen && onPick(fromApplication(chosen, today)!)}
      okButtonProps={{ disabled: !chosen }}
      okText={t('finances.calculator.simulate')}
      cancelText={t('common.cancel')}
    >
      <Select
        className="w-full"
        showSearch
        optionFilterProp="label"
        loading={isLoading}
        placeholder={t('finances.calculator.pickApplication')}
        notFoundContent={isLoading ? undefined : t('finances.calculator.noApplications')}
        value={id}
        onChange={setId}
        options={options}
      />
    </Modal>
  )
}
