import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Form, Input, Modal, Spin, Typography, theme } from 'antd'
import { AppstoreOutlined, EllipsisOutlined, FileOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import type { BoardTemplateDto } from '../models'
import { useDeleteBoard, useRenameBoard, useTemplates } from '../hooks/useWhiteboards'
import { BoardThumb } from './BoardThumb'

interface Props {
  open: boolean
  saving: boolean
  onSubmit: (name: string, templateId?: string) => void
  onClose: () => void
}

/**
 * "New board" (spec Q6): a blank board or a template, built-in or the user's, and a name. The user's templates are
 * renamed, deleted and opened to edit from here.
 */
export function NewBoardModal({ open, saving, onSubmit, onClose }: Props) {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [form] = Form.useForm<{ name: string }>()
  const [chosen, setChosen] = useState<BoardTemplateDto | null>(null)
  const { data: templates, isLoading } = useTemplates(open)
  const rename = useRenameBoard()
  const remove = useDeleteBoard()

  function choose(template: BoardTemplateDto | null) {
    // The name follows the template until the user types one.
    const name = form.getFieldValue('name') as string
    if (!name || name === chosen?.name) form.setFieldsValue({ name: template?.name ?? '' })
    setChosen(template)
  }

  function renameTemplate(template: BoardTemplateDto) {
    let value = template.name
    modal.confirm({
      title: t('whiteboards.templates.rename'),
      icon: null,
      content: <Input autoFocus maxLength={100} defaultValue={template.name} onChange={(e) => (value = e.target.value)} />,
      okText: t('common.save'),
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          if (value.trim()) await rename.mutateAsync({ id: template.id, name: value.trim() })
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.boards.saveError')))
        }
      },
    })
  }

  function deleteTemplate(template: BoardTemplateDto) {
    modal.confirm({
      title: t('whiteboards.templates.deleteConfirm'),
      content: template.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(template.id)
          if (chosen?.id === template.id) choose(null)
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.boards.deleteError')))
        }
      },
    })
  }

  const card = (key: string, selected: boolean, onClick: () => void, picture: React.ReactNode, label: string, extra?: React.ReactNode) => (
    <div
      key={key}
      role="radio"
      aria-checked={selected}
      tabIndex={0}
      onClick={onClick}
      onKeyDown={(e) => (e.key === 'Enter' || e.key === ' ') && onClick()}
      className="flex cursor-pointer flex-col gap-1 rounded-lg p-2"
      style={{ border: `1px solid ${selected ? token.colorPrimary : token.colorBorderSecondary}`, background: selected ? token.colorPrimaryBg : undefined }}
    >
      {picture}
      <div className="flex items-center gap-1">
        <span className="min-w-0 flex-1 truncate text-sm">{label}</span>
        {extra}
      </div>
    </div>
  )
  const icon = (node: React.ReactNode) => (
    <div className="flex h-20 items-center justify-center rounded text-2xl" style={{ background: token.colorFillTertiary, color: token.colorTextTertiary }}>{node}</div>
  )

  return (
    <Modal
      open={open}
      width={720}
      title={t('whiteboards.boards.new')}
      okText={t('whiteboards.templates.create')}
      cancelText={t('common.cancel')}
      confirmLoading={saving}
      onOk={() => form.submit()}
      onCancel={onClose}
      afterClose={() => {
        setChosen(null)
        form.resetFields()
      }}
      destroyOnHidden
    >
      <div role="radiogroup" aria-label={t('whiteboards.templates.title')} className="mb-4 grid max-h-[50vh] grid-cols-2 gap-3 overflow-y-auto sm:grid-cols-4">
        {card('blank', chosen === null, () => choose(null), icon(<FileOutlined />), t('whiteboards.templates.blank'))}
        {isLoading && <Spin className="self-center" />}
        {templates?.map((template) =>
          card(
            template.id,
            chosen?.id === template.id,
            () => choose(template),
            template.builtIn ? icon(<AppstoreOutlined />) : <BoardThumb id={template.id} hasPicture={template.hasPicture} at={template.updatedAt} className="h-20 w-full" />,
            template.name,
            !template.builtIn && (
              <span onClick={(e) => e.stopPropagation()}>
                <Dropdown
                  trigger={['click']}
                  menu={{
                    items: [
                      { key: 'edit', label: t('whiteboards.templates.edit'), onClick: () => navigate(`/whiteboards/${template.id}`) },
                      { key: 'rename', label: t('whiteboards.boards.rename'), onClick: () => renameTemplate(template) },
                      { type: 'divider' as const },
                      { key: 'delete', danger: true, label: t('common.delete'), onClick: () => deleteTemplate(template) },
                    ],
                  }}
                >
                  <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('whiteboards.boards.moreActions', { name: template.name })} />
                </Dropdown>
              </span>
            ),
          ),
        )}
      </div>
      {templates && !templates.some((tp) => !tp.builtIn) && (
        <Typography.Paragraph type="secondary" className="text-xs">{t('whiteboards.templates.ownHint')}</Typography.Paragraph>
      )}
      <Form form={form} layout="vertical" onFinish={({ name }) => onSubmit(name.trim(), chosen?.id)}>
        <Form.Item
          name="name"
          label={t('whiteboards.boards.name')}
          rules={[{ required: true, whitespace: true, message: t('whiteboards.boards.nameRequired') }, { max: 100 }]}
        >
          <Input autoFocus maxLength={100} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
