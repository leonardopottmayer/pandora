import { useLayoutEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Popover, Segmented, Select, Slider, Tooltip, theme } from 'antd'
import {
  ProfileOutlined,
  AlignCenterOutlined,
  AlignLeftOutlined,
  AlignRightOutlined,
  ArrowDownOutlined,
  ArrowUpOutlined,
  ApartmentOutlined,
  ColumnWidthOutlined,
  MinusSquareOutlined,
  PlusSquareOutlined,
  DeleteColumnOutlined,
  DeleteRowOutlined,
  InsertRowAboveOutlined,
  InsertRowBelowOutlined,
  InsertRowRightOutlined,
  UserAddOutlined,
  ArrowRightOutlined,
  MinusOutlined,
  PlusOutlined,
  RotateRightOutlined,
  NumberOutlined,
  SwapOutlined,
  DeleteOutlined,
  GroupOutlined,
  LockOutlined,
  UngroupOutlined,
  UnlockOutlined,
  FormatPainterOutlined,
  VerticalAlignBottomOutlined,
  VerticalAlignTopOutlined,
} from '@ant-design/icons'
import { CHART_KINDS } from '../engine/items/chart'
import { RECORDS_VIEWS } from '../engine/items/records'
import type { AlignWay, DistributeWay } from '../engine/arrange'
import type { Rect } from '../engine/geometry'
import { CODE_LANGUAGES } from '../engine/highlight'
import { TREE_LAYOUTS } from '../engine/tree'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import { LinkButton, type LinkTarget } from './LinkButton'

export type ArrangeWay = AlignWay | DistributeWay
export type PanelAction = 'front' | 'back' | 'forward' | 'backward' | 'group' | 'ungroup' | 'lock' | 'delete' | 'copyStyle' | 'pasteStyle'

interface Props {
  rect: Rect
  /** The style fields every selected item takes, and the first one's values. */
  keys: string[]
  values: Record<string, unknown>
  isDark: boolean
  /** How many items are selected: aligning and grouping take two, distributing three. */
  count: number
  hasGroup: boolean
  /** A locked selection shows only the unlock button. */
  locked: boolean
  /** A style was copied and can be pasted on the selection. */
  canPasteStyle: boolean
  /** The link of the one item selected, when it can take one. */
  link: LinkTarget | null
  onStyle: (key: string, value: string | number | boolean) => void
  onArrange: (way: ArrangeWay) => void
  onAction: (action: PanelAction) => void
}

/** The connector ends: plain, open (UML) and crow's foot (ER), as the document takes them. */
const HEADS = ['none', 'arrow', 'triangle', 'triangle-open', 'circle', 'circle-open', 'diamond', 'diamond-open', 'er-one', 'er-zero-one', 'er-many', 'er-one-many', 'er-zero-many']
const ALIGN_WAYS: AlignWay[] = ['left', 'center', 'right', 'top', 'middle', 'bottom']
/** The fill of a frame or free text that draws none. */
const NONE_FILL = 'none'

/** Room between the bar and the selection, clear of the rotate handle. */
const PANEL_GAP = 52
/** Room kept free on the left for the tool bar. */
const TOOLBAR_ROOM = 64

