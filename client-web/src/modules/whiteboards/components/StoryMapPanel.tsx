import { useTranslation } from 'react-i18next'
import { Button, Select, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, CloseOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import { newId, type BoardItem } from '../engine/model'
import { MAX_ACTIVITIES, MAX_RELEASES, MAX_STEPS, activitiesOf, releasesOf, stepsOf, withParts } from '../engine/items/storymap'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  item: BoardItem
  isDark: boolean
  onClose: () => void
}

function moved<T>(list: T[], index: number, by: number): T[] {
  const next = [...list]
  ;[next[index], next[index + by]] = [next[index + by], next[index]]
  return next
}

/** A story map's activities (each with its steps) and releases: add, rename, order, remove. Stories are edited on the board. */
export function StoryMapPanel({ engine, item, isDark, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const activities = activitiesOf(item)
  const steps = stepsOf(item)
  const releases = releasesOf(item)
  const set = (parts: Parameters<typeof withParts>[1]) => engine.setData(item.id, withParts(item, parts))
  const rename = <T extends { id: string; name: string }>(list: T[], id: string, name: string) => list.map((e) => (e.id === id ? { ...e, name: name.slice(0, 100) } : e))
  const colors = PALETTE_NAMES.map((name) => ({
    value: name,
    label: (
      <span className="flex items-center gap-2">
        <span className="inline-block h-3 w-3 rounded-sm" style={{ background: boardColor(name, isDark) }} />
        {t(`whiteboards.colors.${name}`)}
      </span>
    ),
  }))
  const arrows = (index: number, count: number, move: (by: number) => void) => (
    <>
      <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={index === 0} aria-label={t('whiteboards.journey.earlier')} onClick={() => move(-1)} />
      <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={index === count - 1} aria-label={t('whiteboards.journey.later')} onClick={() => move(1)} />
    </>
  )

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.storymap.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.storymap.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section
          title={t('whiteboards.storymap.activities')}
          onAdd={activities.length < MAX_ACTIVITIES ? () => set({ activities: [...activities, { id: newId(), name: t('whiteboards.storymap.newActivity'), color: 'blue' }] }) : undefined}
        >
          {activities.map((activity, i) => {
            const own = steps.filter((s) => s.activity === activity.id)
            const moveStep = (id: string, by: number) => {
              const at = own.findIndex((s) => s.id === id)
              const order = moved(own, at, by)
              set({ steps: [...steps.filter((s) => s.activity !== activity.id), ...order] })
            }
            return (
              <div key={activity.id} className="flex flex-col gap-1 rounded-md p-2" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
                <div className="flex items-center gap-1">
                  <div className="min-w-0 flex-1">
                    <Field value={activity.name} onCommit={(name) => set({ activities: rename(activities, activity.id, name) })} />
                  </div>
                  {arrows(i, activities.length, (by) => set({ activities: moved(activities, i, by) }))}
                  <Button type="text" size="small" icon={<DeleteOutlined />} disabled={activities.length === 1} aria-label={t('whiteboards.journey.remove')} onClick={() => set({ activities: activities.filter((a) => a.id !== activity.id) })} />
                </div>
                <Select
                  size="small"
                  value={activity.color}
                  aria-label={t('whiteboards.journey.color')}
                  options={colors}
                  onChange={(color: string) => set({ activities: activities.map((a) => (a.id === activity.id ? { ...a, color } : a)) })}
                />
                {own.map((step, j) => (
                  <div key={step.id} className="flex items-center gap-1 pl-3">
                    <div className="min-w-0 flex-1">
                      <Field value={step.name} onCommit={(name) => set({ steps: rename(steps, step.id, name) })} />
                    </div>
                    {arrows(j, own.length, (by) => moveStep(step.id, by))}
                    <Button type="text" size="small" icon={<DeleteOutlined />} aria-label={t('whiteboards.journey.remove')} onClick={() => set({ steps: steps.filter((s) => s.id !== step.id) })} />
                  </div>
                ))}
                <Button
                  size="small"
                  type="dashed"
                  icon={<PlusOutlined />}
                  disabled={steps.length >= MAX_STEPS}
                  onClick={() => set({ steps: [...steps, { id: newId(), activity: activity.id, name: t('whiteboards.storymap.newStep') }] })}
                >
                  {t('whiteboards.storymap.addStep')}
                </Button>
              </div>
            )
          })}
        </Section>
        <Section
          title={t('whiteboards.storymap.releases')}
          onAdd={releases.length < MAX_RELEASES ? () => set({ releases: [...releases, { id: newId(), name: t('whiteboards.storymap.newRelease') }] }) : undefined}
        >
          {releases.map((release, i) => (
            <div key={release.id} className="flex items-center gap-1">
              <div className="min-w-0 flex-1">
                <Field value={release.name} onCommit={(name) => set({ releases: rename(releases, release.id, name) })} />
              </div>
              {arrows(i, releases.length, (by) => set({ releases: moved(releases, i, by) }))}
              <Button type="text" size="small" icon={<DeleteOutlined />} disabled={releases.length === 1} aria-label={t('whiteboards.journey.remove')} onClick={() => set({ releases: releases.filter((r) => r.id !== release.id) })} />
            </div>
          ))}
          <Typography.Text type="secondary" className="text-xs">{t('whiteboards.storymap.hint')}</Typography.Text>
        </Section>
      </div>
    </div>
  )
}
