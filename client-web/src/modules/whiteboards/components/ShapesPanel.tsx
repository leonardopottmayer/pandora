import { useTranslation } from 'react-i18next'
import { Button, Input, Spin, Tooltip, Typography } from 'antd'
import { useState } from 'react'
import type { CatalogShape } from '../hooks/useShapeCatalog'
import { useShapeCatalog } from '../hooks/useShapeCatalog'
import { shapeLabel } from '../lib/shapeLabel'
import { ShapeIcon } from './ShapeIcon'

/** Every pack's shapes, with one search. */
export function ShapesPanel({ onShape }: { onShape: (shape: CatalogShape) => void }) {
  const { t } = useTranslation()
  const [search, setSearch] = useState('')
  const term = search.trim().toLowerCase()
  const { catalog, loading, failed } = useShapeCatalog()

  return (
    <div className="flex w-72 flex-col gap-2">
      <Input.Search allowClear autoFocus size="small" placeholder={t('whiteboards.shapes.search')} onChange={(e) => setSearch(e.target.value)} />
      {loading && <Spin size="small" />}
      {failed && <Typography.Text type="secondary" className="text-xs">{t('whiteboards.shapes.loadError')}</Typography.Text>}
      <div className="flex max-h-96 flex-col gap-2 overflow-y-auto">
        {catalog.map(({ pack, shapes }) => {
          const found = shapes.filter((s) => !term || shapeLabel(t, s).toLowerCase().includes(term))
          if (!found.length) return null
          return (
            <div key={pack.id}>
              <Typography.Text type="secondary" className="text-xs">
                {t(`whiteboards.libraries.${pack.key}.title`, { defaultValue: pack.name })}
              </Typography.Text>
              <div className="grid grid-cols-6 gap-1">
                {found.map((s) => (
                  <Tooltip key={s.name} title={shapeLabel(t, s)}>
                    <Button type="text" aria-label={shapeLabel(t, s)} icon={<ShapeIcon shape={s.name} size={22} />} onClick={() => onShape(s)} />
                  </Tooltip>
                ))}
              </div>
            </div>
          )
        })}
      </div>
    </div>
  )
}
