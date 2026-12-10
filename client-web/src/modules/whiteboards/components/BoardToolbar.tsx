import { useTranslation } from 'react-i18next'
import { Button, Divider, Popover, Tooltip, theme } from 'antd'
import { useRef, useState } from 'react'
import { AppstoreOutlined, ArrowRightOutlined, BorderOutlined, ClearOutlined, CodeOutlined, CreditCardOutlined, DragOutlined, EditOutlined, FileTextOutlined, FontSizeOutlined, PictureOutlined, QuestionOutlined, TableOutlined } from '@ant-design/icons'
import type { ToolName } from '../engine/host'
import { FRAME_PRESETS } from '../engine/items/frame/frame'
import { BASIC_SHAPES } from '../engine/shapes/basic'
import { SHORTCUTS } from '../engine/shortcuts'
import { ShapeIcon } from './ShapeIcon'
import { shapeLabel } from '../lib/shapeLabel'
import { IconGlyph, PoolIcon, ShapesPanel } from './ShapesPanel'

interface Props {
  tool: ToolName
  shape: string
  onTool: (tool: ToolName, shape?: string) => void
  onShortcuts: () => void
  /** Image files the user picked to upload. */
  onImages: (files: File[]) => void
  /** The frame size a click places (W1): a key of FRAME_PRESETS, or null to drag one. */
  framePreset: string | null
  onFramePreset: (key: string | null) => void
}

/** The basic shapes on the bar; the others are in the shapes panel with every library. */
const BAR_SHAPES = BASIC_SHAPES.slice(0, 5)

/** An icon's name (W4), not a shape's. */
const isIcon = (name: string) => name.startsWith('lucide:') || name.startsWith('simple:')

/** A tool's label with its key, when it has one. */
const withKey = (label: string, tool: string, shape?: string) => {
  const shortcut = SHORTCUTS.find((s) => s.tool === tool && (!shape || s.shape === shape))
  return shortcut ? `${label} (${shortcut.keys})` : label
}

/**
 * The tools on the left of the board: select, sticky note, connector, frame, images, pen, eraser, code block, grid and
 * flip card (W6), the basic shapes, the last library shape used, more shapes and the shortcuts.
 */
export function BoardToolbar({ tool, shape, onTool, onShortcuts, onImages, framePreset, onFramePreset }: Props) {
  const { t } = useTranslation()
  const picker = useRef<HTMLInputElement>(null)
  const { token } = theme.useToken()
  const [more, setMore] = useState(false)
  // The last library shape (or the swimlane) picked, kept on the bar for the next one (spec Q7 D4).
  const [recent, setRecent] = useState<string | null>(null)
  const pick = (name: string) => {
    setRecent(name)
    setMore(false)
    if (name === 'swimlane') onTool('swimlane')
    else if (isIcon(name)) onTool('icon', name)
    else onTool('shape', name)
  }

  const button = (key: string, label: string, icon: React.ReactNode, active: boolean, onClick: () => void) => (
    <Tooltip key={key} title={label} placement="right">
      <Button type={active ? 'primary' : 'text'} icon={icon} aria-label={label} aria-pressed={active} onClick={onClick} />
    </Tooltip>
  )

  return (
    <div
      className="absolute left-3 top-1/2 z-10 flex -translate-y-1/2 flex-col items-center gap-1 rounded-xl p-1"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
    >
      {button('select', withKey(t('whiteboards.tools.select'), 'select'), <DragOutlined />, tool === 'select', () => onTool('select'))}
      {button('sticky', withKey(t('whiteboards.tools.sticky'), 'sticky'), <FileTextOutlined />, tool === 'sticky', () => onTool('sticky'))}
      {button('text', withKey(t('whiteboards.tools.text'), 'text'), <FontSizeOutlined />, tool === 'text', () => onTool('text'))}
      {button('connector', withKey(t('whiteboards.tools.connector'), 'connector'), <ArrowRightOutlined />, tool === 'connector', () => onTool('connector'))}
      {/* The frame tool shows its sizes while it is picked (W1). */}
      <Popover
        open={tool === 'frame'}
        placement="right"
        content={
          <div className="flex w-36 flex-col">
            {[null, ...FRAME_PRESETS.map((p) => p.key)].map((key) => (
              <Button key={key ?? 'custom'} size="small" type={framePreset === key ? 'primary' : 'text'} className="!justify-start" onClick={() => onFramePreset(key)}>
                {t(`whiteboards.style.presets.${key ?? 'custom'}`, { nsSeparator: false })}
              </Button>
            ))}
          </div>
        }
      >
        {button('frame', withKey(t('whiteboards.tools.frame'), 'frame'), <BorderOutlined />, tool === 'frame', () => onTool('frame'))}
      </Popover>
      <Tooltip title={t('whiteboards.tools.image')} placement="right">
        <Button type="text" icon={<PictureOutlined />} aria-label={t('whiteboards.tools.image')} onClick={() => picker.current?.click()} />
      </Tooltip>
      <input
        ref={picker}
        type="file"
        accept="image/png,image/jpeg,image/gif,image/webp"
        multiple
        hidden
        onChange={(e) => {
          onImages([...(e.target.files ?? [])])
          e.target.value = ''
        }}
      />
      {button('pen', withKey(t('whiteboards.tools.pen'), 'pen'), <EditOutlined />, tool === 'pen', () => onTool('pen'))}
      {button('eraser', withKey(t('whiteboards.tools.eraser'), 'eraser'), <ClearOutlined />, tool === 'eraser', () => onTool('eraser'))}
      {button('code', t('whiteboards.tools.code'), <CodeOutlined />, tool === 'code', () => onTool('code'))}
      {button('grid', t('whiteboards.tools.grid'), <TableOutlined />, tool === 'grid', () => onTool('grid'))}
      {button('card', t('whiteboards.tools.card'), <CreditCardOutlined />, tool === 'card', () => onTool('card'))}
      <Divider className="!my-1" />
      {BAR_SHAPES.map((s) =>
        button(s.name, withKey(t(`whiteboards.shapes.${s.name.split('.')[1]}`), 'shape', s.name), <ShapeIcon shape={s.name} />, tool === 'shape' && shape === s.name, () =>
          onTool('shape', s.name),
        ),
      )}
      {recent === 'swimlane' && button('recent', t('whiteboards.tools.swimlane'), <PoolIcon />, tool === 'swimlane', () => onTool('swimlane'))}
      {recent && isIcon(recent) && button('recent', recent.slice(recent.indexOf(':') + 1), <IconGlyph icon={recent} />, tool === 'icon', () => onTool('icon', recent))}
      {recent && recent !== 'swimlane' && !isIcon(recent) &&
        button('recent', shapeLabel(t, recent), <ShapeIcon shape={recent} />, tool === 'shape' && shape === recent, () => onTool('shape', recent))}
      <Popover
        open={more}
        onOpenChange={setMore}
        trigger="click"
        placement="rightTop"
        content={<ShapesPanel onShape={pick} onSwimlane={() => pick('swimlane')} onIcon={pick} />}
      >
        <Tooltip title={t('whiteboards.tools.moreShapes')} placement="right" open={more ? false : undefined}>
          <Button type="text" icon={<AppstoreOutlined />} aria-label={t('whiteboards.tools.moreShapes')} />
        </Tooltip>
      </Popover>
      <Divider className="!my-1" />
      {button('shortcuts', t('whiteboards.tools.shortcuts'), <QuestionOutlined />, false, onShortcuts)}
    </div>
  )
}
