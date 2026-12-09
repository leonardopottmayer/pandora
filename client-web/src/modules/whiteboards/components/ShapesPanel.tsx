import { useTranslation } from 'react-i18next'
import { Button, Input, Spin, Tooltip, Typography } from 'antd'
import { useEffect, useState } from 'react'
import { ICON_SETS, iconPath, loadIconSet, searchIcons } from '../engine/icons'
import { shapeLibraries, shapesOf } from '../engine/registry'
import { shapeLabel } from '../lib/shapeLabel'
import { ShapeIcon } from './ShapeIcon'

interface Props {
  onShape: (name: string) => void
  onSwimlane: () => void
  /** An icon or a logo picked (W4): `lucide:<name>` or `simple:<slug>`. */
  onIcon: (icon: string) => void
}

/** How many icons the section lists at once; the search narrows them. */
const ICON_LIMIT = 96

/** Every library's shapes, then the icons and logos (W4), with one search (spec Q7 D4); swimlanes are with BPMN. */
export function ShapesPanel({ onShape, onSwimlane, onIcon }: Props) {
  const { t } = useTranslation()
  const [search, setSearch] = useState('')
  const term = search.trim().toLowerCase()
  const swimlane = t('whiteboards.tools.swimlane')
  // The icon sets load when the panel first opens (D3).
  const [icons, setIcons] = useState<'loading' | 'ready' | 'failed'>('loading')
  useEffect(() => {
    let live = true
    Promise.all(ICON_SETS.map(loadIconSet)).then(() => {
      if (live) setIcons(searchIcons('', 1).length ? 'ready' : 'failed')
    })
    return () => {
      live = false
    }
  }, [])
  const found = icons === 'ready' ? searchIcons(term, ICON_LIMIT) : []

  return (
    <div className="flex w-72 flex-col gap-2">
      <Input.Search allowClear autoFocus size="small" placeholder={t('whiteboards.icons.search')} onChange={(e) => setSearch(e.target.value)} />
      <div className="flex max-h-96 flex-col gap-2 overflow-y-auto">
        {shapeLibraries().map((library) => {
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
        <div>
          <Typography.Text type="secondary" className="text-xs">
            {t('whiteboards.icons.title')}
          </Typography.Text>
          {icons === 'loading' && (
            <div className="flex items-center gap-2 py-1 text-xs">
              <Spin size="small" /> {t('whiteboards.icons.loading')}
            </div>
          )}
          {icons === 'failed' && <Typography.Paragraph type="secondary" className="!mb-0 text-xs">{t('whiteboards.icons.failed')}</Typography.Paragraph>}
          {icons === 'ready' && !found.length && <Typography.Paragraph type="secondary" className="!mb-0 text-xs">{t('whiteboards.icons.empty')}</Typography.Paragraph>}
          <div className="grid grid-cols-6 gap-1">
            {found.map((entry) => (
              <Tooltip key={entry.icon} title={entry.title}>
                <Button type="text" aria-label={entry.title} icon={<IconGlyph icon={entry.icon} size={20} />} onClick={() => onIcon(entry.icon)} />
              </Tooltip>
            ))}
          </div>
        </div>
      </div>
    </div>
  )
}

/** An icon or a logo as the board draws it, in the text color around it (W4). */
export function IconGlyph({ icon, size = 18 }: { icon: string; size?: number }) {
  const found = iconPath(icon)
  if (typeof found === 'string') return <span style={{ width: size, height: size, display: 'inline-block' }} aria-hidden />
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden>
      <path
        d={found.d}
        fill={found.logo ? 'currentColor' : 'none'}
        stroke={found.logo ? 'none' : 'currentColor'}
        strokeWidth={2}
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  )
}

export const PoolIcon = () => (
  <svg width="20" height="20" viewBox="0 0 20 20" aria-hidden>
    <path d="M2 4h16v12H2zM5 4v12M5 10h13" fill="none" stroke="currentColor" strokeWidth="1.4" />
  </svg>
)
