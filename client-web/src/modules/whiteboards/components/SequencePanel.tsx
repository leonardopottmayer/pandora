import { useTranslation } from 'react-i18next'
import { Button, Select, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, CloseOutlined, DeleteOutlined, PlusOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import { newId, type BoardItem } from '../engine/model'
import {
  addMessage,
  addParticipant,
  FRAGMENT_KINDS,
  fragmentsOf,
  participantsOf,
  STEP_KINDS,
  stepsOf,
  withParts,
  type Fragment,
  type Participant,
  type Step,
} from '../engine/items/sequence'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  item: BoardItem
  onClose: () => void
}

const swap = <T,>(list: T[], index: number, by: number): T[] => {
  const next = [...list]
  ;[next[index], next[index + by]] = [next[index + by], next[index]]
  return next
}

function Row({ children, onUp, onDown, onRemove }: { children: React.ReactNode; onUp?: () => void; onDown?: () => void; onRemove?: () => void }) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col gap-1 rounded border border-solid border-black/10 p-2 dark:border-white/10">
      {children}
      <div className="flex justify-end gap-1">
        <Button type="text" size="small" icon={<ArrowUpOutlined />} aria-label={t('whiteboards.seq.up')} disabled={!onUp} onClick={onUp} />
        <Button type="text" size="small" icon={<ArrowDownOutlined />} aria-label={t('whiteboards.seq.down')} disabled={!onDown} onClick={onDown} />
        <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={t('whiteboards.seq.remove')} disabled={!onRemove} onClick={onRemove} />
      </div>
    </div>
  )
}

