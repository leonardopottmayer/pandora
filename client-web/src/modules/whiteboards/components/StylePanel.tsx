import { useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Popover, Segmented, Select, Slider, Tooltip, theme } from 'antd'
import {
  AlignCenterOutlined,
  AlignLeftOutlined,
  AlignRightOutlined,
  ArrowDownOutlined,
  ArrowUpOutlined,
  BgColorsOutlined,
  ColumnWidthOutlined,
  ExpandOutlined,
  LockOutlined,
  ApartmentOutlined,
  NodeExpandOutlined,
  SwapOutlined,
  UnlockOutlined,
  MinusOutlined,
  PlusOutlined,
  RetweetOutlined,
  DeleteOutlined,
  GroupOutlined,
  UngroupOutlined,
  VerticalAlignBottomOutlined,
  VerticalAlignTopOutlined,
  OrderedListOutlined,
  InsertRowAboveOutlined,
  InsertRowBelowOutlined,
  InsertRowRightOutlined,
  DeleteRowOutlined,
  DeleteColumnOutlined,
} from '@ant-design/icons'
import { CODE_LANGUAGES } from '../engine/highlight'
import type { Rect } from '../engine/geometry'
import type { StyleKey } from '../engine/registry'
import { TREE_LAYOUTS, type TreeLayout } from '../engine/tree'
import { FRAME_PRESETS } from '../engine/items/frame/frame'
import { PALETTE_NAMES, boardColor } from '../lib/palette'

interface Props {
  rect: Rect
  styles: StyleKey[]
  values: Partial<Record<StyleKey, string | number | boolean>>
  isDark: boolean
  onStyle: (key: StyleKey, value: string | number | boolean) => void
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
  /** Buttons the page adds before the lock (W5: the link and layer button). */
  extra?: ReactNode
  /** The selection's lock (W1 D2): a locked selection shows only the unlock button. */
  locked?: boolean
  onLock?: () => void
  /** Copy and paste a style (W1). */
  canPasteStyle?: boolean
  onCopyStyle?: () => void
  onPasteStyle?: () => void
  /** Connectors are selected: their ends can swap (W1). */
  onSwapEnds?: () => void
  /** Takes the bends out of the selected connectors (W2); absent when none has any. */
  onResetPath?: () => void
  /** Ready sizes (W1): a sticky note's, or a frame's presets. */
  sizes?: { kind: 'sticky' | 'frame'; onSize: (w: number, h: number) => void }
  /** A tree's root is selected (W3): its layout. */
  tree?: { layout: TreeLayout; onLayout: (layout: TreeLayout) => void }
  /** Only icons are selected (W4): their color is "Color"; with logos among them, the brand color comes back. */
  icons?: { onBrandColor?: () => void }
  /**
   * One grid is selected (W6 D3): rows and columns are added after the picked cell (at the end without one) and the
   * picked cell's row or column removed (the last without one); the picked cell takes a fill.
   */
  grid?: { cell: boolean; cellFill?: string; rows: number; columns: number; onAction: (action: GridAction) => void; onCellFill: (fill: string) => void }
}

export type GridAction = 'addRow' | 'addColumn' | 'removeRow' | 'removeColumn'

