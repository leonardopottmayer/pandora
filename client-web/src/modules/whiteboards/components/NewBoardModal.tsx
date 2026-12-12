import { useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Form, Input, Modal, Select, Spin, Typography, theme } from 'antd'
import { EllipsisOutlined, FileOutlined } from '@ant-design/icons'
import { toErrorMessage } from '@/lib/api/envelope'
import { TEMPLATE_CATEGORIES, type PackTemplateDto, type TemplateCategory, type UserTemplateDto } from '../models'
import { useDeleteTemplate, usePackTemplates, useRenameTemplate, useTemplates } from '../hooks/useWhiteboards'
import { BoardNameModal } from './BoardNameModal'
import { TemplatePreview } from './TemplatePreview'

/** A gallery section: the user's own templates, or a category of the packs' ones. */
type Section = 'own' | TemplateCategory | 'other'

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
  const [section, setSection] = useState<Section>('flows')
  const { data: templates, isLoading } = useTemplates(open)
  const { data: packTemplates } = usePackTemplates(open)
  const rename = useRenameTemplate()
  const term = search.trim().toLowerCase()
  const matches = (name: string, packName = '') => !term || `${name} ${packName}`.toLowerCase().includes(term)
  // While searching, every category; otherwise the one picked on the left.
  const inSection = (p: PackTemplateDto) => (p.category ?? 'other') === section
  const shownPack = term ? packTemplates?.filter((p) => matches(p.name, p.packName)) : section === 'own' ? [] : packTemplates?.filter(inSection)
  const shownOwn = term ? templates?.filter((p) => matches(p.name)) : section === 'own' ? templates : []
  const sections = useMemo(() => {
    const count = (key: Section) => (packTemplates ?? []).filter((p) => (p.category ?? 'other') === key).length
    const list: { key: Section; label: string; count: number }[] = [{ key: 'own', label: t('whiteboards.templates.own'), count: templates?.length ?? 0 }]
    for (const key of [...TEMPLATE_CATEGORIES, 'other'] as const) {
      const n = count(key)
      if (n || key !== 'other') list.push({ key, label: t(`whiteboards.templates.categories.${key}`), count: n })
    }
    return list
  }, [packTemplates, templates, t])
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
      width={880}
      title={t('whiteboards.boards.new')}
      okText={t('whiteboards.templates.create')}
      cancelText={t('common.cancel')}
      confirmLoading={saving}
      onOk={() => form.submit()}
      onCancel={onClose}
      afterClose={() => {
        setChosen(null)
        setSearch('')
        setSection('flows')
        form.resetFields()
      }}
      destroyOnHidden
    >
      <div className="mb-3 flex gap-2">
        <Input.Search allowClear placeholder={t('whiteboards.templates.search')} onChange={(e) => setSearch(e.target.value)} />
        <Select
          className="w-48 shrink-0 sm:!hidden"
          value={section}
          onChange={setSection}
          disabled={!!term}
          options={sections.map((s) => ({ value: s.key, label: `${s.label} (${s.count})` }))}
        />
      </div>
      <div className="mb-4 flex gap-3">
        <nav aria-label={t('whiteboards.templates.title')} className="hidden w-48 shrink-0 flex-col gap-0.5 sm:flex">
          {sections.map((s) => {
            const active = !term && section === s.key
            return (
              <button
                key={s.key}
                type="button"
                onClick={() => {
                  setSection(s.key)
                  setSearch('')
                }}
                aria-current={active ? 'true' : undefined}
                className="flex items-center justify-between gap-2 rounded px-2 py-1.5 text-left text-sm"
                style={{ background: active ? token.colorPrimaryBg : undefined, color: active ? token.colorPrimary : token.colorText, border: 0, cursor: 'pointer' }}
              >
                <span className="truncate">{s.label}</span>
                <span className="text-xs" style={{ color: token.colorTextTertiary }}>{s.count}</span>
              </button>
            )
          })}
        </nav>
        <div role="radiogroup" aria-label={t('whiteboards.templates.title')} className="grid max-h-[55vh] min-w-0 flex-1 grid-cols-2 content-start gap-3 overflow-y-auto sm:grid-cols-3">
          {heading(term ? t('whiteboards.templates.results') : sections.find((s) => s.key === section)?.label ?? '')}
          {card('blank', chosen === null, () => choose(null), <FileOutlined />, t('whiteboards.templates.blank'))}
          {shownPack?.map((template) =>
            card(template.template, chosen === template, () => choose(template), <TemplatePreview document={template.document} />, template.name, undefined, template.packName),
          )}
          {isLoading && <Spin className="self-center" />}
          {shownOwn?.map((template) =>
            card(
              template.id,
              chosen === template,
              () => choose(template),
              <TemplatePreview document={template.document} />,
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
          {term && !shownPack?.length && !shownOwn?.length && (
            <Typography.Text type="secondary" className="col-span-full text-xs">{t('whiteboards.templates.noMatch')}</Typography.Text>
          )}
          {!term && section === 'own' && templates?.length === 0 && (
            <Typography.Text type="secondary" className="col-span-full text-xs">{t('whiteboards.templates.ownHint')}</Typography.Text>
          )}
        </div>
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
