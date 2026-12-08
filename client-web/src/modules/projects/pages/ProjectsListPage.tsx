import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Dropdown, Switch, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProjectDto } from '../models'
import { useDeleteProject, useProjectList, useSetProjectArchived } from '../hooks/useProjects'
import { ProjectFormModal } from '../components/ProjectFormModal'

export function ProjectsListPage() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const [archived, setArchived] = useState(false)
  const [modalOpen, setModalOpen] = useState(false)
  const [editing, setEditing] = useState<ProjectDto | null>(null)
  const { data, isLoading } = useProjectList(archived)
  const archive = useSetProjectArchived()
  const remove = useDeleteProject()

  function openForm(project: ProjectDto | null) {
    setEditing(project)
    setModalOpen(true)
  }

  async function toggleArchived(project: ProjectDto) {
    try {
      await archive.mutateAsync({ key: project.key, archived: !project.archivedAt })
      message.success(project.archivedAt ? t('projects.projects.unarchived') : t('projects.projects.archived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.projects.saveError')))
    }
  }

  function confirmDelete(project: ProjectDto) {
    modal.confirm({
      title: t('projects.projects.deleteConfirm'),
      content: `${project.key} · ${project.name}`,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(project.key)
          message.success(t('projects.projects.deleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('projects.projects.deleteError')))
        }
      },
    })
  }

  const columns: ColumnsType<ProjectDto> = [
    {
      title: t('projects.projects.project'),
      dataIndex: 'name',
      render: (name: string, project) => (
        <div className="flex min-w-0 flex-col">
          <span className="flex flex-wrap items-center gap-2">
            <Link to={`/projects/${project.key}`} style={project.archivedAt ? { color: token.colorTextTertiary } : undefined}>
              {name}
            </Link>
            {project.archivedAt && <Tag>{t('projects.projects.archivedStatus')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {[project.key, t(`projects.templates.${project.template}`), project.description].filter(Boolean).join(' · ')}
          </Typography.Text>
        </div>
      ),
    },
    {
      title: t('projects.projects.role'),
      dataIndex: 'role',
      width: 120,
      responsive: ['md'],
      render: (role: string) => t(`projects.roles.${role}`),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, project) =>
        project.role === 'admin' && (
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => openForm(project) },
                {
                  key: 'archive',
                  label: project.archivedAt ? t('projects.projects.unarchive') : t('projects.projects.archive'),
                  onClick: () => void toggleArchived(project),
                },
                { type: 'divider' as const },
                { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(project) },
              ],
            }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('projects.projects.moreActions', { name: project.name })} />
          </Dropdown>
        ),
    },
  ]

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.projects')} description={t('projects.projects.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
          {t('projects.projects.new')}
        </Button>
      </div>

      <SettingsSection
        extra={
          <label className="flex cursor-pointer items-center gap-2 text-sm" style={{ color: token.colorTextSecondary }}>
            <Switch size="small" checked={archived} onChange={setArchived} />
            {t('projects.projects.showArchived')}
          </label>
        }
      >
        <Table
          rowKey="id"
          loading={isLoading}
          dataSource={data ?? []}
          columns={columns}
          pagination={false}
          size="middle"
          locale={{ emptyText: t('projects.projects.empty') }}
        />
      </SettingsSection>

      <ProjectFormModal open={modalOpen} project={editing} onClose={() => setModalOpen(false)} />
    </div>
  )
}
