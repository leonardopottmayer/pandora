import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Form, Input, Modal, Result, Skeleton, Table, Tabs, Tag, Typography } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { ArrowLeftOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { BacklogLevelDto, ItemTypeDto, ProjectDetailDto } from '../models'
import { useCreateLevel, useDeleteLevel, useDeleteType, useOrderLevels, useOrderTypes, useProject, useRenameLevel } from '../hooks/useProjects'
import { moveId } from '../lib/process'
import { ItemTypeMark } from '../components/ProcessMarks'
import { RowMenu } from '../components/process/RowMenu'
import { useProcessActions } from '../components/process/useProcessActions'
import { TypeEditorDrawer } from '../components/process/TypeEditorDrawer'
import { FieldsTab } from '../components/process/FieldsTab'
import { IterationsTab } from '../components/process/IterationsTab'
import { AreasTab } from '../components/process/AreasTab'
import { ReleasesTab } from '../components/process/ReleasesTab'

const byPosition = <T extends { position: number }>(list: T[]) => [...list].sort((a, b) => a.position - b.position)

/** A project's process, for its admins: item types and their workflows, custom fields, backlog levels, iterations, areas and releases. */
export function ProcessSettingsPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const [params] = useSearchParams()
  const { data: detail, isLoading, isError } = useProject(key)

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />
  if (detail.project.role !== 'admin') return <Result status="403" title={t('projects.process.adminOnly')} extra={<Link to={`/projects/${key}`}>{detail.project.name}</Link>} />

  return (
    <div className="flex max-w-4xl flex-col gap-6">
      <div className="flex flex-col gap-2">
        <Link to={`/projects/${key}`} className="w-fit text-sm">
          <ArrowLeftOutlined /> {detail.project.name}
        </Link>
        <PageHeading title={t('projects.process.title')} description={t('projects.process.subtitle')} />
      </div>
      <Tabs
        defaultActiveKey={params.get('tab') ?? undefined}
        items={[
          { key: 'types', label: t('projects.process.types'), children: <TypesTab detail={detail} /> },
          { key: 'fields', label: t('projects.process.fields'), children: <FieldsTab detail={detail} /> },
          { key: 'levels', label: t('projects.process.levels'), children: <LevelsTab detail={detail} /> },
          { key: 'iterations', label: t('projects.process.iterations'), children: <IterationsTab detail={detail} /> },
          { key: 'areas', label: t('projects.areas.tab'), children: <AreasTab detail={detail} /> },
          { key: 'releases', label: t('projects.releases.tab'), children: <ReleasesTab detail={detail} /> },
        ]}
      />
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
