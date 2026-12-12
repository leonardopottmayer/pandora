import { useTranslation } from 'react-i18next'
import { Button, Popover, Segmented, Tooltip, theme } from 'antd'
import { AppstoreOutlined, BorderOutlined, CodeOutlined, CreditCardOutlined, DatabaseOutlined, InsertRowBelowOutlined, InteractionOutlined, BarChartOutlined, ProjectOutlined, ProfileOutlined, FundProjectionScreenOutlined, RiseOutlined, PartitionOutlined, TableOutlined, DragOutlined, EditOutlined, FileTextOutlined, FontSizeOutlined, NodeIndexOutlined, PictureOutlined, SmileOutlined } from '@ant-design/icons'
import { useRef, useState } from 'react'
import type { PenMode } from '../engine/Engine'
import type { ToolName } from '../engine/host'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import type { CatalogShape } from '../hooks/useShapeCatalog'
import { IconsPanel } from './IconsPanel'
import { ShapeIcon } from './ShapeIcon'
import { ShapesPanel } from './ShapesPanel'

const TOOLS: { tool: ToolName; key?: string; icon: React.ReactNode }[] = [
  { tool: 'select', key: 'V', icon: <DragOutlined /> },
  { tool: 'sticky', key: 'N', icon: <FileTextOutlined /> },
  { tool: 'text', key: 'T', icon: <FontSizeOutlined /> },
  { tool: 'connector', key: 'C', icon: <NodeIndexOutlined /> },
  { tool: 'frame', key: 'F', icon: <BorderOutlined /> },
  { tool: 'code', icon: <CodeOutlined /> },
  { tool: 'card', icon: <CreditCardOutlined /> },
  { tool: 'grid', icon: <TableOutlined /> },
  { tool: 'swimlane', icon: <InsertRowBelowOutlined /> },
  { tool: 'dbtable', icon: <DatabaseOutlined /> },
  { tool: 'sequence', icon: <InteractionOutlined /> },
  { tool: 'chart', icon: <BarChartOutlined /> },
  { tool: 'records', icon: <ProjectOutlined /> },
  { tool: 'doc', icon: <ProfileOutlined /> },
  { tool: 'slide', icon: <FundProjectionScreenOutlined /> },
  { tool: 'journey', icon: <RiseOutlined /> },
  { tool: 'storymap', icon: <PartitionOutlined /> },
]

interface Props {
  tool: ToolName
  /** The shape the shape tool places. */
  shape: string
  onTool: (tool: ToolName) => void
  onShape: (shape: CatalogShape) => void
  /** An icon picked: the icon tool places it. */
  onIcon: (icon: string) => void
  /** Image files picked to upload. */
  onImages: (files: File[]) => void
  /** The pen tool's mode and color. */
  pen: { mode: PenMode; color: string }
  onPen: (mode: PenMode, color: string) => void
  isDark: boolean
}

const PEN_MODES: PenMode[] = ['pen', 'highlighter', 'eraser', 'lasso']
/** The pen's place in the tool list: after the frame. */
const PEN_AT = 5

