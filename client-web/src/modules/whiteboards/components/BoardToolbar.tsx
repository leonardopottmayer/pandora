import { useTranslation } from 'react-i18next'
import { Button, Popover, Segmented, Tooltip, theme } from 'antd'
import { AppstoreOutlined, BorderOutlined, CodeOutlined, CreditCardOutlined, DatabaseOutlined, InsertRowBelowOutlined, InteractionOutlined, BarChartOutlined, ProjectOutlined, ProfileOutlined, FundProjectionScreenOutlined, RiseOutlined, PartitionOutlined, TableOutlined, DragOutlined, EditOutlined, FileTextOutlined, FolderOpenOutlined, FontSizeOutlined, NodeIndexOutlined, PictureOutlined, SmileOutlined } from '@ant-design/icons'
import { useRef, useState } from 'react'
import type { PenMode } from '../engine/Engine'
import type { ToolName } from '../engine/host'
import { PALETTE_NAMES, boardColor } from '../lib/palette'
import type { CatalogShape } from '../hooks/useShapeCatalog'
import { IconsPanel } from './IconsPanel'
import { ShapeIcon } from './ShapeIcon'
import { ShapesPanel } from './ShapesPanel'

/** Always on the bar, before the pen; the shape tool and the pen follow. */
const FIXED: { tool: ToolName; key?: string; icon: React.ReactNode }[] = [
  { tool: 'select', key: 'V', icon: <DragOutlined /> },
  { tool: 'sticky', key: 'N', icon: <FileTextOutlined /> },
  { tool: 'text', key: 'T', icon: <FontSizeOutlined /> },
]

/** After the shape tool and the pen. */
const AFTER: { tool: ToolName; key?: string; icon: React.ReactNode }[] = [
  { tool: 'connector', key: 'C', icon: <NodeIndexOutlined /> },
  { tool: 'frame', key: 'F', icon: <BorderOutlined /> },
]

type GroupItem = { tool: ToolName; icon: React.ReactNode }

/** The rest of the tools, a button each group: it opens the group's list and shows the item last used. */
const GROUPS: { key: string; icon: React.ReactNode; items: GroupItem[] }[] = [
  { key: 'diagrams', icon: <DatabaseOutlined />, items: [
    { tool: 'dbtable', icon: <DatabaseOutlined /> },
    { tool: 'sequence', icon: <InteractionOutlined /> },
    { tool: 'swimlane', icon: <InsertRowBelowOutlined /> },
    { tool: 'code', icon: <CodeOutlined /> },
  ] },
  { key: 'data', icon: <ProjectOutlined />, items: [
    { tool: 'records', icon: <ProjectOutlined /> },
    { tool: 'chart', icon: <BarChartOutlined /> },
    { tool: 'grid', icon: <TableOutlined /> },
    { tool: 'card', icon: <CreditCardOutlined /> },
  ] },
  { key: 'maps', icon: <RiseOutlined />, items: [
    { tool: 'journey', icon: <RiseOutlined /> },
    { tool: 'storymap', icon: <PartitionOutlined /> },
  ] },
  { key: 'documents', icon: <ProfileOutlined />, items: [
    { tool: 'doc', icon: <ProfileOutlined /> },
    { tool: 'slide', icon: <FundProjectionScreenOutlined /> },
  ] },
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
  /** Pick an image already in the library. */
  onLibraryImage: () => void
  /** The pen tool's mode and color. */
  pen: { mode: PenMode; color: string }
  onPen: (mode: PenMode, color: string) => void
  isDark: boolean
}

const PEN_MODES: PenMode[] = ['pen', 'highlighter', 'eraser', 'lasso']