/** Floats above the selection with what its items take: colors, line, text, layout, order, lock, delete. */
export function StylePanel({ rect, keys, values, isDark, count, hasGroup, locked, canPasteStyle, link, onStyle, onArrange, onAction }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const panel = useRef<HTMLDivElement>(null)
  // The panel's own size and the board's width, read after each layout (they change with the options shown).
  const [size, setSize] = useState({ width: 0, height: 40, room: Infinity })
  useLayoutEffect(() => {
    const width = panel.current?.offsetWidth ?? 0
    const height = panel.current?.offsetHeight ?? 40
    const room = panel.current?.parentElement?.clientWidth ?? Infinity
    setSize((s) => (s.width === width && s.height === height && s.room === room ? s : { width, height, room }))
  }, [rect, keys])
  const above = rect.y - PANEL_GAP - size.height
  // Centred over the selection, but kept inside the board and clear of the tool bar.
  const left = Math.max(TOOLBAR_ROOM, Math.min(rect.x + rect.w / 2 - size.width / 2, size.room - size.width - 8))
  const has = (key: string) => keys.includes(key)
  const value = (key: string, fallback: string) => String(values[key] ?? fallback)

  const palette = (key: string) => (
    <div className="flex w-44 flex-col gap-2">
      <div className="grid grid-cols-6 gap-1">
        {PALETTE_NAMES.map((name) => (
          <button
            key={name}
            type="button"
            aria-label={t(`whiteboards.colors.${name}`)}
            title={t(`whiteboards.colors.${name}`)}
            onClick={() => onStyle(key, name)}
            className="h-6 w-6 cursor-pointer rounded-full"
            style={{ background: boardColor(name, isDark), border: `2px solid ${values[key] === name ? token.colorPrimary : token.colorBorderSecondary}` }}
          />
        ))}
      </div>
      {key === 'fill' && has('noFill') && (
        <Button size="small" type={values.fill === NONE_FILL ? 'primary' : 'default'} onClick={() => onStyle('fill', NONE_FILL)}>
          {t('whiteboards.style.noFill')}
        </Button>
      )}
      {key === 'fill' && has('fillOpacity') && (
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

  const swatch = (key: 'fill' | 'backFill' | 'stroke', label: string) => {
    const color = value(key, key === 'stroke' ? 'gray' : 'white')
    return (
      <Popover key={key} content={palette(key)} trigger="click" placement="bottom">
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
                    ? { border: `3px solid ${boardColor(color, isDark)}` }
                    : { background: color === NONE_FILL ? 'transparent' : boardColor(color, isDark), border: `1px ${color === NONE_FILL ? 'dashed' : 'solid'} ${token.colorBorder}` }
                }
              />
            }
          />
        </Tooltip>
      </Popover>
    )
  }

  /** A small dropdown for one setting. */
  const choice = (key: string, label: string, options: string[], group: string, fallback: string) => (
    <Tooltip key={key} title={label}>
      {/* The span gives the tooltip a box of its own to point at. */}
      <span>
        <Select
          size="small"
          variant="borderless"
          popupMatchSelectWidth={false}
          aria-label={label}
          value={value(key, fallback)}
          onChange={(v) => onStyle(key, v)}
          options={options.map((v) => ({ value: v, label: t(`whiteboards.style.${group}.${v}`) }))}
        />
      </span>
    </Tooltip>
  )

  const button = (action: PanelAction, icon: React.ReactNode, label: string, danger = false) => (
    <Tooltip key={action} title={label}>
      <Button type="text" size="small" danger={danger} icon={icon} aria-label={label} onClick={() => onAction(action)} />
    </Tooltip>
  )

  const lockLabel = t(locked ? 'whiteboards.style.unlock' : 'whiteboards.style.lock')
  const lockButton = (
    <Tooltip title={lockLabel}>
      <Button type={locked ? 'primary' : 'text'} size="small" icon={locked ? <LockOutlined /> : <UnlockOutlined />} aria-label={lockLabel} aria-pressed={locked} onClick={() => onAction('lock')} />
    </Tooltip>
  )

  return (
    <div
      ref={panel}
      className="absolute z-10 flex flex-wrap items-center gap-1 rounded-lg px-1 py-1"
      style={{
        left,
        // A narrow board wraps the bar instead of cutting it.
        maxWidth: `calc(100% - ${TOOLBAR_ROOM + 8}px)`,
        // Above the rotate handle; below the selection when there is no room above.
        top: above >= 8 ? above : rect.y + rect.h + 16,
        background: token.colorBgElevated,
        boxShadow: token.boxShadowSecondary,
      }}
      onPointerDown={(e) => e.stopPropagation()}
    >
      {locked ? lockButton : (
        <>
          {has('fill') && swatch('fill', t('whiteboards.style.fill'))}
          {has('backFill') && swatch('backFill', t('whiteboards.style.backFill'))}
          {has('stroke') && swatch('stroke', t(has('routing') ? 'whiteboards.style.line' : 'whiteboards.style.stroke'))}
          {has('strokeWidth') && (
            <Tooltip title={t('whiteboards.style.width')}>
              <Segmented
                size="small"
                value={value('strokeWidth', 'm')}
                onChange={(v) => onStyle('strokeWidth', String(v))}
                options={['s', 'm', 'l'].map((v) => ({ value: v, label: v.toUpperCase() }))}
              />
            </Tooltip>
          )}
          {has('dash') && choice('dash', t('whiteboards.style.dash'), ['solid', 'dashed', 'dotted'], 'dashes', 'solid')}
          {has('routing') && choice('routing', t('whiteboards.style.routing'), ['straight', 'curved', 'elbow'], 'routings', 'straight')}
          {has('startArrow') && choice('startArrow', t('whiteboards.style.startArrow'), HEADS, 'arrows', 'none')}
          {has('endArrow') && choice('endArrow', t('whiteboards.style.endArrow'), HEADS, 'arrows', 'triangle')}
          {has('fontSize') && (
            <Tooltip title={t('whiteboards.style.fontSize')}>
              <Segmented
                size="small"
                value={value('fontSize', 'm')}
                onChange={(v) => onStyle('fontSize', String(v))}
                options={[
                  ...(has('fontAuto') ? [{ value: 'auto', label: t('whiteboards.style.fontAuto') }] : []),
                  ...['s', 'm', 'l', 'xl'].map((v) => ({ value: v, label: v.toUpperCase() })),
                ]}
              />
            </Tooltip>
          )}
          {has('font') && choice('font', t('whiteboards.style.font'), ['sans', 'serif', 'mono', 'hand'], 'fonts', 'sans')}
          {has('align') && (
            <Segmented
              size="small"
              value={value('align', 'center')}
              onChange={(v) => onStyle('align', String(v))}
              options={[
                { value: 'left', icon: <AlignLeftOutlined />, title: t('whiteboards.text.alignLeft') },
                { value: 'center', icon: <AlignCenterOutlined />, title: t('whiteboards.text.alignCenter') },
                { value: 'right', icon: <AlignRightOutlined />, title: t('whiteboards.text.alignRight') },
              ]}
            />
          )}
          {has('language') && (
            <Tooltip title={t('whiteboards.style.language')}>
              <span>
                <Select
                  size="small"
                  variant="borderless"
                  showSearch={{ optionFilterProp: 'label' }}
                  popupMatchSelectWidth={false}
                  aria-label={t('whiteboards.style.language')}
                  value={value('language', 'plaintext')}
                  onChange={(v) => onStyle('language', v)}
                  options={Object.entries(CODE_LANGUAGES).map(([v, label]) => ({ value: v, label: v === 'plaintext' ? t('whiteboards.style.plainText') : label }))}
                />
              </span>
            </Tooltip>
          )}
          {has('lineNumbers') && (
            <Tooltip title={t('whiteboards.style.lineNumbers')}>
              <Button
                type={values.lineNumbers ? 'primary' : 'text'}
                size="small"
                icon={<NumberOutlined />}
                aria-label={t('whiteboards.style.lineNumbers')}
                aria-pressed={!!values.lineNumbers}
                onClick={() => onStyle('lineNumbers', !values.lineNumbers)}
              />
            </Tooltip>
          )}
          {has('kind') && choice('kind', t('whiteboards.style.kind'), CHART_KINDS, 'chartKinds', 'column')}
          {has('view') && choice('view', t('whiteboards.style.view'), RECORDS_VIEWS, 'recordsViews', 'table')}
          {has('codeTheme') && choice('codeTheme', t('whiteboards.style.codeTheme'), ['auto', 'dark'], 'codeThemes', 'auto')}
          {has('flip') && (
            <Tooltip title={t('whiteboards.style.flip')}>
              <Button type="text" size="small" icon={<SwapOutlined />} aria-label={t('whiteboards.style.flip')} onClick={() => onStyle('flip', true)} />
            </Tooltip>
          )}
          {has('details') && (
            <Tooltip title={t('whiteboards.style.details')}>
              <Button type="text" size="small" icon={<ProfileOutlined />} aria-label={t('whiteboards.style.details')} onClick={() => onStyle('details', true)} />
            </Tooltip>
          )}
          {has('header') && (
            <Tooltip title={t('whiteboards.style.header')}>
              <Button type={values.header ? 'primary' : 'text'} size="small" icon={<InsertRowAboveOutlined />} aria-label={t('whiteboards.style.header')} aria-pressed={!!values.header} onClick={() => onStyle('header', !values.header)} />
            </Tooltip>
          )}
          {(
            [
              ['addRow', <InsertRowBelowOutlined />],
              ['removeRow', <DeleteRowOutlined />],
              ['addColumn', <InsertRowRightOutlined />],
              ['removeColumn', <DeleteColumnOutlined />],
              ['direction', <RotateRightOutlined />],
              ['addLane', <PlusOutlined />],
              ['addParticipant', <UserAddOutlined />],
              ['addMessage', <ArrowRightOutlined />],
              ['removeLane', <MinusOutlined />],
            ] as const
          ).map(
            ([key, icon]) =>
              has(key) && (
                <Tooltip key={key} title={t(`whiteboards.style.${key}`)}>
                  <Button type="text" size="small" icon={icon} aria-label={t(`whiteboards.style.${key}`)} onClick={() => onStyle(key, true)} />
                </Tooltip>
              ),
          )}
          {has('collapse') && (
            <Tooltip title={t(values.collapsed ? 'whiteboards.style.expand' : 'whiteboards.style.collapse')}>
              <Button
                type="text"
                size="small"
                icon={values.collapsed ? <PlusSquareOutlined /> : <MinusSquareOutlined />}
                aria-label={t(values.collapsed ? 'whiteboards.style.expand' : 'whiteboards.style.collapse')}
                onClick={() => onStyle('collapse', true)}
              />
            </Tooltip>
          )}
          {has('treeLayout') && (
            <Dropdown
              trigger={['click']}
              menu={{
                selectable: true,
                selectedKeys: [String(values.treeLayout ?? 'right')],
                items: TREE_LAYOUTS.map((layout) => ({ key: layout, label: t(`whiteboards.style.treeLayouts.${layout}`), onClick: () => onStyle('treeLayout', layout) })),
              }}
            >
              <Tooltip title={t('whiteboards.style.treeLayout')}>
                <Button type="text" size="small" icon={<ApartmentOutlined />} aria-label={t('whiteboards.style.treeLayout')} />
              </Tooltip>
            </Dropdown>
          )}
          {has('valign') && choice('valign', t('whiteboards.style.valignLabel'), ['top', 'middle', 'bottom'], 'valign', 'middle')}
          {link && <LinkButton {...link} />}
          {keys.length > 0 && (
            <Dropdown
              trigger={['click']}
              menu={{
                items: [
                  { key: 'copy', label: t('whiteboards.style.copyStyle'), extra: 'Ctrl+Alt+C', onClick: () => onAction('copyStyle') },
                  { key: 'paste', label: t('whiteboards.style.pasteStyle'), extra: 'Ctrl+Alt+V', disabled: !canPasteStyle, onClick: () => onAction('pasteStyle') },
                ],
              }}
            >
              <Tooltip title={t('whiteboards.style.copyPasteStyle')}>
                <Button type="text" size="small" icon={<FormatPainterOutlined />} aria-label={t('whiteboards.style.copyPasteStyle')} />
              </Tooltip>
            </Dropdown>
          )}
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
          {count >= 2 && button('group', <GroupOutlined />, t('whiteboards.style.group'))}
          {hasGroup && button('ungroup', <UngroupOutlined />, t('whiteboards.style.ungroup'))}
          {button('forward', <ArrowUpOutlined />, t('whiteboards.style.forward'))}
          {button('backward', <ArrowDownOutlined />, t('whiteboards.style.backward'))}
          {button('front', <VerticalAlignTopOutlined />, t('whiteboards.style.front'))}
          {button('back', <VerticalAlignBottomOutlined />, t('whiteboards.style.back'))}
          {button('delete', <DeleteOutlined />, t('common.delete'), true)}
        </>
      )}
    </div>
  )
}
