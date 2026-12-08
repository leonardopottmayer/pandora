import { useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Form, Input, Modal, Result, Skeleton, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { ArrowLeftOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { BacklogLevelDto, ItemTypeDto, ProjectDetailDto } from '../models'
import { toErrorMessage } from '@/lib/api/envelope'
import {
  useCreateLevel,
  useDeleteLevel,
  useDeleteProject,
  useDeleteType,
  useOrderLevels,
  useOrderTypes,
  useProject,
  useRenameLevel,
  useSetProjectArchived,
} from '../hooks/useProjects'
import { moveId } from '../lib/process'
import { ItemTypeMark } from '../components/ProcessMarks'
import { RowMenu } from '../components/process/RowMenu'
import { useProcessActions } from '../components/process/useProcessActions'
import { TypeEditorDrawer } from '../components/process/TypeEditorDrawer'
import { FieldsTab } from '../components/process/FieldsTab'
import { AreasTab } from '../components/process/AreasTab'
import { ProjectFormModal } from '../components/ProjectFormModal'
import { ProjectPicker } from '../components/ProjectPicker'

const byPosition = <T extends { position: number }>(list: T[]) => [...list].sort((a, b) => a.position - b.position)

type Section = 'types' | 'fields' | 'levels' | 'areas'

/** `projects/:key/settings`: one card per part of the project, each saying what it is; `settings/:section` opens one. Admins only. */
export function SettingsPage() {
  const { key = '', section } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const { message, modal } = App.useApp()
  const { data: detail, isLoading, isError } = useProject(key)
  const archive = useSetProjectArchived()
  const remove = useDeleteProject()
  const [editing, setEditing] = useState(false)

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />
  if (detail.project.role !== 'admin') return <Result status="403" title={t('projects.process.adminOnly')} extra={<Link to={`/projects/${key}`}>{detail.project.name}</Link>} />

  const sections: Record<Section, ReactNode> = {
    types: <TypesTab detail={detail} />,
    fields: <FieldsTab detail={detail} />,
    levels: <LevelsTab detail={detail} />,
    areas: <AreasTab detail={detail} />,
  }

  if (section && section in sections) {
    const s = section as Section
    return (
      <div className="flex max-w-4xl flex-col gap-6">
        <div className="flex flex-col gap-2">
          <Link to={`/projects/${key}/settings`} className="w-fit text-sm">
            <ArrowLeftOutlined /> {t('projects.settingsHub.back')}
          </Link>
          <div className="flex flex-wrap items-start justify-between gap-3">
            <PageHeading title={t(`projects.settingsHub.${s}`)} description={t(`projects.settingsHub.${s}Hint`)} />
            <ProjectPicker />
          </div>
        </div>
        {sections[s]}
      </div>
    )
  }

  const project = detail.project
  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }
  const card = (title: string, hint: string, sample: ReactNode, action: ReactNode) => (
    <div className="flex flex-col gap-3 rounded-xl p-4" style={panel}>
      <div className="flex flex-col gap-1">
        <Typography.Text strong>{title}</Typography.Text>
        <Typography.Text type="secondary" className="text-sm">{hint}</Typography.Text>
      </div>
      <div className="flex min-h-6 flex-wrap items-center gap-1.5 text-sm">{sample}</div>
      <div className="mt-auto">{action}</div>
    </div>
  )
  const open = (s: Section) => <Button onClick={() => navigate(`/projects/${key}/settings/${s}`)}>{t('projects.settingsHub.' + s)}</Button>
  const chips = (names: string[]) => names.map((n) => <Tag key={n} className="m-0">{n}</Tag>)

  async function toggleArchived() {
    try {
      await archive.mutateAsync({ key: project.key, archived: !project.archivedAt })
      message.success(project.archivedAt ? t('projects.projects.unarchived') : t('projects.projects.archived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.projects.saveError')))
    }
  }

  function confirmDelete() {
    modal.confirm({
      title: t('projects.projects.deleteConfirm'),
      content: project.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(project.key)
          message.success(t('projects.projects.deleted'))
          navigate('/projects', { replace: true })
        } catch (err) {
          message.error(toErrorMessage(err, t('projects.projects.deleteError')))
        }
      },
    })
  }

  return (
    <div className="flex max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('projects.nav.settings')} description={t('projects.settingsHub.subtitle')} />
        <ProjectPicker />
      </div>
      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3">
        {card(
          t('projects.settingsHub.project'),
          t('projects.settingsHub.projectHint'),
          <span>{project.name} · {project.key}</span>,
          <Button onClick={() => setEditing(true)}>{t('projects.settingsHub.projectEdit')}</Button>,
        )}
        {card(
          t('projects.settingsHub.types'),
          t('projects.settingsHub.typesHint'),
          byPosition(detail.types).map((x) => (
            <span key={x.id} className="flex items-center gap-1">
              <ItemTypeMark type={x} />
              {x.name}
            </span>
          )),
          open('types'),
        )}
        {card(t('projects.settingsHub.fields'), t('projects.settingsHub.fieldsHint'), chips(detail.fields.map((f) => f.name)), open('fields'))}
        {card(t('projects.settingsHub.levels'), t('projects.settingsHub.levelsHint'), byPosition(detail.levels).map((l) => l.name).join(' › '), open('levels'))}
        {card(t('projects.settingsHub.areas'), t('projects.settingsHub.areasHint'), null, open('areas'))}
        {card(
          t('projects.settingsHub.board'),
          t('projects.settingsHub.boardHint'),
          null,
          <Button onClick={() => navigate(`/projects/${key}/boards`)}>{t('projects.settingsHub.boardOpen')}</Button>,
        )}
      </div>

      <div className="flex flex-col gap-3 rounded-xl p-4" style={{ ...panel, borderColor: token.colorErrorBorder }}>
        <Typography.Text strong>{t('projects.settingsHub.danger')}</Typography.Text>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Typography.Text type="secondary" className="text-sm">{t('projects.settingsHub.archiveHint')}</Typography.Text>
          <Button loading={archive.isPending} onClick={() => void toggleArchived()}>
            {t(project.archivedAt ? 'projects.settingsHub.unarchive' : 'projects.settingsHub.archive')}
          </Button>
        </div>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Typography.Text type="secondary" className="text-sm">{t('projects.settingsHub.deleteHint')}</Typography.Text>
          <Button danger onClick={confirmDelete}>{t('projects.settingsHub.delete')}</Button>
        </div>
      </div>

      <ProjectFormModal open={editing} project={project} onClose={() => setEditing(false)} />
    </div>
  )
}

function TypesTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete, moveItems } = useProcessActions()
  const [editing, setEditing] = useState<string | 'new' | null>(null)
  const order = useOrderTypes()
  const remove = useDeleteType()
  const key = detail.project.key
  const types = byPosition(detail.types)
  const levels = new Map(detail.levels.map((l) => [l.id, l.name]))
  const names = new Map(detail.types.map((x) => [x.id, x.name]))

  const columns: ColumnsType<ItemTypeDto> = [
    {
      title: t('projects.process.type'),
      key: 'name',
      render: (_, type) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex items-center gap-2">
            <ItemTypeMark type={type} />
            <span className="truncate">{type.name}</span>
            {!type.isEnabled && <Tag>{t('projects.process.disabled')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[levels.get(type.backlogLevelId), type.allowedParentTypeIds.map((id) => names.get(id)).filter(Boolean).join(', ')]
              .filter(Boolean)
              .join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, type, index) => (
        <RowMenu
          label={t('projects.process.moreActions', { name: type.name })}
          items={[
            { key: 'edit', label: t('common.edit'), onClick: () => setEditing(type.id) },
            ...moveItems(index, types.length, (delta) =>
              run(() => order.mutateAsync({ key, ids: moveId(types.map((x) => x.id), index, delta) })),
            ),
            { type: 'divider' },
            {
              key: 'delete',
              danger: true,
              label: t('common.delete'),
              onClick: () =>
                confirmDelete(t('projects.process.deleteType'), type.name, () => remove.mutateAsync({ key, id: type.id })),
            },
          ]}
        />
      ),
    },
  ]

  return (
    <SettingsSection
      extra={
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing('new')}>
          {t('projects.process.newType')}
        </Button>
      }
    >
      <Table
        rowKey="id"
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        dataSource={types}
        columns={columns}
        onRow={(type) => ({ onClick: () => setEditing(type.id), className: 'cursor-pointer' })}
      />
      <TypeEditorDrawer detail={detail} typeId={editing} onClose={() => setEditing(null)} onCreated={setEditing} />
    </SettingsSection>
  )
}

