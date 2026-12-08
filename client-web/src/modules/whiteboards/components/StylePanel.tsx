import { useTranslation } from 'react-i18next'
import { Button, Popover, Segmented, Tooltip, theme } from 'antd'
import {
  AlignCenterOutlined,
  AlignLeftOutlined,
  AlignRightOutlined,
  DeleteOutlined,
  VerticalAlignBottomOutlined,
  VerticalAlignTopOutlined,
} from '@ant-design/icons'
import type { Rect } from '../engine/geometry'
import type { StyleKey } from '../engine/registry'
import { PALETTE_NAMES, boardColor } from '../lib/palette'

interface Props {
  rect: Rect
  styles: StyleKey[]
  values: Partial<Record<StyleKey, string>>
  isDark: boolean
  onStyle: (key: StyleKey, value: string) => void
  onFront: () => void
  onBack: () => void
  onDelete: () => void
}

const PANEL_GAP = 92

/** Floats above the selection with what its items offer: colors, font size, order, delete. */
export function StylePanel({ rect, styles, values, isDark, onStyle, onFront, onBack, onDelete }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()

  const colors = (key: StyleKey) => (
    <div className="grid grid-cols-6 gap-1">
      {PALETTE_NAMES.map((name) => (
        <button
          key={name}
          type="button"
          aria-label={t(`whiteboards.colors.${name}`)}
          title={t(`whiteboards.colors.${name}`)}
          onClick={() => onStyle(key, name)}
          className="h-6 w-6 cursor-pointer rounded-full"
          style={{
            background: boardColor(name, isDark),
            border: `2px solid ${values[key] === name ? token.colorPrimary : token.colorBorderSecondary}`,
          }}
        />
      ))}
    </div>
  )

  const swatch = (key: StyleKey, label: string) => (
    <Popover key={key} content={colors(key)} trigger="click" placement="bottom">
      <Tooltip title={label}>
        <Button
          type="text"
          size="small"
          aria-label={label}
          icon={
            <span
              className="inline-block h-4 w-4 rounded-full"
              style={
                key === 'stroke'
                  ? { border: `3px solid ${boardColor(values.stroke ?? 'gray', isDark)}` }
                  : { background: boardColor(values.fill ?? 'white', isDark), border: `1px solid ${token.colorBorder}` }
              }
            />
          }
        />
      </Tooltip>
    </Popover>
  )

  return (
    <div
      className="absolute z-10 flex items-center gap-1 rounded-lg px-1 py-1"
      style={{
        left: Math.max(8, rect.x + rect.w / 2),
        // Above the rotate handle; below the selection when there is no room above.
        top: rect.y - PANEL_GAP >= 8 ? rect.y - PANEL_GAP : rect.y + rect.h + 16,
        transform: 'translateX(-50%)',
        background: token.colorBgElevated,
        boxShadow: token.boxShadowSecondary,
      }}
      onPointerDown={(e) => e.stopPropagation()}
    >
      {styles.includes('fill') && swatch('fill', t('whiteboards.style.fill'))}
      {styles.includes('stroke') && swatch('stroke', t('whiteboards.style.stroke'))}
      {styles.includes('fontSize') && (
        <Segmented
          size="small"
          value={values.fontSize ?? 'm'}
          onChange={(v) => onStyle('fontSize', String(v))}
          options={['s', 'm', 'l', 'xl'].map((v) => ({ value: v, label: v.toUpperCase() }))}
        />
      )}
      {styles.includes('align') && (
        <Segmented
          size="small"
          value={values.align ?? 'center'}
          onChange={(v) => onStyle('align', String(v))}
          options={[
            { value: 'left', icon: <AlignLeftOutlined />, title: t('whiteboards.text.alignLeft') },
            { value: 'center', icon: <AlignCenterOutlined />, title: t('whiteboards.text.alignCenter') },
            { value: 'right', icon: <AlignRightOutlined />, title: t('whiteboards.text.alignRight') },
          ]}
        />
      )}
      <Tooltip title={t('whiteboards.style.front')}>
        <Button type="text" size="small" icon={<VerticalAlignTopOutlined />} aria-label={t('whiteboards.style.front')} onClick={onFront} />
      </Tooltip>
      <Tooltip title={t('whiteboards.style.back')}>
        <Button type="text" size="small" icon={<VerticalAlignBottomOutlined />} aria-label={t('whiteboards.style.back')} onClick={onBack} />
      </Tooltip>
      <Tooltip title={t('common.delete')}>
        <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={t('common.delete')} onClick={onDelete} />
      </Tooltip>
    </div>
  )
}
