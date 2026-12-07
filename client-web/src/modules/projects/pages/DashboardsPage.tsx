import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Empty, Form, Input, Menu, Modal, Result, Skeleton, Space, Switch, Tag, Typography, theme } from 'antd'
import { CopyOutlined, DeleteOutlined, EditOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import type { DashboardDto, DashboardWidget, ProjectDetailDto, SavedQueryDto } from '../models'
import { useItems, useProject } from '../hooks/useProjects'
import { useSavedQueries } from '../hooks/useQueries'
import { useCreateDashboard, useDashboard, useDashboards, useDeleteDashboard, useDuplicateDashboard, useUpdateDashboard } from '../hooks/useReports'
import { defaultConfig, placeNew } from '../lib/reports'
import { ProjectViews } from '../components/ProjectViews'
import { ItemDrawer } from '../components/ItemDrawer'
import { DashboardGrid } from '../components/reports/DashboardGrid'
import { WidgetEditor } from '../components/reports/WidgetEditor'

/** `projects/:key/dashboards[/:dashboardId]`: my dashboards and the shared ones on the left, the open one on the right. */
export function DashboardsPage() {
  const { key = '', dashboardId } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const openKey = params.get('item')
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: list = [] } = useDashboards(key)
  const { data: saved = [] } = useSavedQueries(key)
  const { data: items = [] } = useItems(key)
  const [creating, setCreating] = useState(false)

  const openItem = (itemKey: string | null) =>
    setParams((p) => {
      if (itemKey) p.set('item', itemKey)
      else p.delete('item')
      return p
    })

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />
  const group = (mine: boolean) => list.filter((d) => d.isMine === mine).map((d) => ({ key: d.id, label: d.name }))

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <PageHeading title={detail.project.name} description={t('projects.dashboards.subtitle')} />
        <ProjectViews projectKey={key} current="dashboards" />
      </div>

      <div className="flex flex-col gap-6 lg:flex-row lg:items-start">
        <div
          className="flex shrink-0 flex-col gap-2 overflow-hidden rounded-xl p-2 lg:w-60"
          style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
        >
          <Button icon={<PlusOutlined />} onClick={() => setCreating(true)}>
            {t('projects.dashboards.new')}
          </Button>
          {list.length === 0 ? (
            <Typography.Text type="secondary" className="p-2 text-xs">{t('projects.dashboards.none')}</Typography.Text>
          ) : (
            <Menu
              mode="inline"
              className="border-0"
              style={{ borderInlineEnd: 0 }}
              selectedKeys={dashboardId ? [dashboardId] : []}
              onClick={({ key: id }) => navigate(`/projects/${key}/dashboards/${id}`)}
              items={[
                { type: 'group', key: 'mine', label: t('projects.dashboards.mine'), children: group(true) },
                ...(list.some((d) => !d.isMine) ? [{ type: 'group' as const, key: 'shared', label: t('projects.dashboards.shared'), children: group(false) }] : []),
              ]}
            />
          )}
        </div>
        <div className="min-w-0 flex-1">
          {dashboardId ? (
            <DashboardPanel key={dashboardId} projectKey={key} id={dashboardId} detail={detail} saved={saved} onOpen={openItem} />
          ) : (
            <Empty description={t('projects.dashboards.pick')} />
          )}
        </div>
      </div>

      {creating && <CreateModal projectKey={key} onClose={() => setCreating(false)} />}
      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => openItem(null)} onOpen={openItem} />
    </div>
  )
}

function CreateModal({ projectKey, onClose }: { projectKey: string; onClose: () => void }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const create = useCreateDashboard(projectKey)
  const [name, setName] = useState('')
  const submit = () =>
    create.mutate(
      { name: name.trim(), isShared: false, widgets: [] },
      {
        onSuccess: (d) => {
          onClose()
          navigate(`/projects/${projectKey}/dashboards/${d.id}?edit=1`)
        },
        onError: (err) => message.error(toErrorMessage(err, t('projects.dashboards.saveError'))),
      },
    )
  return (
    <Modal open title={t('projects.dashboards.new')} okButtonProps={{ disabled: !name.trim() }} confirmLoading={create.isPending} onOk={submit} onCancel={onClose}>
      <Form layout="vertical">
        <Form.Item label={t('projects.dashboards.name')}>
          <Input autoFocus maxLength={100} value={name} onChange={(e) => setName(e.target.value)} onPressEnter={submit} />
        </Form.Item>
      </Form>
    </Modal>
  )
}

interface PanelProps {
  projectKey: string
  id: string
  detail: ProjectDetailDto
  saved: SavedQueryDto[]
  onOpen: (itemKey: string) => void
}

function DashboardPanel({ projectKey, id, detail, saved, onOpen }: PanelProps) {
  const { t } = useTranslation()
  const [params, setParams] = useSearchParams()
  const { data, isLoading, isError } = useDashboard(projectKey, id)
  if (isError) return <Result status="404" title={t('projects.dashboards.notFound')} />
  if (isLoading || !data) return <Skeleton active />
  const editing = data.isMine && params.get('edit') === '1'
  const setEditing = (on: boolean) =>
    setParams((p) => {
      if (on) p.set('edit', '1')
      else p.delete('edit')
      return p
    })
  return editing ? (
    <DashboardEditor projectKey={projectKey} dashboard={data} detail={detail} saved={saved} onDone={() => setEditing(false)} />
  ) : (
    <DashboardView projectKey={projectKey} dashboard={data} saved={saved} onEdit={() => setEditing(true)} onOpen={onOpen} />
  )
}