function LevelsTab({ detail }: { detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { run, confirmDelete, moveItems } = useProcessActions()
  const [naming, setNaming] = useState<BacklogLevelDto | 'new' | null>(null)
  const [form] = Form.useForm<{ name: string }>()
  const create = useCreateLevel()
  const rename = useRenameLevel()
  const order = useOrderLevels()
  const remove = useDeleteLevel()
  const key = detail.project.key
  const levels = byPosition(detail.levels)
  const portfolio = levels.filter((l) => l.kind === 'portfolio')

  async function save({ name }: { name: string }) {
    const ok =
      naming === 'new'
        ? await run(() => create.mutateAsync({ key, name: name.trim() }), t('projects.process.saved'))
        : await run(() => rename.mutateAsync({ key, id: (naming as BacklogLevelDto).id, name: name.trim() }), t('projects.process.saved'))
    if (ok) setNaming(null)
  }

  const columns: ColumnsType<BacklogLevelDto> = [
    {
      key: 'name',
      render: (_, level) => (
        <div className="flex min-w-0 flex-col">
          <span className="truncate">{level.name}</span>
          <Typography.Text type="secondary" className="text-xs">{t(`projects.levelKinds.${level.kind}`, { defaultValue: level.kind })}</Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, level) => {
        // Only portfolio levels change; the requirement and task levels are fixed.
        const index = portfolio.indexOf(level)
        if (index < 0) return null
        return (
          <RowMenu
            label={t('projects.process.moreActions', { name: level.name })}
            items={[
              { key: 'rename', label: t('projects.process.rename'), onClick: () => setNaming(level) },
              ...moveItems(index, portfolio.length, (delta) =>
                run(() => order.mutateAsync({ key, ids: moveId(portfolio.map((l) => l.id), index, delta) })),
              ),
              { type: 'divider' },
              {
                key: 'delete',
                danger: true,
                label: t('common.delete'),
                onClick: () => confirmDelete(t('projects.process.deleteLevel'), level.name, () => remove.mutateAsync({ key, id: level.id })),
              },
            ]}
          />
        )
      },
    },
  ]

  return (
    <SettingsSection
      extra={
        <Button icon={<PlusOutlined />} onClick={() => setNaming('new')}>
          {t('projects.process.newLevel')}
        </Button>
      }
    >
      <Table
        rowKey="id"
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        dataSource={levels}
        columns={columns}
        onRow={(level) => (level.kind === 'portfolio' ? { onClick: () => setNaming(level), className: 'cursor-pointer' } : {})}
      />
      <Modal
        open={!!naming}
        title={naming === 'new' ? t('projects.process.newLevel') : t('projects.process.renameLevel')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={create.isPending || rename.isPending}
        onOk={() => form.submit()}
        onCancel={() => setNaming(null)}
        destroyOnHidden
      >
        <Typography.Paragraph type="secondary">{t('projects.process.levelHint')}</Typography.Paragraph>
        <Form form={form} layout="vertical" onFinish={save} initialValues={{ name: naming && naming !== 'new' ? naming.name : '' }}>
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
        </Form>
      </Modal>
    </SettingsSection>
  )
}
