import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Segmented, Typography } from 'antd'
import { DownOutlined, UpOutlined } from '@ant-design/icons'
import { useChartViews, useSaveChartView } from '../../hooks/useAnalytics'
import { useChartCurrency } from '../../hooks/useChartCurrency'

/** The currency switch, shown only when there is more than one currency. */
export function CurrencySwitch({ currency, currencies, onChange }: { currency: string; currencies: string[]; onChange: (c: string) => void }) {
  if (currencies.length < 2) return null
  return <Segmented size="small" value={currency} onChange={(c) => onChange(c as string)} options={currencies} />
}

/**
 * The charts above a page's list: a title, the currency switch and a way to fold it away. Folded stays folded
 * (saved per user under `bandKey`). `children` draws the cards for the currency on screen.
 */
export function ChartBand({
  bandKey,
  gridClassName = 'md:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-4',
  children,
}: {
  bandKey: string
  gridClassName?: string
  children: (currency: string) => ReactNode
}) {
  const { t } = useTranslation()
  const { data: views } = useChartViews()
  const save = useSaveChartView()
  const { currency, currencies, setCurrency } = useChartCurrency()
  const collapsed = views?.find((v) => v.cardKey === bandKey)?.collapsed ?? false

  return (
    <section className="flex shrink-0 flex-col gap-3" aria-label={t('finances.charts.title')}>
      <div className="flex flex-wrap items-center gap-2">
        <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">
          {t('finances.charts.title')}
        </Typography.Text>
        {!collapsed && <CurrencySwitch currency={currency} currencies={currencies} onChange={setCurrency} />}
        <Button
          size="small"
          type="text"
          icon={collapsed ? <DownOutlined /> : <UpOutlined />}
          aria-expanded={!collapsed}
          onClick={() => save.mutate({ cardKey: bandKey, collapsed: !collapsed })}
        >
          {collapsed ? t('finances.charts.show') : t('finances.charts.hide')}
        </Button>
      </div>
      {!collapsed && <div className={`grid gap-3 ${gridClassName}`}>{children(currency)}</div>}
    </section>
  )
}
