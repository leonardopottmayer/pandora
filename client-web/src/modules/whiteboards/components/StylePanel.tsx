import { useLayoutEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Popover, Segmented, Select, Tooltip, theme } from 'antd'
import {
  AlignCenterOutlined,
  AlignLeftOutlined,
  AlignRightOutlined,
  ArrowDownOutlined,
  ArrowUpOutlined,
  ColumnWidthOutlined,
  MinusOutlined,
  PlusOutlined,
  RetweetOutlined,
  DeleteOutlined,
  GroupOutlined,
  UngroupOutlined,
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
  onForward: () => void
  onBackward: () => void
  onDelete: () => void
  /** How many items are selected: aligning takes two, distributing three, grouping two. */
  count: number
  /** A group is among the selection. */
  hasGroup: boolean
  onArrange: (way: ArrangeWay) => void
  onGroup: () => void
  onUngroup: () => void
  /** Styles a tool (the pen), not a selection: only the style fields show. */
  tool?: boolean
  /** One swimlane is selected: how many lanes it has, and its actions (spec Q7 D2). */
  pool?: { lanes: number; onAction: (action: 'direction' | 'add' | 'remove') => void }
}

/** The connector ends (spec Q7): plain, open (UML) and crow's foot (ER). */
const HEADS = ['none', 'arrow', 'triangle', 'triangle-open', 'circle', 'circle-open', 'diamond', 'diamond-open', 'er-one', 'er-zero-one', 'er-many', 'er-one-many', 'er-zero-many']

export type ArrangeWay = 'left' | 'center' | 'right' | 'top' | 'middle' | 'bottom' | 'horizontal' | 'vertical'
const ALIGN_WAYS: ArrangeWay[] = ['left', 'center', 'right', 'top', 'middle', 'bottom']

const PANEL_GAP = 92
/** Room kept free on the left for the tool bar. */
const TOOLBAR_ROOM = 64

