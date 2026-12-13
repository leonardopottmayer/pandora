import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Input, Result, Select, Skeleton, Space, Switch, theme } from 'antd'
import { EditOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import type { ProjectDetailDto } from '../models'
import { useCreateItem, useProject } from '../hooks/useProjects'
import { useBacklog, useIterations } from '../hooks/usePlanning'
import { ItemsModeSwitch } from '../components/ItemsModeSwitch'
import { useOpenItem } from '../hooks/useOpenItem'
import { BacklogList } from '../components/BacklogList'
import { ItemTypeMark } from '../components/ProcessMarks'
import { BulkEditDrawer } from '../components/BulkEditDrawer'
import { ProjectPicker } from '../components/ProjectPicker'

/** A backlog level's items by rank: `projects/:key/backlog` opens the requirement level. */
export function BacklogPage() {
  const { key = '', levelId } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [showCompleted, setShowCompleted] = useState(false)
  const [selected, setSelected] = useState<string[]>([])
  const [bulkOpen, setBulkOpen] = useState(false)
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: backlog, isLoading: backlogLoading } = useBacklog(key, levelId, showCompleted)
  const { data: iterations = [] } = useIterations(key)

  const openItem = useOpenItem()

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />

  const levels = [...detail.levels].sort((a, b) => a.position - b.position)
  if (!levelId) {
    const landing = levels.find((l) => l.kind === 'requirement') ?? levels[0]
    if (landing) return <Navigate replace to={`/projects/${key}/backlog/${landing.id}`} />
  }
  const rows = backlog?.items ?? []

  return (
    <div className="flex flex-col gap-6 lg:h-[calc(100dvh-112px)]">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <div className="flex flex-col gap-3">
          <PageHeading title={t('projects.nav.items')} description={t('projects.nav.itemsHint')} />
          <ItemsModeSwitch projectKey={key} mode="priority" />
        </div>
        <Space wrap>
          <ProjectPicker />
          {selected.length > 0 && (
            <Button icon={<EditOutlined />} onClick={() => setBulkOpen(true)}>
              {t('projects.queries.bulkEdit', { count: selected.length })}
            </Button>
          )}
          <Select
            className="w-full sm:w-56"
            aria-label={t('projects.itemsView.level')}
            prefix={t('projects.itemsView.level')}
            value={levelId}
            onChange={(id: string) => navigate(`/projects/${key}/backlog/${id}`)}
            options={levels.map((l) => ({ value: l.id, label: l.name }))}
          />
          <label className="flex items-center gap-2 text-sm">
            <Switch size="small" checked={showCompleted} onChange={setShowCompleted} />
            {t('projects.backlog.showCompleted')}
          </label>
        </Space>
      </div>

      <div
        className="flex flex-col overflow-hidden rounded-xl lg:min-h-0 lg:flex-1"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <div className="overflow-x-auto lg:min-h-0 lg:flex-1 lg:overflow-auto">
          <BacklogList
            items={rows}
            detail={detail}
            iterations={iterations}
            loading={backlogLoading}
            emptyText={t('projects.backlog.empty')}
            onOpen={openItem}
            selection={detail.project.role !== 'reader' ? { ids: selected, onChange: setSelected } : undefined}
          />
        </div>
        {detail.project.role !== 'reader' && levelId && <QuickCreate detail={detail} levelId={levelId} />}
        <div className="shrink-0 border-x-0 border-b-0 border-t border-solid px-4 py-2 text-xs" style={{ borderColor: token.colorBorderSecondary, color: token.colorTextSecondary }}>
          {t('projects.items.count', { count: rows.length })}
        </div>
      </div>

      <BulkEditDrawer
        open={bulkOpen}
        detail={detail}
        items={rows.filter((r) => selected.includes(r.id)).map((r) => ({ key: r.key, itemTypeId: r.itemTypeId }))}
        onClose={() => setBulkOpen(false)}
        onDone={() => {
          setBulkOpen(false)
          setSelected([])
        }}
      />
    </div>
  )
}

/** Type and title, appended at the end of the backlog; the rest is filled in the item's drawer. */
function QuickCreate({ detail, levelId }: { detail: ProjectDetailDto; levelId: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const create = useCreateItem()
  const types = detail.types.filter((x) => x.isEnabled && x.backlogLevelId === levelId)
  const [typeId, setTypeId] = useState<string | undefined>()
  const [title, setTitle] = useState('')
  const itemTypeId = types.some((x) => x.id === typeId) ? typeId : types[0]?.id

  async function add() {
    if (!itemTypeId || !title.trim()) return
    try {
      const item = await create.mutateAsync({ projectKey: detail.project.key, body: { itemTypeId, title: title.trim() } })
      message.success(t('projects.items.created', { key: item.key }))
      setTitle('')
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.items.saveError')))
    }
  }

  if (!types.length) return null
  return (
    <div className="flex shrink-0 gap-2 border-x-0 border-b-0 border-t border-solid px-4 py-2" style={{ borderColor: token.colorBorderSecondary }}>
      <Space.Compact className="w-full">
        <Select
          className="w-40 shrink-0"
          aria-label={t('projects.items.type')}
          value={itemTypeId}
          onChange={setTypeId}
          options={types.map((x) => ({ value: x.id, label: <span className="flex items-center gap-2"><ItemTypeMark type={x} />{x.name}</span> }))}
        />
        <Input
          aria-label={t('projects.backlog.newTitle')}
          placeholder={t('projects.backlog.newTitle')}
          maxLength={255}
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          onPressEnter={() => void add()}
        />
        <Button icon={<PlusOutlined />} loading={create.isPending} disabled={!title.trim()} onClick={() => void add()} aria-label={t('projects.backlog.add')} />
      </Space.Compact>
    </div>
  )
}
