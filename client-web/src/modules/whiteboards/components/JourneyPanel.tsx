import { useTranslation } from 'react-i18next'
import { Button, Select, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, CloseOutlined, DeleteOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import type { BoardItem } from '../engine/model'
import { LANE_KINDS, MAX_LANES, MAX_STAGES, lanesOf, newLane, newStage, stagesOf, withLanes, withStages, type JourneyLane } from '../engine/items/journey'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  item: BoardItem
  isDark: boolean
  onClose: () => void
}

/** Moves one entry of a list by one place. */
function moved<T>(list: T[], index: number, by: number): T[] {
  const next = [...list]
  ;[next[index], next[index + by]] = [next[index + by], next[index]]
  return next
}

/** A journey map's stages and lanes: add, rename, order, remove; a lane's kind and color. Notes are typed on the board. */
export function JourneyPanel({ engine, item, isDark, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const stages = stagesOf(item)
  const lanes = lanesOf(item)
  const setStages = (next: typeof stages) => engine.setData(item.id, withStages(item, next))
  const setLanes = (next: JourneyLane[]) => engine.setData(item.id, withLanes(item, next))
  const changeLane = (id: string, patch: Partial<JourneyLane>) => setLanes(lanes.map((l) => (l.id === id ? { ...l, ...patch } : l)))
  const colors = PALETTE_NAMES.map((name) => ({
    value: name,
    label: (
      <span className="flex items-center gap-2">
        <span className="inline-block h-3 w-3 rounded-sm" style={{ background: boardColor(name, isDark) }} />
        {t(`whiteboards.colors.${name}`)}
      </span>
    ),
  }))

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.journey.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.journey.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.journey.stages')} onAdd={stages.length < MAX_STAGES ? () => setStages([...stages, newStage(t('whiteboards.journey.newStage'))]) : undefined}>
          {stages.map((stage, i) => (
            <div key={stage.id} className="flex items-center gap-1">
              <div className="min-w-0 flex-1">
                <Field value={stage.name} onCommit={(name) => setStages(stages.map((s) => (s.id === stage.id ? { ...s, name: name.slice(0, 100) } : s)))} />
              </div>
              <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} aria-label={t('whiteboards.journey.earlier')} onClick={() => setStages(moved(stages, i, -1))} />
              <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === stages.length - 1} aria-label={t('whiteboards.journey.later')} onClick={() => setStages(moved(stages, i, 1))} />
              <Button type="text" size="small" icon={<DeleteOutlined />} disabled={stages.length === 1} aria-label={t('whiteboards.journey.remove')} onClick={() => setStages(stages.filter((s) => s.id !== stage.id))} />
            </div>
          ))}
        </Section>
        <Section title={t('whiteboards.journey.lanes')} onAdd={lanes.length < MAX_LANES ? () => setLanes([...lanes, newLane(t('whiteboards.journey.newLane'))]) : undefined}>
          {lanes.map((lane, i) => (
            <div key={lane.id} className="flex flex-col gap-1 rounded-md p-2" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
              <div className="flex items-center gap-1">
                <div className="min-w-0 flex-1">
                  <Field value={lane.name} onCommit={(name) => changeLane(lane.id, { name: name.slice(0, 100) })} />
                </div>
                <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} aria-label={t('whiteboards.journey.earlier')} onClick={() => setLanes(moved(lanes, i, -1))} />
                <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === lanes.length - 1} aria-label={t('whiteboards.journey.later')} onClick={() => setLanes(moved(lanes, i, 1))} />
                <Button type="text" size="small" icon={<DeleteOutlined />} disabled={lanes.length === 1} aria-label={t('whiteboards.journey.remove')} onClick={() => setLanes(lanes.filter((l) => l.id !== lane.id))} />
              </div>
              <div className="flex gap-1">
                <Select
                  size="small"
                  className="flex-1"
                  value={lane.kind}
                  aria-label={t('whiteboards.journey.kind')}
                  options={LANE_KINDS.map((k) => ({ value: k, label: t(`whiteboards.journey.kinds.${k}`) }))}
                  onChange={(kind) => changeLane(lane.id, { kind })}
                />
                <Select
                  size="small"
                  className="flex-1"
                  allowClear
                  value={lane.color}
                  placeholder={t('whiteboards.journey.color')}
                  aria-label={t('whiteboards.journey.color')}
                  options={colors}
                  onChange={(color?: string) => changeLane(lane.id, { color })}
                />
              </div>
            </div>
          ))}
          <Typography.Text type="secondary" className="text-xs">{t('whiteboards.journey.hint')}</Typography.Text>
        </Section>
      </div>
    </div>
  )
}