/** The side panel of a sequence diagram: its participants, its steps in order and the fragments around them. */
export function SequencePanel({ engine, item, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const people = participantsOf(item)
  const steps = stepsOf(item)
  const fragments = fragmentsOf(item)
  const save = (p: Participant[], s: Step[], f?: Fragment[]) => engine.setData(item.id, withParts(item, p, s, f))
  const setStep = (id: string, patch: Partial<Step>) => save(people, steps.map((s) => (s.id === id ? { ...s, ...patch } : s)))
  const setFragment = (id: string, patch: Partial<Fragment>) => save(people, steps, fragments.map((f) => (f.id === id ? { ...f, ...patch } : f)))
  const personOptions = people.map((p) => ({ value: p.id, label: p.name }))
  const stepLabel = (s: Step, i: number) => `${i + 1}. ${s.text || `${people.find((p) => p.id === s.from)?.name ?? ''} → ${people.find((p) => p.id === s.to)?.name ?? ''}`}`
  const stepOptions = steps.map((s, i) => ({ value: s.id, label: stepLabel(s, i) }))

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-96 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.seq.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.seq.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.seq.participants')} onAdd={() => engine.setData(item.id, addParticipant(item)?.data ?? item.data)}>
          {people.map((p, i) => (
            <Row
              key={p.id}
              onUp={i > 0 ? () => save(swap(people, i, -1), steps) : undefined}
              onDown={i < people.length - 1 ? () => save(swap(people, i, 1), steps) : undefined}
              onRemove={people.length > 1 ? () => save(people.filter((o) => o.id !== p.id), steps) : undefined}
            >
              <div className="flex items-center gap-1">
                <Field value={p.name} placeholder={t('whiteboards.seq.name')} onCommit={(v) => v && save(people.map((o) => (o.id === p.id ? { ...o, name: v.slice(0, 100) } : o)), steps)} />
                <Select
                  size="small"
                  className="w-32 shrink-0"
                  value={p.kind ?? 'participant'}
                  aria-label={t('whiteboards.seq.kind')}
                  onChange={(kind) => save(people.map((o) => (o.id === p.id ? { ...o, kind } : o)), steps)}
                  options={(['participant', 'actor'] as const).map((k) => ({ value: k, label: t(`whiteboards.seq.kinds.${k}`) }))}
                />
              </div>
            </Row>
          ))}
        </Section>

        <Section title={t('whiteboards.seq.steps')} onAdd={() => engine.setData(item.id, addMessage(item)?.data ?? item.data)}>
          {steps.map((s, i) => (
            <Row
              key={s.id}
              onUp={i > 0 ? () => save(people, swap(steps, i, -1)) : undefined}
              onDown={i < steps.length - 1 ? () => save(people, swap(steps, i, 1)) : undefined}
              onRemove={() => save(people, steps.filter((o) => o.id !== s.id))}
            >
              <div className="flex items-center gap-1">
                <Typography.Text type="secondary" className="w-6 shrink-0 text-xs">{i + 1}.</Typography.Text>
                <Select
                  size="small"
                  className="w-28 shrink-0"
                  value={s.kind}
                  aria-label={t('whiteboards.seq.kind')}
                  onChange={(kind) => setStep(s.id, { kind, to: s.to ?? (kind === 'note' ? undefined : s.from) })}
                  options={STEP_KINDS.map((k) => ({ value: k, label: t(`whiteboards.seq.kinds.${k}`) }))}
                />
                <Select size="small" className="min-w-0 flex-1" value={s.from} aria-label={t('whiteboards.seq.from')} onChange={(from) => setStep(s.id, { from })} options={personOptions} />
                <Select
                  size="small"
                  className="min-w-0 flex-1"
                  value={s.to}
                  aria-label={t('whiteboards.seq.to')}
                  placeholder={t('whiteboards.seq.to')}
                  allowClear={s.kind === 'note'}
                  onChange={(to) => setStep(s.id, { to: to ?? undefined })}
                  options={personOptions}
                />
              </div>
              <Field value={s.text} placeholder={t('whiteboards.seq.text')} onCommit={(v) => setStep(s.id, { text: v.slice(0, 200) })} />
            </Row>
          ))}
        </Section>

        <Section
          title={t('whiteboards.seq.fragments')}
          onAdd={steps.length ? () => save(people, steps, [...fragments, { id: newId(), kind: 'opt', from: steps[0].id, to: steps[steps.length - 1].id }]) : undefined}
        >
          {fragments.map((f) => (
            <Row key={f.id} onRemove={() => save(people, steps, fragments.filter((o) => o.id !== f.id))}>
              <div className="flex items-center gap-1">
                <Select
                  size="small"
                  className="w-24 shrink-0"
                  value={f.kind}
                  aria-label={t('whiteboards.seq.kind')}
                  onChange={(kind) => setFragment(f.id, { kind })}
                  options={FRAGMENT_KINDS.map((k) => ({ value: k, label: k }))}
                />
                <Field value={f.label} placeholder={t('whiteboards.seq.condition')} onCommit={(v) => setFragment(f.id, { label: v.slice(0, 200) || undefined })} />
              </div>
              <div className="flex items-center gap-1">
                <Select size="small" className="min-w-0 flex-1" value={f.from} aria-label={t('whiteboards.seq.from')} onChange={(from) => setFragment(f.id, { from })} options={stepOptions} />
                <Select size="small" className="min-w-0 flex-1" value={f.to} aria-label={t('whiteboards.seq.to')} onChange={(to) => setFragment(f.id, { to })} options={stepOptions} />
              </div>
              {(f.branches ?? []).map((b, j) => (
                <div key={j} className="flex items-center gap-1">
                  <Select
                    size="small"
                    className="w-40 shrink-0"
                    value={b.step}
                    aria-label={t('whiteboards.seq.branch')}
                    onChange={(step) => setFragment(f.id, { branches: f.branches!.map((o, k) => (k === j ? { ...o, step } : o)) })}
                    options={stepOptions}
                  />
                  <Field value={b.label} placeholder={t('whiteboards.seq.condition')} onCommit={(v) => setFragment(f.id, { branches: f.branches!.map((o, k) => (k === j ? { ...o, label: v.slice(0, 200) || undefined } : o)) })} />
                  <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('whiteboards.seq.remove')} onClick={() => setFragment(f.id, { branches: f.branches!.filter((_, k) => k !== j) })} />
                </div>
              ))}
              {steps.findIndex((s) => s.id === f.to) > steps.findIndex((s) => s.id === f.from) && (
                <Button
                  size="small"
                  type="dashed"
                  icon={<PlusOutlined />}
                  onClick={() => setFragment(f.id, { branches: [...(f.branches ?? []), { step: f.to, label: f.kind === 'alt' ? 'else' : undefined }] })}
                >
                  {t('whiteboards.seq.addBranch')}
                </Button>
              )}
            </Row>
          ))}
        </Section>
      </div>
    </div>
  )
}
