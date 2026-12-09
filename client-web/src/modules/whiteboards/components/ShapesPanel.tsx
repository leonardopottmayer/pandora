import { useTranslation } from 'react-i18next'
import { Button, Input, Tooltip, Typography } from 'antd'
import { useState } from 'react'
import { shapeLibraries, shapesOf } from '../engine/registry'
import { shapeLabel } from '../lib/shapeLabel'
import { ShapeIcon } from './ShapeIcon'

interface Props {
  onShape: (name: string) => void
  onSwimlane: () => void
}

/** Every library's shapes, with a search (spec Q7 D4); swimlanes are with BPMN. */
export function ShapesPanel({ onShape, onSwimlane }: Props) {
  const { t } = useTranslation()
  const [search, setSearch] = useState('')
  const term = search.trim().toLowerCase()
  const swimlane = t('whiteboards.tools.swimlane')

  return (
    <div className="flex w-72 flex-col gap-2">
      <Input.Search allowClear autoFocus size="small" placeholder={t('whiteboards.libraries.search')} onChange={(e) => setSearch(e.target.value)} />
      <div className="flex max-h-96 flex-col gap-2 overflow-y-auto">
        {shapeLibraries()
          .filter((library) => library !== 'basic')
          .map((library) => {
            const shapes = shapesOf(library).filter((s) => !term || shapeLabel(t, s.name).toLowerCase().includes(term))
            const pool = library === 'bpmn' && (!term || swimlane.toLowerCase().includes(term))
            if (!shapes.length && !pool) return null
            return (
              <div key={library}>
                <Typography.Text type="secondary" className="text-xs">
                  {t(`whiteboards.libraries.${library}.title`)}
                </Typography.Text>
                <div className="grid grid-cols-6 gap-1">
                  {shapes.map((s) => (
                    <Tooltip key={s.name} title={shapeLabel(t, s.name)}>
                      <Button type="text" aria-label={shapeLabel(t, s.name)} icon={<ShapeIcon shape={s.name} size={22} />} onClick={() => onShape(s.name)} />
                    </Tooltip>
                  ))}
                  {pool && (
                    <Tooltip title={swimlane}>
                      <Button type="text" aria-label={swimlane} icon={<PoolIcon />} onClick={onSwimlane} />
                    </Tooltip>
                  )}
                </div>
              </div>
            )
          })}
      </div>
    </div>
  )
}

export const PoolIcon = () => (
  <svg width="20" height="20" viewBox="0 0 20 20" aria-hidden>
    <path d="M2 4h16v12H2zM5 4v12M5 10h13" fill="none" stroke="currentColor" strokeWidth="1.4" />
  </svg>
)