/** Floats above the selection with what its items offer: colors, font size, order, delete. */
export function StylePanel(props: Props) {
  const { rect, styles, values, isDark, onStyle, onFront, onBack, onForward, onBackward, onDelete, count, hasGroup, onArrange, onGroup, onUngroup, tool, pool } = props
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const panel = useRef<HTMLDivElement>(null)
  // The panel's own width and the board's, read after each layout (they change with the options shown).
  const [size, setSize] = useState({ width: 0, room: Infinity })
  useLayoutEffect(() => {
    const width = panel.current?.offsetWidth ?? 0
    const room = panel.current?.parentElement?.clientWidth ?? Infinity
    setSize((s) => (s.width === width && s.room === room ? s : { width, room }))
  }, [rect, styles])
  // Centred over the selection, but kept inside the board and clear of the tool bar.
  const left = Math.max(TOOLBAR_ROOM, Math.min(rect.x + rect.w / 2 - size.width / 2, size.room - size.width - 8))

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

  /** A small dropdown for one of a connector's line settings. */
  const choice = (key: StyleKey, label: string, options: string[], group: string, fallback: string) => (
    <Tooltip key={key} title={label}>
      {/* The span gives the tooltip a box of its own to point at. */}
      <span>
      <Select
        size="small"
        variant="borderless"
        popupMatchSelectWidth={false}
        aria-label={label}
        value={values[key] ?? fallback}
        onChange={(v) => onStyle(key, v)}
        options={options.map((v) => ({ value: v, label: t(`whiteboards.style.${group}.${v}`) }))}
      />
      </span>
    </Tooltip>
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
      ref={panel}
      className="absolute z-10 flex items-center gap-1 rounded-lg px-1 py-1"
      style={{
        left,
        // Above the rotate handle; below the selection when there is no room above.
        top: rect.y - PANEL_GAP >= 8 ? rect.y - PANEL_GAP : rect.y + rect.h + 16,
        background: token.colorBgElevated,
        boxShadow: token.boxShadowSecondary,
      }}
      onPointerDown={(e) => e.stopPropagation()}
    >
      {styles.includes('fill') && swatch('fill', t('whiteboards.style.fill'))}
      {styles.includes('stroke') && swatch('stroke', t(styles.includes('routing') ? 'whiteboards.style.line' : 'whiteboards.style.stroke'))}
      {styles.includes('strokeWidth') && (
        <Tooltip title={t('whiteboards.style.width')}>
          <Segmented
            size="small"
            value={values.strokeWidth ?? 'm'}
            onChange={(v) => onStyle('strokeWidth', String(v))}
            options={['s', 'm', 'l'].map((v) => ({ value: v, label: v.toUpperCase() }))}
          />
        </Tooltip>
      )}
      {styles.includes('dash') && choice('dash', t('whiteboards.style.dash'), ['solid', 'dashed', 'dotted'], 'dashes', 'solid')}
      {styles.includes('routing') && choice('routing', t('whiteboards.style.routing'), ['straight', 'curved', 'elbow'], 'routings', 'straight')}
      {styles.includes('startArrow') &&
        choice('startArrow', t('whiteboards.style.startArrow'), HEADS, 'arrows', 'none')}
      {styles.includes('endArrow') &&
        choice('endArrow', t('whiteboards.style.endArrow'), HEADS, 'arrows', 'triangle')}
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
      {pool && (
        <>
          <Tooltip title={t('whiteboards.swimlane.direction')}>
            <Button type="text" size="small" icon={<RetweetOutlined />} aria-label={t('whiteboards.swimlane.direction')} onClick={() => pool.onAction('direction')} />
          </Tooltip>
          <Tooltip title={t('whiteboards.swimlane.addLane')}>
            <Button type="text" size="small" icon={<PlusOutlined />} aria-label={t('whiteboards.swimlane.addLane')} disabled={pool.lanes >= 20} onClick={() => pool.onAction('add')} />
          </Tooltip>
          <Tooltip title={t('whiteboards.swimlane.removeLane')}>
            <Button type="text" size="small" icon={<MinusOutlined />} aria-label={t('whiteboards.swimlane.removeLane')} disabled={pool.lanes <= 1} onClick={() => pool.onAction('remove')} />
          </Tooltip>
        </>
      )}
      {!tool && (
        <>
      {count >= 2 && (
        <Dropdown
          trigger={['click']}
          menu={{
            items: [
              ...ALIGN_WAYS.map((way) => ({ key: way, label: t(`whiteboards.style.arrangeWays.${way}`), onClick: () => onArrange(way) })),
              { type: 'divider' as const },
              ...(['horizontal', 'vertical'] as const).map((way) => ({
                key: way,
                label: t(`whiteboards.style.arrangeWays.${way}`),
                disabled: count < 3,
                onClick: () => onArrange(way),
              })),
            ],
          }}
        >
          <Tooltip title={t('whiteboards.style.arrange')}>
            <Button type="text" size="small" icon={<ColumnWidthOutlined />} aria-label={t('whiteboards.style.arrange')} />
          </Tooltip>
        </Dropdown>
      )}
      {count >= 2 && (
        <Tooltip title={t('whiteboards.style.group')}>
          <Button type="text" size="small" icon={<GroupOutlined />} aria-label={t('whiteboards.style.group')} onClick={onGroup} />
        </Tooltip>
      )}
      {hasGroup && (
        <Tooltip title={t('whiteboards.style.ungroup')}>
          <Button type="text" size="small" icon={<UngroupOutlined />} aria-label={t('whiteboards.style.ungroup')} onClick={onUngroup} />
        </Tooltip>
      )}
      <Tooltip title={t('whiteboards.style.forward')}>
        <Button type="text" size="small" icon={<ArrowUpOutlined />} aria-label={t('whiteboards.style.forward')} onClick={onForward} />
      </Tooltip>
      <Tooltip title={t('whiteboards.style.backward')}>
        <Button type="text" size="small" icon={<ArrowDownOutlined />} aria-label={t('whiteboards.style.backward')} onClick={onBackward} />
      </Tooltip>
      <Tooltip title={t('whiteboards.style.front')}>
        <Button type="text" size="small" icon={<VerticalAlignTopOutlined />} aria-label={t('whiteboards.style.front')} onClick={onFront} />
      </Tooltip>
      <Tooltip title={t('whiteboards.style.back')}>
        <Button type="text" size="small" icon={<VerticalAlignBottomOutlined />} aria-label={t('whiteboards.style.back')} onClick={onBack} />
      </Tooltip>
      <Tooltip title={t('common.delete')}>
        <Button type="text" size="small" danger icon={<DeleteOutlined />} aria-label={t('common.delete')} onClick={onDelete} />
      </Tooltip>
        </>
      )}
    </div>
  )
}
