import { useTranslation } from 'react-i18next'
import { Button, Divider, Tooltip, theme } from 'antd'
import { useRef } from 'react'
import { ArrowRightOutlined, BorderOutlined, ClearOutlined, DragOutlined, EditOutlined, FileTextOutlined, PictureOutlined, QuestionOutlined } from '@ant-design/icons'
import type { ToolName } from '../engine/host'
import { BASIC_SHAPES } from '../engine/shapes/basic'
import { SHORTCUTS } from '../engine/shortcuts'
import { ShapeIcon } from './ShapeIcon'

interface Props {
  tool: ToolName
  shape: string
  onTool: (tool: ToolName, shape?: string) => void
  onShortcuts: () => void
  /** Image files the user picked to upload. */
  onImages: (files: File[]) => void
}

/** A tool's label with its key, when it has one. */
const withKey = (label: string, tool: string, shape?: string) => {
  const shortcut = SHORTCUTS.find((s) => s.tool === tool && (!shape || s.shape === shape))
  return shortcut ? `${label} (${shortcut.keys})` : label
}

/** The tools on the left of the board: select, sticky note, connector, frame, images, pen, eraser, the basic shapes and the shortcuts. */
export function BoardToolbar({ tool, shape, onTool, onShortcuts, onImages }: Props) {
  const { t } = useTranslation()
  const picker = useRef<HTMLInputElement>(null)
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
      {button('select', withKey(t('whiteboards.tools.select'), 'select'), <DragOutlined />, tool === 'select', () => onTool('select'))}
      {button('sticky', withKey(t('whiteboards.tools.sticky'), 'sticky'), <FileTextOutlined />, tool === 'sticky', () => onTool('sticky'))}
      {button('connector', withKey(t('whiteboards.tools.connector'), 'connector'), <ArrowRightOutlined />, tool === 'connector', () => onTool('connector'))}
      {button('frame', withKey(t('whiteboards.tools.frame'), 'frame'), <BorderOutlined />, tool === 'frame', () => onTool('frame'))}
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
      <Divider className="!my-1" />
      {BASIC_SHAPES.map((s) =>
        button(s.name, withKey(t(`whiteboards.shapes.${s.name.split('.')[1]}`), 'shape', s.name), <ShapeIcon shape={s.name} />, tool === 'shape' && shape === s.name, () =>
          onTool('shape', s.name),
        ),
      )}
      <Divider className="!my-1" />
      {button('shortcuts', t('whiteboards.tools.shortcuts'), <QuestionOutlined />, false, onShortcuts)}
    </div>
  )
}
