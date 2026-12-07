import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Button, Form, Input, Modal, Result, Select, Skeleton, Space, theme } from 'antd'
import { PlusOutlined, SettingOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { useItems, useProject } from '../hooks/useProjects'
import { useBoard, useBoards, useCreateBoard } from '../hooks/useBoards'
import { boardGroups, landingBoard } from '../lib/boards'
import { ProjectViews } from '../components/ProjectViews'
import { ItemDrawer } from '../components/ItemDrawer'
import { BoardView } from '../components/board/BoardView'
import { BoardSettingsDrawer } from '../components/board/BoardSettingsDrawer'
import { useProcessActions } from '../components/process/useProcessActions'

/** A project's kanban boards: `projects/:key/boards` opens the landing board, `.../:boardId` shows one. */
export function BoardPage() {
  const { key = '', boardId } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const openKey = params.get('item')
  const { data: detail, isLoading, isError } = useProject(key)
  // The sprint board lives on the Sprints view.
  const { data: boards } = useBoards(key, 'kanban')
  const { data: board, isError: boardError } = useBoard(key, boardId)
  const { data: items = [] } = useItems(key)
  const [settingsOpen, setSettingsOpen] = useState(false)
  const [creating, setCreating] = useState(false)

  const openItem = (itemKey: string | null) =>
    setParams((p) => {
      if (itemKey) p.set('item', itemKey)
      else p.delete('item')
      return p
    })

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail || !boards) return <Skeleton active />

  const boardsPath = `/projects/${key}/boards`
  if (!boardId) {
    const landing = landingBoard(boards, detail.levels)
    if (landing) return <Navigate replace to={`${boardsPath}/${landing.id}`} />
  }

  const isAdmin = detail.project.role === 'admin'

  return (
    <div className="flex flex-col gap-6 lg:h-[calc(100dvh-112px)]">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <div className="flex flex-col gap-3">
          <PageHeading title={detail.project.name} description={[detail.project.key, detail.project.description].filter(Boolean).join(' · ')} />
          <ProjectViews projectKey={key} current="boards" />
        </div>
        <Space wrap>
          <Select
            className="w-full sm:w-64"
            aria-label={t('projects.boards.board')}
            value={boardId}
            onChange={(id: string) => navigate(`${boardsPath}/${id}`)}
            options={boardGroups(boards, detail.levels).map((g) => ({
              label: g.level.name,
              title: g.level.name,
              options: g.boards.map((b) => ({ value: b.id, label: b.name })),
            }))}
          />
          {isAdmin && board && (
            <Button icon={<SettingOutlined />} onClick={() => setSettingsOpen(true)}>
              {t('projects.boards.settings')}
            </Button>
          )}
          {isAdmin && (
            <Button icon={<PlusOutlined />} onClick={() => setCreating(true)}>
              {t('projects.boards.new')}
            </Button>
          )}
        </Space>
      </div>

      {boardError ? (
        <Result status="404" title={t('projects.boards.notFound')} extra={<Link to={boardsPath}>{t('projects.views.boards')}</Link>} />
      ) : !board ? (
        <Skeleton active />
      ) : (
        // On narrow screens the board scrolls sideways here, never the page.
        <div
          className="min-h-0 flex-1 overflow-auto rounded-xl"
          style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
        >
          <BoardView board={board} detail={detail} onOpen={openItem} />
        </div>
      )}

      {board && isAdmin && (
        <BoardSettingsDrawer
          board={board}
          detail={detail}
          open={settingsOpen}
          onClose={() => setSettingsOpen(false)}
          onDeleted={() => {
            setSettingsOpen(false)
            navigate(boardsPath, { replace: true })
          }}
        />
      )}
      <NewBoardModal
        open={creating}
        projectKey={key}
        levels={detail.levels}
        defaultLevelId={board?.backlogLevelId}
        onClose={() => setCreating(false)}
        onCreated={(id) => {
          setCreating(false)
          navigate(`${boardsPath}/${id}`)
        }}
      />
      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => openItem(null)} onOpen={openItem} />
    </div>
  )
}

interface NewBoardModalProps {
  open: boolean
  projectKey: string
  levels: { id: string; name: string; position: number }[]
  defaultLevelId?: string
  onClose: () => void
  onCreated: (id: string) => void
}

function NewBoardModal({ open, projectKey, levels, defaultLevelId, onClose, onCreated }: NewBoardModalProps) {
  const { t } = useTranslation()
  const { run } = useProcessActions()
  const [form] = Form.useForm<{ backlogLevelId: string; name: string }>()
  const create = useCreateBoard()

  async function save(v: { backlogLevelId: string; name: string }) {
    let id = ''
    const ok = await run(async () => {
      id = (await create.mutateAsync({ key: projectKey, body: { backlogLevelId: v.backlogLevelId, name: v.name.trim() } })).id
    }, t('projects.boards.created'))
    if (ok) onCreated(id)
  }

  return (
    <Modal
      open={open}
      title={t('projects.boards.new')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={save} initialValues={{ backlogLevelId: defaultLevelId, name: '' }}>
        <Form.Item name="backlogLevelId" label={t('projects.process.level')} rules={[{ required: true, message: t('projects.boards.levelRequired') }]}>
          <Select options={[...levels].sort((a, b) => a.position - b.position).map((l) => ({ value: l.id, label: l.name }))} />
        </Form.Item>
        <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
          <Input maxLength={60} autoFocus />
        </Form.Item>
      </Form>
    </Modal>
  )
}
