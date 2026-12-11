import { useTranslation } from 'react-i18next'
import { Button, Popover, Tooltip, theme } from 'antd'
import { AppstoreOutlined, BorderOutlined, CodeOutlined, CreditCardOutlined, DatabaseOutlined, InsertRowBelowOutlined, InteractionOutlined, BarChartOutlined, TableOutlined, DragOutlined, EditOutlined, FileTextOutlined, FontSizeOutlined, NodeIndexOutlined, PictureOutlined, SmileOutlined } from '@ant-design/icons'
import { useRef, useState } from 'react'
import type { ToolName } from '../engine/host'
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
  { tool: 'pen', key: 'P', icon: <EditOutlined /> },
  { tool: 'code', icon: <CodeOutlined /> },
  { tool: 'card', icon: <CreditCardOutlined /> },
  { tool: 'grid', icon: <TableOutlined /> },
  { tool: 'swimlane', icon: <InsertRowBelowOutlined /> },
  { tool: 'dbtable', icon: <DatabaseOutlined /> },
  { tool: 'sequence', icon: <InteractionOutlined /> },
  { tool: 'chart', icon: <BarChartOutlined /> },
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
}

/** The tools on the left of the board: the last shape picked, and every pack's shapes in a panel. */
export function BoardToolbar({ tool, shape, onTool, onShape, onIcon, onImages }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [panel, setPanel] = useState(false)
  const [icons, setIcons] = useState(false)
  const file = useRef<HTMLInputElement>(null)
  const shapeLabel = `${t('whiteboards.tools.shape')} (R)`
  return (
    <div
      className="absolute left-3 top-1/2 z-10 flex -translate-y-1/2 flex-col items-center gap-1 rounded-xl p-1"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
    >
      {TOOLS.map(({ tool: name, key, icon }) => {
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
