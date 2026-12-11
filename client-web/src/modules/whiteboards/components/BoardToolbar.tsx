import { useTranslation } from 'react-i18next'
import { Button, Popover, Tooltip, theme } from 'antd'
import { AppstoreOutlined, BorderOutlined, DragOutlined, FileTextOutlined, FontSizeOutlined, NodeIndexOutlined } from '@ant-design/icons'
import { useState } from 'react'
import type { ToolName } from '../engine/host'
import type { CatalogShape } from '../hooks/useShapeCatalog'
import { ShapeIcon } from './ShapeIcon'
import { ShapesPanel } from './ShapesPanel'

const TOOLS: { tool: ToolName; key: string; icon: React.ReactNode }[] = [
  { tool: 'select', key: 'V', icon: <DragOutlined /> },
  { tool: 'sticky', key: 'N', icon: <FileTextOutlined /> },
  { tool: 'text', key: 'T', icon: <FontSizeOutlined /> },
  { tool: 'connector', key: 'C', icon: <NodeIndexOutlined /> },
  { tool: 'frame', key: 'F', icon: <BorderOutlined /> },
]

interface Props {
  tool: ToolName
  /** The shape the shape tool places. */
  shape: string
  onTool: (tool: ToolName) => void
  onShape: (shape: CatalogShape) => void
}

/** The tools on the left of the board: the last shape picked, and every pack's shapes in a panel. */
export function BoardToolbar({ tool, shape, onTool, onShape }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [panel, setPanel] = useState(false)
  const shapeLabel = `${t('whiteboards.tools.shape')} (R)`
  return (
    <div
      className="absolute left-3 top-1/2 z-10 flex -translate-y-1/2 flex-col items-center gap-1 rounded-xl p-1"
      style={{ background: token.colorBgElevated, boxShadow: token.boxShadowSecondary }}
    >
      {TOOLS.map(({ tool: name, key, icon }) => {
        const label = `${t(`whiteboards.tools.${name}`)} (${key})`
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
        <Tooltip title={t('whiteboards.tools.moreShapes')} placement="right">
          <Button type="text" icon={<AppstoreOutlined />} aria-label={t('whiteboards.tools.moreShapes')} />
        </Tooltip>
      </Popover>
    </div>
  )
}