/** The tools on the left of the board: the common ones, the last shape picked with every pack's shapes in a panel, and the rest in groups. */
export function BoardToolbar({ tool, shape, onTool, onShape, onIcon, onImages, onLibraryImage, pen, onPen, isDark }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [panel, setPanel] = useState(false)
  const [icons, setIcons] = useState(false)
  const [group, setGroup] = useState<string | null>(null)
  const [mediaView, setMediaView] = useState<'menu' | 'icons'>('menu')
  // Each group's item last used: its button shows it and places it with one click.
  const [last, setLast] = useState<Record<string, GroupItem>>({})
  const [penMenu, setPenMenu] = useState(false)
  const penLabel = `${t('whiteboards.tools.pen')} (P)`
  const file = useRef<HTMLInputElement>(null)
  const shapeLabel = `${t('whiteboards.tools.shape')} (R)`
  return (
    <div
      className="absolute left-3 top-1/2 z-10 flex -translate-y-1/2 flex-col items-center gap-1 rounded-xl p-1"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
    >
      {FIXED.map(({ tool: name, key, icon }) => {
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
      {AFTER.map(({ tool: name, key, icon }) => {
        const label = key ? `${t(`whiteboards.tools.${name}`)} (${key})` : t(`whiteboards.tools.${name}`)
        return (
          <Tooltip key={name} title={label} placement="right">
            <Button type={tool === name ? 'primary' : 'text'} icon={icon} aria-label={label} aria-pressed={tool === name} onClick={() => onTool(name)} />
          </Tooltip>
        )
      })}
      {GROUPS.map((g) => {
        const current = g.items.find((i) => i.tool === tool) ?? last[g.key] ?? g.items[0]!
        const label = t(`whiteboards.toolGroups.${g.key}`)
        return (
          <Popover
            key={g.key}
            open={group === g.key}
            onOpenChange={(open) => setGroup(open ? g.key : null)}
            trigger="click"
            placement="rightTop"
            content={
              <div className="flex w-56 flex-col">
                {g.items.map((item) => (
                  <Button
                    key={item.tool}
                    type={tool === item.tool ? 'primary' : 'text'}
                    icon={item.icon}
                    className="!justify-start"
                    onClick={() => {
                      setLast((l) => ({ ...l, [g.key]: item }))
                      setGroup(null)
                      onTool(item.tool)
                    }}
                  >
                    {t(`whiteboards.tools.${item.tool}`)}
                  </Button>
                ))}
              </div>
            }
          >
            <Tooltip title={group === g.key ? null : label} placement="right">
              <Button
                type={g.items.some((i) => i.tool === tool) ? 'primary' : 'text'}
                icon={current.icon}
                aria-label={label}
                aria-haspopup="menu"
                aria-expanded={group === g.key}
              />
            </Tooltip>
          </Popover>
        )
      })}
      <Popover
        open={icons}
        onOpenChange={(open) => {
          setIcons(open)
          if (!open) setMediaView('menu')
        }}
        trigger="click"
        placement="rightTop"
        destroyOnHidden
        content={
          mediaView === 'icons' ? (
            <IconsPanel
              onIcon={(icon) => {
                setIcons(false)
                setMediaView('menu')
                onIcon(icon)
              }}
            />
          ) : (
            <div className="flex w-56 flex-col">
              <Button type="text" icon={<SmileOutlined />} className="!justify-start" onClick={() => setMediaView('icons')}>
                {t('whiteboards.tools.icon')}
              </Button>
              <Button
                type="text"
                icon={<PictureOutlined />}
                className="!justify-start"
                onClick={() => {
                  setIcons(false)
                  file.current?.click()
                }}
              >
                {t('whiteboards.tools.image')}
              </Button>
              <Button
                type="text"
                icon={<FolderOpenOutlined />}
                className="!justify-start"
                onClick={() => {
                  setIcons(false)
                  onLibraryImage()
                }}
              >
                {t('whiteboards.tools.libraryImage')}
              </Button>
            </div>
          )
        }
      >
        <Tooltip title={icons ? null : t('whiteboards.toolGroups.media')} placement="right">
          <Button
            type={tool === 'icon' ? 'primary' : 'text'}
            icon={<PictureOutlined />}
            aria-label={t('whiteboards.toolGroups.media')}
            aria-haspopup="menu"
            aria-expanded={icons}
          />
        </Tooltip>
      </Popover>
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