function DashboardView({ projectKey, dashboard, saved, onEdit, onOpen }: {
  projectKey: string
  dashboard: DashboardDto
  saved: SavedQueryDto[]
  onEdit: () => void
  onOpen: (itemKey: string) => void
}) {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const duplicate = useDuplicateDashboard(projectKey)
  const remove = useDeleteDashboard(projectKey)

  const copy = () =>
    duplicate.mutate(dashboard.id, {
      onSuccess: (d) => navigate(`/projects/${projectKey}/dashboards/${d.id}`),
      onError: (err) => message.error(toErrorMessage(err, t('projects.dashboards.saveError'))),
    })
  const confirmDelete = () =>
    modal.confirm({
      title: t('projects.dashboards.deleteTitle', { name: dashboard.name }),
      content: t('projects.dashboards.deleteText'),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      onOk: () =>
        remove.mutateAsync(dashboard.id).then(
          () => navigate(`/projects/${projectKey}/dashboards`),
          (err) => message.error(toErrorMessage(err, t('projects.dashboards.deleteError'))),
        ),
    })

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Space>
          <Typography.Title level={4} className="!m-0">{dashboard.name}</Typography.Title>
          {dashboard.isShared && <Tag>{t('projects.dashboards.sharedTag')}</Tag>}
        </Space>
        <Space wrap>
          {dashboard.isMine && (
            <Button type="primary" icon={<EditOutlined />} onClick={onEdit}>
              {t('common.edit')}
            </Button>
          )}
          <Button icon={<CopyOutlined />} loading={duplicate.isPending} onClick={copy}>
            {t('projects.dashboards.duplicate')}
          </Button>
          {dashboard.isMine && (
            <Button danger icon={<DeleteOutlined />} onClick={confirmDelete}>
              {t('common.delete')}
            </Button>
          )}
        </Space>
      </div>
      {dashboard.widgets.length === 0 ? (
        <Empty description={dashboard.isMine ? t('projects.dashboards.emptyMine') : t('projects.dashboards.empty')} />
      ) : (
        <DashboardGrid projectKey={projectKey} saved={saved} widgets={dashboard.widgets} onOpen={onOpen} />
      )}
    </div>
  )
}

function DashboardEditor({ projectKey, dashboard, detail, saved, onDone }: {
  projectKey: string
  dashboard: DashboardDto
  detail: ProjectDetailDto
  saved: SavedQueryDto[]
  onDone: () => void
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const update = useUpdateDashboard(projectKey)
  const [name, setName] = useState(dashboard.name)
  const [isShared, setShared] = useState(dashboard.isShared)
  const [widgets, setWidgets] = useState(dashboard.widgets)
  // The widget in the editor: its index, or -1 for a new one.
  const [editing, setEditing] = useState<number | null>(null)

  const blank = (): DashboardWidget => ({ id: '', kind: 'burndown', title: null, config: defaultConfig('burndown'), ...placeNew(widgets, 6, 4) })
  const save = () =>
    update.mutate(
      { id: dashboard.id, body: { name: name.trim(), isShared, widgets } },
      { onSuccess: onDone, onError: (err) => message.error(toErrorMessage(err, t('projects.dashboards.saveError'))) },
    )

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Space wrap>
          <Input aria-label={t('projects.dashboards.name')} maxLength={100} value={name} onChange={(e) => setName(e.target.value)} className="w-64" />
          <Space>
            <Switch checked={isShared} onChange={setShared} />
            <Typography.Text>{t('projects.dashboards.shareWithProject')}</Typography.Text>
          </Space>
        </Space>
        <Space wrap>
          <Button icon={<PlusOutlined />} onClick={() => setEditing(-1)}>
            {t('projects.dashboards.addWidget')}
          </Button>
          <Button onClick={onDone}>{t('common.cancel')}</Button>
          <Button type="primary" disabled={!name.trim()} loading={update.isPending} onClick={save}>
            {t('common.save')}
          </Button>
        </Space>
      </div>
      {widgets.length === 0 ? (
        <Empty description={t('projects.dashboards.emptyMine')} />
      ) : (
        <DashboardGrid projectKey={projectKey} saved={saved} widgets={widgets} onChange={setWidgets} onEdit={setEditing} />
      )}
      {editing !== null && (
        <WidgetEditor
          projectKey={projectKey}
          detail={detail}
          saved={saved}
          widget={editing === -1 ? blank() : widgets[editing]}
          onClose={() => setEditing(null)}
          onSave={(w) => {
            setWidgets(editing === -1 ? [...widgets, w] : widgets.map((x, i) => (i === editing ? w : x)))
            setEditing(null)
          }}
        />
      )}
    </div>
  )
}