/** A sticky note's sizes (W1), square or wide (3:2). */
const STICKY_SIZES = { s: 160, m: 200, l: 280 }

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
  const { extra, locked, onLock, canPasteStyle, onCopyStyle, onPasteStyle, onSwapEnds, onResetPath, sizes, tree, icons, grid } = props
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

  /** The palette for a style key, or for something else (`pick`, `current`: a grid cell's fill), without its extras. */
  const colors = (key: StyleKey, pick?: (name: string) => void, current = values[key]) => (
    <div className="flex flex-col gap-2">
    <div className="grid grid-cols-6 gap-1">
      {PALETTE_NAMES.map((name) => (
        <button
          key={name}
          type="button"
          aria-label={t(`whiteboards.colors.${name}`)}
          title={t(`whiteboards.colors.${name}`)}
          onClick={() => (pick ? pick(name) : onStyle(key, name))}
          className="h-6 w-6 cursor-pointer rounded-full"
          style={{
            background: boardColor(name, isDark),
            border: `2px solid ${current === name ? token.colorPrimary : token.colorBorderSecondary}`,
          }}
        />
      ))}
    </div>
      {key === 'fill' && !pick && icons?.onBrandColor && (
        <Button size="small" onClick={icons.onBrandColor}>
          {t('whiteboards.style.brandColor')}
        </Button>
      )}
      {key === 'fill' && !pick && styles.includes('fillOpacity') && (
        <div>
          <div className="text-xs" style={{ color: token.colorTextSecondary }}>{t('whiteboards.style.fillOpacity')}</div>
          <Slider
            min={10}
            max={100}
            step={10}
            defaultValue={Math.round(Number(values.fillOpacity ?? 1) * 100)}
            tooltip={{ formatter: (v) => `${v}%` }}
            onChangeComplete={(v) => onStyle('fillOpacity', v / 100)}
            aria-label={t('whiteboards.style.fillOpacity')}
          />
        </div>
      )}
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
                  ? { border: `3px solid ${boardColor(String(values.stroke ?? 'gray'), isDark)}` }
                  : { background: boardColor(String(values[key] ?? (key === 'backFill' ? 'yellow' : 'white')), isDark), opacity: Number(values.fillOpacity ?? 1), border: `1px solid ${token.colorBorder}` }
              }
            />
          }
        />
      </Tooltip>
    </Popover>
  )

  const lockButton = onLock && (
    <Tooltip title={t(locked ? 'whiteboards.style.unlock' : 'whiteboards.style.lock')}>
      <Button type={locked ? 'primary' : 'text'} size="small" icon={locked ? <LockOutlined /> : <UnlockOutlined />} aria-label={t(locked ? 'whiteboards.style.unlock' : 'whiteboards.style.lock')} aria-pressed={!!locked} onClick={onLock} />
    </Tooltip>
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
      {locked ? lockButton : (
        <>
      {styles.includes('fill') && swatch('fill', t(icons ? 'whiteboards.style.color' : 'whiteboards.style.fill'))}
      {styles.includes('backFill') && swatch('backFill', t('whiteboards.style.backFill'))}
      {styles.includes('stroke') && swatch('stroke', t(icons ? 'whiteboards.style.color' : styles.includes('routing') ? 'whiteboards.style.line' : 'whiteboards.style.stroke'))}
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
          options={[
            ...(styles.includes('valign') ? [{ value: 'auto', label: t('whiteboards.style.fontAuto') }] : []),
            ...['s', 'm', 'l', 'xl'].map((v) => ({ value: v, label: v.toUpperCase() })),
          ]}
        />
      )}
      {styles.includes('font') && choice('font', t('whiteboards.style.font'), ['sans', 'serif', 'mono', 'hand'], 'fonts', 'sans')}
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
      {styles.includes('valign') && choice('valign', t('whiteboards.style.valignLabel'), ['top', 'middle', 'bottom'], 'valign', 'middle')}
      {styles.includes('language') && (
        <Tooltip title={t('whiteboards.code.language')}>
          <span>
            <Select
              size="small"
              variant="borderless"
              showSearch
              optionFilterProp="label"
              popupMatchSelectWidth={false}
              aria-label={t('whiteboards.code.language')}
              value={String(values.language ?? 'plaintext')}
              onChange={(v) => onStyle('language', v)}
              options={Object.entries(CODE_LANGUAGES).map(([value, label]) => ({ value, label: value === 'plaintext' ? t('whiteboards.code.plaintext') : label }))}
            />
          </span>
        </Tooltip>
      )}
      {styles.includes('lineNumbers') && (
        <Tooltip title={t('whiteboards.code.lineNumbers')}>
          <Button type={values.lineNumbers ? 'primary' : 'text'} size="small" icon={<OrderedListOutlined />} aria-label={t('whiteboards.code.lineNumbers')} aria-pressed={!!values.lineNumbers} onClick={() => onStyle('lineNumbers', !values.lineNumbers)} />
        </Tooltip>
      )}
      {styles.includes('codeTheme') && choice('codeTheme', t('whiteboards.code.theme'), ['board', 'dark'], 'codeThemes', 'board')}
      {styles.includes('header') && (
        <Tooltip title={t('whiteboards.grid.header')}>
          <Button type={values.header ? 'primary' : 'text'} size="small" icon={<InsertRowAboveOutlined />} aria-label={t('whiteboards.grid.header')} aria-pressed={!!values.header} onClick={() => onStyle('header', !values.header)} />
        </Tooltip>
      )}
      {grid && (
        <>
          <Tooltip title={t('whiteboards.grid.addRow')}>
            <Button type="text" size="small" icon={<InsertRowBelowOutlined />} aria-label={t('whiteboards.grid.addRow')} disabled={grid.rows >= 50} onClick={() => grid.onAction('addRow')} />
          </Tooltip>
          <Tooltip title={t('whiteboards.grid.addColumn')}>
            <Button type="text" size="small" icon={<InsertRowRightOutlined />} aria-label={t('whiteboards.grid.addColumn')} disabled={grid.columns >= 20} onClick={() => grid.onAction('addColumn')} />
          </Tooltip>
          <Tooltip title={t('whiteboards.grid.removeRow')}>
            <Button type="text" size="small" icon={<DeleteRowOutlined />} aria-label={t('whiteboards.grid.removeRow')} disabled={grid.rows <= 1} onClick={() => grid.onAction('removeRow')} />
          </Tooltip>
          <Tooltip title={t('whiteboards.grid.removeColumn')}>
            <Button type="text" size="small" icon={<DeleteColumnOutlined />} aria-label={t('whiteboards.grid.removeColumn')} disabled={grid.columns <= 1} onClick={() => grid.onAction('removeColumn')} />
          </Tooltip>
          {grid.cell && (
            <Popover
              trigger="click"
              placement="bottom"
              content={
                <div className="flex flex-col gap-2">
                  {colors('fill', grid.onCellFill, grid.cellFill)}
                  <Button size="small" onClick={() => grid.onCellFill('none')}>{t('whiteboards.grid.noFill')}</Button>
                </div>
              }
            >
              <Tooltip title={t('whiteboards.grid.cellFill')}>
                <Button
                  type="text"
                  size="small"
                  aria-label={t('whiteboards.grid.cellFill')}
                  icon={<span className="inline-block h-4 w-4 rounded" style={{ background: grid.cellFill ? boardColor(grid.cellFill, isDark) : 'transparent', border: `1px dashed ${token.colorBorder}` }} />}
                />
              </Tooltip>
            </Popover>
          )}
        </>
      )}
      {sizes && (
        <Dropdown
          trigger={['click']}
          menu={{
            items:
              sizes.kind === 'frame'
                ? FRAME_PRESETS.map((p) => ({ key: p.key, label: t(`whiteboards.style.presets.${p.key}`, { nsSeparator: false }), extra: `${p.w}×${p.h}`, onClick: () => sizes.onSize(p.w, p.h) }))
                : (['square', 'wide'] as const).flatMap((shape) =>
                    (['s', 'm', 'l'] as const).map((size) => {
                      const h = STICKY_SIZES[size]
                      const w = shape === 'wide' ? h * 1.5 : h
                      return { key: `${shape}-${size}`, label: `${t(`whiteboards.style.sizes.${size}`)} · ${t(`whiteboards.style.proportions.${shape}`)}`, extra: `${w}×${h}`, onClick: () => sizes.onSize(w, h) }
                    }),
                  ),
          }}
        >
          <Tooltip title={t('whiteboards.style.size')}>
            <Button type="text" size="small" icon={<ExpandOutlined />} aria-label={t('whiteboards.style.size')} />
          </Tooltip>
        </Dropdown>
      )}
      {onSwapEnds && (
        <Tooltip title={t('whiteboards.style.swapEnds')}>
          <Button type="text" size="small" icon={<SwapOutlined />} aria-label={t('whiteboards.style.swapEnds')} onClick={onSwapEnds} />
        </Tooltip>
      )}
      {tree && (
        <Dropdown
          trigger={['click']}
          menu={{
            selectable: true,
            selectedKeys: [tree.layout],
            items: TREE_LAYOUTS.map((layout) => ({ key: layout, label: t(`whiteboards.style.treeLayouts.${layout}`), onClick: () => tree.onLayout(layout) })),
          }}
        >
          <Tooltip title={t('whiteboards.style.treeLayout')}>
            <Button type="text" size="small" icon={<ApartmentOutlined />} aria-label={t('whiteboards.style.treeLayout')} />
          </Tooltip>
        </Dropdown>
      )}
      {onResetPath && (
        <Tooltip title={t('whiteboards.style.resetPath')}>
          <Button type="text" size="small" icon={<NodeExpandOutlined />} aria-label={t('whiteboards.style.resetPath')} onClick={onResetPath} />
        </Tooltip>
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
      {onCopyStyle && (
        <Dropdown
          trigger={['click']}
          menu={{
            items: [
              { key: 'copy', label: t('whiteboards.style.copyStyle'), onClick: onCopyStyle },
              { key: 'paste', label: t('whiteboards.style.pasteStyle'), disabled: !canPasteStyle, onClick: onPasteStyle },
            ],
          }}
        >
          <Tooltip title={t('whiteboards.style.copyStyle')}>
            <Button type="text" size="small" icon={<BgColorsOutlined />} aria-label={t('whiteboards.style.copyStyle')} />
          </Tooltip>
        </Dropdown>
      )}
      {extra}
      {lockButton}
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
        </>
      )}
    </div>
  )
}