/** The tools on the left of the board: the last shape picked, and every pack's shapes in a panel. */
export function BoardToolbar({ tool, shape, onTool, onShape, onIcon, onImages, pen, onPen, isDark }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [panel, setPanel] = useState(false)
  const [icons, setIcons] = useState(false)
  const [penMenu, setPenMenu] = useState(false)
  const penLabel = `${t('whiteboards.tools.pen')} (P)`
  const file = useRef<HTMLInputElement>(null)
  const shapeLabel = `${t('whiteboards.tools.shape')} (R)`
  return (
    <div
      className="absolute left-3 top-1/2 z-10 flex -translate-y-1/2 flex-col items-center gap-1 rounded-xl p-1"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
    >
      {TOOLS.slice(0, PEN_AT).map(({ tool: name, key, icon }) => {
        const label = key ? `${t(`whiteboards.tools.${name}`)} (${key})` : t(`whiteboards.tools.${name}`)
        return (
          <Tooltip key={name} title={label} placement="right">
            <Button type={tool === name ? 'primary' : 'text'} icon={icon} aria-label={label} aria-pressed={tool === name} onClick={() => onTool(name)} />
          </Tooltip>
        )
      })}
      <Popover
        open={penMenu && tool === 'pen'}
        onOpenChange={setPenMenu}
        trigger="click"
        placement="rightTop"
        content={
          <div className="flex w-64 flex-col gap-2">
            <Segmented
              block
              size="small"
              value={pen.mode}
              onChange={(mode) => onPen(mode as PenMode, pen.color)}
              options={PEN_MODES.map((mode) => ({ value: mode, label: t(`whiteboards.pen.${mode}`) }))}
            />
            {(pen.mode === 'pen' || pen.mode === 'highlighter') && (
              <div className="flex flex-wrap gap-1">
                {PALETTE_NAMES.map((color) => (
                  <Tooltip key={color} title={t(`whiteboards.colors.${color}`)}>
                    <button
                      type="button"
                      aria-label={t(`whiteboards.colors.${color}`)}
                      aria-pressed={pen.color === color}
                      className="h-6 w-6 cursor-pointer rounded-full border"
                      style={{ background: boardColor(color, isDark), outline: pen.color === color ? `2px solid ${token.colorPrimary}` : undefined, outlineOffset: 1 }}
                      onClick={() => onPen(pen.mode, color)}
                    />
                  </Tooltip>
                ))}
              </div>
            )}
          </div>
        }
      >
        <Tooltip title={penMenu ? null : penLabel} placement="right">
          <Button
            type={tool === 'pen' ? 'primary' : 'text'}
            icon={<EditOutlined />}
            aria-label={penLabel}
            aria-pressed={tool === 'pen'}
            onClick={() => {
              onTool('pen')
              setPenMenu(true)
            }}
          />
        </Tooltip>
      </Popover>
      {TOOLS.slice(PEN_AT).map(({ tool: name, key, icon }) => {
        const label = key ? `${t(`whiteboards.tools.${name}`)} (${key})` : t(`whiteboards.tools.${name}`)
        return (
          <Tooltip key={name} title={label} placement="right">
            <Button type={tool === name ? 'primary' : 'text'} icon={icon} aria-label={label} aria-pressed={tool === name} onClick={() => onTool(name)} />
          </Tooltip>
        )
      })}
      <Tooltip title={shapeLabel} placement="right">
        <Button type={tool === 'shape' ? 'primary' : 'text'} icon={<ShapeIcon shape={shape} />} aria-label={shapeLabel} aria-pressed={tool === 'shape'} onClick={() => onTool('shape')} />
      </Tooltip>
      <Popover
        open={panel}
        onOpenChange={setPanel}
        trigger="click"
        placement="rightTop"
        destroyOnHidden
        content={
          <ShapesPanel
            onShape={(s) => {
              setPanel(false)
              onShape(s)
            }}
          />
        }
      >
        <Tooltip title={panel ? null : t('whiteboards.tools.moreShapes')} placement="right">
          <Button type="text" icon={<AppstoreOutlined />} aria-label={t('whiteboards.tools.moreShapes')} />
        </Tooltip>
      </Popover>
      <Popover
        open={icons}
        onOpenChange={setIcons}
        trigger="click"
        placement="rightTop"
        destroyOnHidden
        content={
          <IconsPanel
            onIcon={(icon) => {
              setIcons(false)
              onIcon(icon)
            }}
          />
        }
      >
        <Tooltip title={icons ? null : t('whiteboards.tools.icon')} placement="right">
          <Button type={tool === 'icon' ? 'primary' : 'text'} icon={<SmileOutlined />} aria-label={t('whiteboards.tools.icon')} aria-pressed={tool === 'icon'} />
        </Tooltip>
      </Popover>
      <Tooltip title={t('whiteboards.tools.image')} placement="right">
        <Button type="text" icon={<PictureOutlined />} aria-label={t('whiteboards.tools.image')} onClick={() => file.current?.click()} />
      </Tooltip>
      <input
        ref={file}
        type="file"
        accept="image/*"
        multiple
        hidden
        onChange={(e) => {
          onImages([...(e.target.files ?? [])])
          e.target.value = ''
        }}
      />
    </div>
  )
}
