import { useTranslation } from 'react-i18next'
import { Button, Checkbox, Dropdown, Input, Select, Typography, theme } from 'antd'
import { CloseOutlined, DeleteOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import type { BoardItem } from '../engine/model'
import { addCategory, addSeries, categoriesOf, CHART_KINDS, colorOf, kindOf, pastedTable, readNumber, seriesOf, type Series } from '../engine/items/chart'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  item: BoardItem
  isDark: boolean
  onClose: () => void
}

/** The side panel of a chart: its kind and options, and its numbers as a grid of categories × series. */
export function ChartPanel({ engine, item, isDark, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const kind = kindOf(item)
  const categories = categoriesOf(item)
  const series = seriesOf(item)
  const set = (patch: Record<string, unknown>) => engine.setData(item.id, { ...item.data, ...patch })
  const setSeries = (id: string, patch: Partial<Series>) => set({ series: series.map((s) => (s.id === id ? { ...s, ...patch } : s)) })
  const flag = (key: 'stacked' | 'legend' | 'labels', fallback: boolean) => (
    <Checkbox checked={typeof item.data[key] === 'boolean' ? (item.data[key] as boolean) : fallback} onChange={(e) => set({ [key]: e.target.checked })}>
      {t(`whiteboards.chart.${key}`)}
    </Checkbox>
  )
  const cell = 'border border-solid border-black/10 p-1 dark:border-white/10'

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-96 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.chart.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.chart.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.chart.chart')}>
          <Field value={typeof item.data.title === 'string' ? item.data.title : ''} placeholder={t('whiteboards.chart.name')} onCommit={(v) => set({ title: v.slice(0, 200) || undefined })} />
          <Select
            size="small"
            value={kind}
            aria-label={t('whiteboards.style.kind')}
            onChange={(v) => set({ kind: v })}
            options={CHART_KINDS.map((k) => ({ value: k, label: t(`whiteboards.style.chartKinds.${k}`) }))}
          />
          <div className="flex flex-wrap gap-3">
            {(kind === 'column' || kind === 'bar' || kind === 'area') && flag('stacked', false)}
            {flag('legend', true)}
            {flag('labels', false)}
          </div>
          {(kind === 'pie' || kind === 'donut') && series.length > 1 && (
            <Typography.Text type="secondary" className="text-xs">{t('whiteboards.chart.firstSeries')}</Typography.Text>
          )}
        </Section>

        <Section title={t('whiteboards.chart.data')}>
          <div className="flex gap-2">
            <Button size="small" disabled={!addCategory(item)} onClick={() => set(addCategory(item) ?? {})}>{t('whiteboards.chart.addCategory')}</Button>
            <Button size="small" disabled={!addSeries(item)} onClick={() => set(addSeries(item) ?? {})}>{t('whiteboards.chart.addSeries')}</Button>
          </div>
          <div className="overflow-x-auto">
            <table className="border-collapse text-xs">
              <thead>
                <tr>
                  <th className={cell} />
                  {series.map((s, i) => (
                    <th key={s.id} className={`${cell} min-w-28`}>
                      <div className="flex items-center gap-1">
                        <Dropdown
                          trigger={['click']}
                          menu={{
                            items: PALETTE_NAMES.map((name) => ({
                              key: name,
                              label: <span className="inline-block h-3 w-3 rounded-sm align-middle" style={{ background: boardColor(name, isDark) }} />,
                              onClick: () => setSeries(s.id, { color: name }),
                            })),
                          }}
                        >
                          <button type="button" aria-label={t('whiteboards.chart.color')} className="h-4 w-4 shrink-0 cursor-pointer rounded-sm border-0" style={{ background: boardColor(colorOf(s, i), isDark) }} />
                        </Dropdown>
                        <Field value={s.name} placeholder={t('whiteboards.chart.series')} onCommit={(v) => setSeries(s.id, { name: v.slice(0, 100) })} />
                        <Button
                          type="text"
                          size="small"
                          icon={<DeleteOutlined />}
                          aria-label={t('whiteboards.chart.remove')}
                          disabled={series.length < 2}
                          onClick={() => set({ series: series.filter((o) => o.id !== s.id) })}
                        />
                      </div>
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {categories.map((c, r) => (
                  <tr key={r}>
                    <td className={`${cell} min-w-32`}>
                      <div className="flex items-center gap-1">
                        <Field value={c} placeholder={t('whiteboards.chart.category')} onCommit={(v) => set({ categories: categories.map((o, k) => (k === r ? v.slice(0, 100) : o)) })} />
                        <Button
                          type="text"
                          size="small"
                          icon={<DeleteOutlined />}
                          aria-label={t('whiteboards.chart.remove')}
                          disabled={categories.length < 2}
                          onClick={() => set({ categories: categories.filter((_, k) => k !== r), series: series.map((s) => ({ ...s, values: s.values.filter((_, k) => k !== r) })) })}
                        />
                      </div>
                    </td>
                    {series.map((s) => (
                      <td key={s.id} className={cell}>
                        <Field
                          value={s.values[r] === null ? '' : String(s.values[r])}
                          placeholder="–"
                          onCommit={(v) => setSeries(s.id, { values: s.values.map((o, k) => (k === r ? readNumber(v) : o)) })}
                        />
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Input.TextArea
            rows={2}
            value=""
            placeholder={t('whiteboards.chart.paste')}
            aria-label={t('whiteboards.chart.paste')}
            onKeyDown={(e) => e.stopPropagation()}
            onPaste={(e) => {
              const data = pastedTable(item, e.clipboardData.getData('text'))
              e.preventDefault()
              if (data) engine.setData(item.id, data)
            }}
          />
        </Section>
      </div>
    </div>
  )
}
