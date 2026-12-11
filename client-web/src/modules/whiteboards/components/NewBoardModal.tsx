import { useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Form, Input, Modal, Select, Spin, Typography, theme } from 'antd'
import { AppstoreOutlined, EllipsisOutlined, FileOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { documentPicture } from '../engine/picture'
import { boardColor } from '../lib/palette'
import type { PackTemplateDto, UserTemplateDto } from '../models'
import { useDeleteTemplate, usePackTemplates, useRenameTemplate, useTemplates } from '../hooks/useWhiteboards'
import { BoardNameModal } from './BoardNameModal'

interface Props {
  open: boolean
  saving: boolean
  /** `templateId` for one of the user's templates, `packTemplate` for a pack's. */
  onSubmit: (name: string, templateId?: string, packTemplate?: string) => void
  onClose: () => void
}

/** "New board": a blank board, one of the user's templates or a pack's, and a name. Templates are renamed and deleted here too. */
export function NewBoardModal({ open, saving, onSubmit, onClose }: Props) {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const [form] = Form.useForm<{ name: string }>()
  const [chosen, setChosen] = useState<UserTemplateDto | PackTemplateDto | null>(null)
  const [renaming, setRenaming] = useState<UserTemplateDto | null>(null)
  const [search, setSearch] = useState('')
  const [pack, setPack] = useState<string | null>(null)
  const { data: templates, isLoading } = useTemplates(open)
  const { data: packTemplates } = usePackTemplates(open)
  const rename = useRenameTemplate()
  const term = search.trim().toLowerCase()
  const matches = (name: string, packName = '') => !term || `${name} ${packName}`.toLowerCase().includes(term)
  // A pack template's key is `pack.template`; the filter lists the packs that have one.
  const packOf = (template: PackTemplateDto) => template.template.split('.')[0]
  const packs = useMemo(
    () => [...new Map((packTemplates ?? []).map((p) => [packOf(p), p.packName])).entries()].map(([value, label]) => ({ value, label })),
    [packTemplates],
  )
  const shownPack = packTemplates?.filter((p) => (!pack || packOf(p) === pack) && matches(p.name, p.packName))
  const shownOwn = pack ? [] : templates?.filter((p) => matches(p.name))
  const remove = useDeleteTemplate()

  function choose(template: UserTemplateDto | PackTemplateDto | null) {
    // The name follows the template until the user types one.
    const name = form.getFieldValue('name') as string | undefined
    if (!name || name === chosen?.name) form.setFieldsValue({ name: template?.name ?? '' })
    setChosen(template)
  }

  async function submitRename(name: string) {
    if (!renaming) return
    try {
      await rename.mutateAsync({ id: renaming.id, name })
      setRenaming(null)
    } catch (err) {
      message.error(toErrorMessage(err, t('whiteboards.templates.saveError')))
    }
  }

  function confirmDelete(template: UserTemplateDto) {
    modal.confirm({
      title: t('whiteboards.templates.deleteConfirm'),
      content: template.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(template.id)
          if (chosen && 'id' in chosen && chosen.id === template.id) choose(null)
        } catch (err) {
          message.error(toErrorMessage(err, t('whiteboards.templates.deleteError')))
        }
      },
    })
  }

  const picture = (icon: ReactNode) => (
    <div className="flex h-20 items-center justify-center overflow-hidden rounded text-2xl" style={{ background: token.colorFillTertiary, color: token.colorTextTertiary }}>
      {icon}
    </div>
  )

  const card = (key: string, selected: boolean, onClick: () => void, icon: ReactNode, label: string, extra?: ReactNode, note?: string) => (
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
      {picture(icon)}
      <div className="flex items-start gap-1">
        <span className="line-clamp-2 min-w-0 flex-1 text-sm" title={label}>{label}</span>
        {extra}
      </div>
      {note && <Typography.Text type="secondary" className="truncate text-xs" title={note}>{note}</Typography.Text>}
    </div>
  )

  const heading = (text: string) => (
    <Typography.Text type="secondary" className="col-span-full text-xs uppercase tracking-wide">{text}</Typography.Text>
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
        setSearch('')
        setPack(null)
        form.resetFields()
      }}
      destroyOnHidden
    >
      <div className="mb-3 flex gap-2">
        <Input.Search allowClear placeholder={t('whiteboards.templates.search')} onChange={(e) => setSearch(e.target.value)} />
        <Select
          allowClear
          className="w-56 shrink-0"
          placeholder={t('whiteboards.templates.allPacks')}
          options={packs}
          value={pack}
          onChange={(value) => setPack(value ?? null)}
        />
      </div>
      <div role="radiogroup" aria-label={t('whiteboards.templates.title')} className="mb-4 grid max-h-[50vh] grid-cols-2 gap-3 overflow-y-auto sm:grid-cols-4">
        {heading(t('whiteboards.templates.system'))}
        {card('blank', chosen === null, () => choose(null), <FileOutlined />, t('whiteboards.templates.blank'))}
        {shownPack?.map((template) =>
          card(template.template, chosen === template, () => choose(template), <TemplatePreview template={template} />, template.name, undefined, template.packName),
        )}
        {shownPack?.length === 0 && (
          <Typography.Text type="secondary" className="col-span-full text-xs">{t('whiteboards.templates.noMatch')}</Typography.Text>
        )}
        {!pack && heading(t('whiteboards.templates.own'))}
        {isLoading && <Spin className="self-center" />}
        {shownOwn?.map((template) =>
          card(
            template.id,
            chosen === template,
            () => choose(template),
            <TemplatePreview template={template} />,
            template.name,
            <span onClick={(e) => e.stopPropagation()}>
              <Dropdown
                trigger={['click']}
                menu={{
                  items: [
                    { key: 'rename', label: t('whiteboards.boards.rename'), onClick: () => setRenaming(template) },
                    { type: 'divider' as const },
                    { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(template) },
                  ],
                }}
              >
                <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('whiteboards.boards.moreActions', { name: template.name })} />
              </Dropdown>
            </span>,
          ),
        )}
        {!pack && !term && templates?.length === 0 && (
          <Typography.Text type="secondary" className="col-span-full text-xs">{t('whiteboards.templates.ownHint')}</Typography.Text>
        )}
      </div>
      <Form form={form} layout="vertical" onFinish={({ name }) => onSubmit(name.trim(), chosen && 'id' in chosen ? chosen.id : undefined, chosen && 'template' in chosen ? chosen.template : undefined)}>
        <Form.Item
          name="name"
          label={t('whiteboards.boards.name')}
          rules={[{ required: true, whitespace: true, message: t('whiteboards.boards.nameRequired') }, { max: 100 }]}
        >
          <Input autoFocus maxLength={100} />
        </Form.Item>
      </Form>
      <BoardNameModal
        open={renaming !== null}
        title={t('whiteboards.templates.rename')}
        initialName={renaming?.name}
        saving={rename.isPending}
        onSubmit={(name) => void submitRename(name)}
        onClose={() => setRenaming(null)}
      />
    </Modal>
  )
}

/** A template's document drawn small; an icon when it is empty. */
function TemplatePreview({ template }: { template: { document: UserTemplateDto['document'] } }) {
  const { token } = theme.useToken()
  const { isDark } = usePreferences()
  const src = useMemo(() => {
    const canvas = documentPicture(template.document, {
      color: (c) => boardColor(c, isDark),
      fontFamily: token.fontFamily,
      onChange: () => {},
      onStateChange: () => {},
      onEditText: () => {},
      onEditTitle: () => {},
    })
    return canvas?.toDataURL('image/png') ?? null
  }, [template.document, isDark, token.fontFamily])
  return src ? <img src={src} alt="" className="h-full w-full object-contain" /> : <AppstoreOutlined />
}
