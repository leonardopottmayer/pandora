import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePrivacyToggle } from '@/components/privacy'
import { useNavigate } from 'react-router-dom'
import { theme } from 'antd'
import type { Dayjs } from 'dayjs'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { PageHeading } from '@/components/settings/PageHeading'
import { formatDate, formatMoney } from '../../lib/format'
import { MonthNavigator } from '../../components/MonthNavigator'
import { StatTile } from '../../components/StatTile'
import { TransactionDetailDrawer } from '../../components/TransactionDetailDrawer'
import { PositionDetailDrawer } from '../../components/PositionDetailDrawer'
import { CurrencySwitch } from '../../components/charts/ChartBand'
import { useChartCurrency } from '../../hooks/useChartCurrency'
import { ForecastCard } from '../../components/charts/ForecastCard'
import { BudgetsCard } from '../../components/charts/BudgetsCard'
import { AllocationCard } from '../../components/charts/AllocationCard'
import { InvestmentFlowsCard } from '../../components/charts/InvestmentFlowsCard'
import { MaturitiesCard } from '../../components/charts/MaturitiesCard'
import { NetWorthCard } from '../../components/charts/NetWorthCard'
import { AccountBalancesCard } from '../../components/charts/AccountBalancesCard'
import { CashFlowCard } from '../../components/charts/CashFlowCard'
import { RecurringCard } from '../../components/charts/RecurringCard'
import { SpendingByCategoryCard } from '../../components/charts/SpendingByCategoryCard'
import { SpendingByTagCard } from '../../components/charts/SpendingByTagCard'
import { SpendingPaceCard } from '../../components/charts/SpendingPaceCard'
import { StatementsCard } from '../../components/charts/StatementsCard'
import { TopExpensesCard } from '../../components/charts/TopExpensesCard'
import { useFinanceKpis, useMonthForecast } from '../../hooks/useAnalytics'
import { useCardNames } from '../../hooks/useCards'
import type { TransactionsLinkState } from '../transactions/TransactionsListPage'

/**
 * Finances at a glance: the month's numbers and every chart card. The cards of 12 months end in the month on
 * screen. A click on a category, tag or month opens Transactions filtered by it.
 */
export function OverviewPage() {
  const { t } = useTranslation()
  const privacyToggle = usePrivacyToggle()
  const { token } = theme.useToken()
  const { timeZone } = usePreferences()
  const navigate = useNavigate()
  const today = todayIn(timeZone)
  const [month, setMonth] = useState<Dayjs>(() => today.startOf('month'))
  const [detailId, setDetailId] = useState<string | null>(null)
  const [positionId, setPositionId] = useState<string | null>(null)
  const { currency, currencies, setCurrency } = useChartCurrency()
  const cardNames = useCardNames()

  const from = month.format('YYYY-MM-DD')
  const to = month.endOf('month').format('YYYY-MM-DD')
  const filter = { currency, accountIds: [], cardIds: [], categoryIds: [] }
  const money = (v: number) => formatMoney(v, currency)
  const { data: kpis } = useFinanceKpis(currency, from, today.format('YYYY-MM-DD'))
  const isCurrent = month.isSame(today, 'month')
  const { data: forecast } = useMonthForecast(currency, from, today.format('YYYY-MM-DD'))

  const openTransactions = (state: TransactionsLinkState) => navigate('/finances/transactions', { state: { month: from, ...state } })

  const change = kpis && kpis.spentPrevious > 0 ? (kpis.spent - kpis.spentPrevious) / kpis.spentPrevious : null
  const savings = kpis && kpis.earned > 0 ? (kpis.earned - kpis.spent) / kpis.earned : null
  const percent = (v: number) => `${v > 0 ? '+' : ''}${Math.round(v * 100)}%`

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.overview')} description={t('finances.overview.subtitle')} />
        {privacyToggle}
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <MonthNavigator value={month} onChange={setMonth} />
        <CurrencySwitch currency={currency} currencies={currencies} onChange={setCurrency} />
      </div>

      <div className="flex flex-wrap gap-3">
        <StatTile label={t('finances.overview.netWorth')} value={kpis ? money(kpis.netWorth) : '—'} />
        {isCurrent && (
          <StatTile
            label={t('finances.overview.forecast')}
            value={forecast ? money(forecast.end) : '—'}
            note={forecast && t('finances.overview.forecastChange', { change: `${forecast.end >= forecast.today ? '+' : ''}${money(forecast.end - forecast.today)}` })}
          />
        )}
        <StatTile
          label={t('finances.overview.spent')}
          value={kpis ? money(kpis.spent) : '—'}
          note={change !== null && t('finances.overview.spentChange', { change: percent(change) })}
        />
        <StatTile
          label={t('finances.overview.savingsRate')}
          value={
            savings === null ? (
              '—'
            ) : (
              <span style={{ color: savings < 0 ? token.colorError : undefined }}>{`${Math.round(savings * 100)}%`}</span>
            )
          }
          note={kpis && t('finances.overview.earned', { amount: money(kpis.earned) })}
        />
        <StatTile
          label={t('finances.overview.nextStatement')}
          value={kpis?.nextStatement ? money(kpis.nextStatement.amount) : '—'}
          note={
            kpis?.nextStatement &&
            t('finances.overview.due', {
              date: formatDate(kpis.nextStatement.dueDate),
              card: cardNames.get(kpis.nextStatement.cardId) ?? '',
            })
          }
        />
      </div>

      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
        <ForecastCard
          currency={currency}
          month={from}
          today={today.format('YYYY-MM-DD')}
          onSelect={(item) =>
            item.source === 'scheduled' ? setDetailId(item.id)
            : item.source === 'statement' ? navigate(`/finances/statements/${item.id}`)
            : navigate('/finances/recurring')
          }
        />
        <BudgetsCard currency={currency} month={from} today={today.format('YYYY-MM-DD')} onSelect={() => navigate('/finances/budgets')} />
        <SpendingByCategoryCard filter={filter} from={from} to={to} onSelectCategory={(id) => id && openTransactions({ categoryId: id })} />
        <CashFlowCard filter={filter} until={to} onSelectMonth={(m) => openTransactions({ month: `${m}-01` })} />
        <SpendingPaceCard filter={filter} month={month} today={today} />
        <TopExpensesCard filter={filter} from={from} to={to} onSelect={setDetailId} />
        <AccountBalancesCard currency={currency} until={to} />
        <StatementsCard currency={currency} until={to} onSelect={(id) => navigate(`/finances/statements/${id}`)} />
        <RecurringCard currency={currency} month={from} />
        <AllocationCard currency={currency} onSelect={() => navigate('/finances/investments')} />
        <NetWorthCard currency={currency} until={to} />
        <InvestmentFlowsCard currency={currency} until={to} />
        <InvestmentFlowsCard currency={currency} until={to} income />
        <MaturitiesCard currency={currency} today={today.format('YYYY-MM-DD')} onSelect={setPositionId} />
        <SpendingByTagCard filter={filter} from={from} to={to} onSelectTag={(id) => openTransactions({ tagId: id })} />
      </div>

      <TransactionDetailDrawer transactionId={detailId} onClose={() => setDetailId(null)} />
      <PositionDetailDrawer positionId={positionId} onClose={() => setPositionId(null)} />
    </div>
  )
}
