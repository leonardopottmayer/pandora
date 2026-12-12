import { useTranslation } from 'react-i18next'
import { Button, Input, Typography, theme } from 'antd'
import { ArrowDownOutlined, ArrowUpOutlined, CloseOutlined } from '@ant-design/icons'
import type { Engine } from '../engine/Engine'
import type { BoardItem, ItemData } from '../engine/model'
import { slideNotes } from '../engine/items/slide'
import { Field, Section } from './DbPanel'

interface Props {
  engine: Engine
  /** The slide picked on the board: its row is marked. */
  item: BoardItem
  onClose: () => void
}

/** The board's slides in presenting order: move them, retitle them, write their speaker notes. */
export function SlidesPanel({ engine, item, onClose }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const slides = engine.frames().filter((s) => s.type === 'slide')
  const ids = slides.map((s) => s.id)
  const move = (index: number, by: number) => {
    const next = [...ids]
    ;[next[index], next[index + by]] = [next[index + by], next[index]]
    engine.setOrder(next)
  }

  return (
    <div
      className="absolute bottom-16 right-4 top-4 z-40 flex w-80 flex-col overflow-hidden rounded-lg"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
      aria-label={t('whiteboards.slides.title')}
      onPointerDown={(e) => e.stopPropagation()}
    >
      <div className="flex items-center justify-between px-3 py-2" style={{ borderBottom: `1px solid ${token.colorBorderSecondary}` }}>
        <Typography.Text strong>{t('whiteboards.slides.title')}</Typography.Text>
        <Button type="text" size="small" icon={<CloseOutlined />} aria-label={t('common.close')} onClick={onClose} />
      </div>
      <div className="flex-1 overflow-y-auto px-3 py-2">
        <Section title={t('whiteboards.slides.count', { count: slides.length })}>
          {slides.map((slide, i) => (
            <div
              key={slide.id}
              className="flex flex-col gap-1 rounded-md p-2"
              style={{ border: `1px solid ${slide.id === item.id ? token.colorPrimary : token.colorBorderSecondary}` }}
            >
              <div className="flex items-center gap-1">
                <Typography.Text type="secondary" className="w-6 shrink-0 text-xs">{i + 1}</Typography.Text>
                <div className="min-w-0 flex-1">
                  <Field value={engine.titleOf(slide.id)} placeholder={t('whiteboards.slides.untitled')} onCommit={(title) => engine.setTitle(slide.id, title.slice(0, 200))} />
                </div>
                <Button type="text" size="small" icon={<ArrowUpOutlined />} disabled={i === 0} aria-label={t('whiteboards.slides.earlier')} onClick={() => move(i, -1)} />
                <Button type="text" size="small" icon={<ArrowDownOutlined />} disabled={i === slides.length - 1} aria-label={t('whiteboards.slides.later')} onClick={() => move(i, 1)} />
              </div>
              <Input.TextArea
                key={`${slide.id}:${slideNotes(slide)}`}
                size="small"
                autoSize={{ minRows: 1, maxRows: 8 }}
                maxLength={5000}
                defaultValue={slideNotes(slide)}
                placeholder={t('whiteboards.slides.notes')}
                aria-label={t('whiteboards.slides.notes')}
                onBlur={(e) => {
                  const notes = e.target.value.trim()
                  if (notes === slideNotes(slide)) return
                  const data: ItemData = { ...slide.data, notes }
                  if (!notes) delete data.notes
                  engine.setData(slide.id, data)
                }}
              />
            </div>
          ))}
          <Typography.Text type="secondary" className="text-xs">{t('whiteboards.slides.hint')}</Typography.Text>
        </Section>
      </div>
    </div>
  )
}
