import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePrivacyToggle } from '../../lib/privacy'
import { App, Button, Dropdown, Table, Typography, theme, Space } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { BudgetBar } from '../../components/BudgetBar'
import { budgetColor } from '../../lib/budgets'
import { MonthNavigator } from '../../components/MonthNavigator'
import { StatTile } from '../../components/StatTile'
import { CurrencySwitch } from '../../components/charts/ChartBand'
import { useBudgets, useSetBudget } from '../../hooks/useBudgets'
import { useCategoryNames } from '../../hooks/useCategories'
import { useChartCurrency } from '../../hooks/useChartCurrency'
import { formatMoney } from '../../lib/format'
import type { BudgetStatusDto } from '../../models'
import { BudgetFormModal } from './BudgetFormModal'

/** The month's budget per expense category, each against what was spent in it (budgets.md). */
export function BudgetsPage() {
  const { t } = useTranslation()
  const privacyToggle = usePrivacyToggle()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone)
  const [month, setMonth] = useState<Dayjs>(() => today.startOf('month'))
  const { currency, currencies, setCurrency } = useChartCurrency()
  const names = useCategoryNames()
  const [modalOpen, setModalOpen] = useState(false)
  const [editing, setEditing] = useState<BudgetStatusDto | null>(null)
  const [scrollEl, setScrollEl] = useState<HTMLDivElement | null>(null)
  const { data, isLoading } = useBudgets(currency, month.format('YYYY-MM-DD'), today.format('YYYY-MM-DD'))
  const setBudget = useSetBudget()
  const items = data?.items ?? []
  const totals = data && items.length > 0 ? data : null
  const money = (v: number) => formatMoney(v, currency)
  const percent = (spent: number, amount: number) => `${Math.round((spent / amount) * 100)}%`

  function openForm(budget: BudgetStatusDto | null) {
    setEditing(budget)
    setModalOpen(true)
  }

  function confirmRemove(budget: BudgetStatusDto) {
    modal.confirm({
      title: t('finances.budgets.removeConfirm', { month: month.format('MM/YYYY') }),
      content: names.get(budget.categoryId),
      okText: t('finances.budgets.remove'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await setBudget.mutateAsync({ categoryId: budget.categoryId, currency, month: month.format('YYYY-MM-DD'), amount: null })
          message.success(t('finances.budgets.removed'))
        } catch (err) {
          message.error(toErrorMessage(err, t('finances.budgets.saveError')))
          throw err
        }
      },
    })
  }

  const columns: ColumnsType<BudgetStatusDto> = [
    {
      title: t('finances.budgets.category'),
      key: 'category',
      render: (_, b) => {
        const name = names.get(b.categoryId) ?? '—'
        return (
          <div className="flex min-w-0 flex-col gap-1.5">
            <span className="truncate">{b.parentCategoryId ? `${names.get(b.parentCategoryId) ?? ''} › ${name}` : name}</span>
            <BudgetBar budget={b} />
            <Typography.Text type="secondary" className="truncate text-xs tabular-nums">
              {t('finances.budgets.spentOf', { spent: money(b.spent), amount: money(b.amount) })}
            </Typography.Text>
          </div>
        )
      },
    },
    {
      title: t('finances.budgets.used'),
      key: 'used',
      width: 96,
      align: 'right',
      render: (_, b) => (
        <span className="font-semibold tabular-nums" style={{ color: budgetColor(b.spent, b.amount, token) }}>
          {percent(b.spent, b.amount)}
        </span>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, b) => (
        <span onClick={(event) => event.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => openForm(b) },
                { type: 'divider' },
                { key: 'remove', danger: true, label: t('finances.budgets.remove'), onClick: () => confirmRemove(b) },
              ],
            }}
          >
            <Button
              type="text"
              size="small"
              icon={<EllipsisOutlined />}
              aria-label={t('finances.budgets.moreActions', { name: names.get(b.categoryId) ?? '' })}
            />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-col gap-6 lg:h-[calc(100dvh-112px)]">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.budgets')} description={t('finances.budgets.subtitle')} />
        <Space wrap>
          {privacyToggle}
          <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
            {t('finances.budgets.new')}
          </Button>
        </Space>
      </div>

      <div className="flex shrink-0 flex-wrap items-center gap-2">
        <MonthNavigator value={month} onChange={setMonth} />
        <CurrencySwitch currency={currency} currencies={currencies} onChange={setCurrency} />
      </div>

      <div className="flex shrink-0 flex-wrap gap-3">
        <StatTile label={t('finances.budgets.budgeted')} value={totals ? money(totals.amount) : '—'} />
        <StatTile
          label={t('finances.budgets.spent')}
          value={totals ? <span style={{ color: budgetColor(totals.spent, totals.amount, token) }}>{money(totals.spent)}</span> : '—'}
          note={totals && t('finances.budgets.spentShare', { percent: percent(totals.spent, totals.amount) })}
        />
        <StatTile
          label={totals && totals.spent > totals.amount ? t('finances.budgets.over') : t('finances.budgets.left')}
          value={totals ? money(Math.abs(totals.amount - totals.spent)) : '—'}
          note={totals && t('finances.budgets.pace', { amount: money(totals.expected) })}
        />
      </div>

      <div
        className="flex flex-col overflow-hidden rounded-xl lg:min-h-0 lg:flex-1"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <div ref={setScrollEl} className="overflow-x-auto lg:min-h-0 lg:flex-1 lg:overflow-auto">
          <Table
            rowKey="categoryId"
            loading={isLoading}
            dataSource={items}
            columns={columns}
            tableLayout="fixed"
            size="middle"
            pagination={false}
            sticky={scrollEl ? { getContainer: () => scrollEl } : undefined}
            onRow={(b) => ({ onClick: () => openForm(b), className: 'cursor-pointer' })}
            locale={{ emptyText: t('finances.budgets.empty') }}
          />
        </div>
        <Typography.Text
          type="secondary"
          className="shrink-0 px-4 py-2 text-xs tabular-nums"
          style={{ borderTop: `1px solid ${token.colorBorderSecondary}` }}
        >
          {t('finances.budgets.count', { count: items.length })}
        </Typography.Text>
      </div>

      <BudgetFormModal open={modalOpen} budget={editing} currency={currency} month={month} onClose={() => setModalOpen(false)} />
    </div>
  )
}
