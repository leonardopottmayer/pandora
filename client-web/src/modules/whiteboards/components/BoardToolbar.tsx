import { useTranslation } from 'react-i18next'
import { Button, Tooltip, theme } from 'antd'
import { DragOutlined, FileTextOutlined, FontSizeOutlined } from '@ant-design/icons'
import type { ToolName } from '../engine/host'

const TOOLS: { tool: ToolName; key: string; icon: React.ReactNode }[] = [
  { tool: 'select', key: 'V', icon: <DragOutlined /> },
  { tool: 'sticky', key: 'N', icon: <FileTextOutlined /> },
  { tool: 'text', key: 'T', icon: <FontSizeOutlined /> },
]

/** The tools on the left of the board. */
export function BoardToolbar({ tool, onTool }: { tool: ToolName; onTool: (tool: ToolName) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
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
    </div>
  )
}
