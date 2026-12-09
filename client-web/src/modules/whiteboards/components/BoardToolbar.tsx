import { useTranslation } from 'react-i18next'
import { Button, Divider, Tooltip, theme } from 'antd'
import { ArrowRightOutlined, DragOutlined, FileTextOutlined } from '@ant-design/icons'
import type { ToolName } from '../engine/host'
import { BASIC_SHAPES } from '../engine/shapes/basic'
import { ShapeIcon } from './ShapeIcon'

interface Props {
  tool: ToolName
  shape: string
  onTool: (tool: ToolName, shape?: string) => void
}

/** The tools on the left of the board: select, sticky note, connector and the basic shapes. */
export function BoardToolbar({ tool, shape, onTool }: Props) {
  const { t } = useTranslation()
  const { token } = theme.useToken()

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
      {button('select', t('whiteboards.tools.select'), <DragOutlined />, tool === 'select', () => onTool('select'))}
      {button('sticky', t('whiteboards.tools.sticky'), <FileTextOutlined />, tool === 'sticky', () => onTool('sticky'))}
      {button('connector', t('whiteboards.tools.connector'), <ArrowRightOutlined />, tool === 'connector', () => onTool('connector'))}
      <Divider className="!my-1" />
      {BASIC_SHAPES.map((s) =>
        button(s.name, t(`whiteboards.shapes.${s.name.split('.')[1]}`), <ShapeIcon shape={s.name} />, tool === 'shape' && shape === s.name, () =>
          onTool('shape', s.name),
        ),
      )}
    </div>
  )
}
