import { useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, DatePicker, Drawer, Empty, Form, Input, InputNumber, Modal, Progress, Result, Select, Skeleton, Space, Table, Tabs, Tag, Typography, theme } from 'antd'
import { PlusOutlined, SettingOutlined } from '@ant-design/icons'
import dayjs, { type Dayjs } from 'dayjs'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { formatDate } from '@/modules/finances/lib/format'
import { useAuth } from '@/modules/identity/context/auth-context'
import type { IterationDto, MemberDto, ProjectDetailDto, SprintDto } from '../models'
import { useProject } from '../hooks/useProjects'
import { useBoard, useBoards } from '../hooks/useBoards'
import { useBacklog, useCreateIteration, useIterations, useMembers, useSetCapacity, useSprint, useStartSprint, useUpdateIteration } from '../hooks/usePlanning'
import { capacityBars, defaultSprint, sprintsOf } from '../lib/planning'
import { useOpenItem } from '../hooks/useOpenItem'
import { IterationsTab } from '../components/process/IterationsTab'
import { useProcessActions } from '../components/process/useProcessActions'
import { BacklogList } from '../components/BacklogList'
import { CloseSprintModal } from '../components/CloseSprintModal'
import { BoardView } from '../components/board/BoardView'
import { BoardSettingsDrawer } from '../components/board/BoardSettingsDrawer'
import { ProjectPicker } from '../components/ProjectPicker'

/** Sprints in one place: create, plan (the sprint beside the work queue), start and close. `projects/:key/sprints` opens the active one, else the next planned one. */
export function SprintsPage() {
  const { key = '', iterationId } = useParams()
  const { t } = useTranslation()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: tree } = useIterations(key)
  const { data: sprint, isError: sprintError } = useSprint(key, iterationId)
  const start = useStartSprint()
  const [closing, setClosing] = useState(false)
  const [creating, setCreating] = useState(false)
  const [managing, setManaging] = useState(false)

  const openItem = useOpenItem()

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail || !tree) return <Skeleton active />

  const isAdmin = detail.project.role === 'admin'
  const sprintsPath = `/projects/${key}/sprints`
  if (!iterationId) {
    const landing = defaultSprint(tree)
    if (landing) return <Navigate replace to={`${sprintsPath}/${landing.id}`} />
  }

  const iteration = sprint?.iteration
  async function startSprint() {
    try {
      await start.mutateAsync({ key, id: iterationId! })
      message.success(t('projects.sprints.started'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.process.saveError')))
    }
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('projects.nav.sprints')} description={t('projects.nav.sprintsHint')} />
        <Space wrap>
          <ProjectPicker />
          {iterationId && <Select
            className="w-full sm:w-64"
            aria-label={t('projects.sprints.sprint')}
            placeholder={t('projects.sprints.sprint')}
            value={iterationId}
            onChange={(id: string) => navigate(`${sprintsPath}/${id}`)}
            options={sprintsOf(tree).map((s) => ({ value: s.id, label: s.path }))}
          />}
          {isAdmin && iteration?.state === 'planned' && (
            <Button type="primary" loading={start.isPending} onClick={() => void startSprint()}>
              {t('projects.sprints.start')}
            </Button>
          )}
          {isAdmin && iteration && iteration.state !== 'closed' && (
            <Button type={iteration.state === 'active' ? 'primary' : 'default'} onClick={() => setClosing(true)}>
              {t('projects.sprints.close')}
            </Button>
          )}
          {isAdmin && (
            <Button icon={<SettingOutlined />} onClick={() => setManaging(true)}>
              {t('projects.sprintsPage.manage')}
            </Button>
          )}
          {isAdmin && (
            <Button icon={<PlusOutlined />} onClick={() => setCreating(true)}>
              {t('projects.sprintsPage.new')}
            </Button>
          )}
        </Space>
      </div>

      {!iterationId ? (
        <Empty description={t('projects.sprintsPage.noneYet')}>
          {isAdmin && (
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setCreating(true)}>
              {t('projects.sprintsPage.new')}
            </Button>
          )}
        </Empty>
      ) : sprintError ? (
        <Result status="404" title={t('projects.sprints.notFound')} extra={<Link to={sprintsPath}>{t('projects.nav.sprints')}</Link>} />
      ) : !sprint || !iteration ? (
        <Skeleton active />
      ) : (
        <>
          <SprintSummary iteration={iteration} sprint={sprint} />
          <Tabs
            items={[
              {
                key: 'backlog',
                label: t('projects.sprintsPage.inSprint'),
                children: <SprintBacklog sprint={sprint} detail={detail} tree={tree} onOpen={openItem} />,
              },
              {
                key: 'queue',
                label: t('projects.sprintsPage.queue'),
                children: <WorkQueue detail={detail} tree={tree} onOpen={openItem} />,
              },
              {
                key: 'board',
                label: t('projects.sprints.board'),
                children: <SprintBoard projectKey={key} iterationId={iteration.id} detail={detail} onOpen={openItem} />,
              },
              {
                key: 'capacity',
                label: t('projects.sprints.capacity'),
                children: <CapacityTab key={iteration.id} sprint={sprint} projectKey={key} readOnly={!isAdmin} />,
              },
            ]}
          />
          <CloseSprintModal open={closing} projectKey={key} sprint={iteration} tree={tree} onClose={() => setClosing(false)} />
        </>
      )}

      <NewSprintModal open={creating} projectKey={key} onClose={() => setCreating(false)} onCreated={(id) => navigate(`${sprintsPath}/${id}`)} />
      <Drawer open={managing} onClose={() => setManaging(false)} size="large" title={t('projects.sprintsPage.manage')}>
        <Typography.Paragraph type="secondary">{t('projects.sprintsPage.manageHint')}</Typography.Paragraph>
        <IterationsTab detail={detail} />
      </Drawer>
    </div>
  )
}

const STATE_COLORS = { planned: 'default', active: 'processing', closed: 'default' } as const

function SprintSummary({ iteration, sprint }: { iteration: IterationDto; sprint: SprintDto }) {
  const { t } = useTranslation()
  return (
    <div className="flex flex-col gap-1">
      <div className="flex flex-wrap items-center gap-2 text-sm tabular-nums">
        <Tag color={STATE_COLORS[iteration.state]} className="m-0">{t(`projects.iterations.states.${iteration.state}`)}</Tag>
        <span>
          {formatDate(iteration.startDate)} – {formatDate(iteration.endDate)} · {t('projects.sprints.workingDays', { count: sprint.workingDays })}
        </span>
      </div>
      {iteration.goal && <Typography.Text type="secondary">{iteration.goal}</Typography.Text>}
    </div>
  )
}

/** "Me" for the current user; other members by a short id until names come with the members screen. */
function useMemberName() {
  const { t } = useTranslation()
  const { user } = useAuth()
  return (userId: string | null) =>
    userId == null ? t('projects.sprints.unassigned') : userId === user?.id ? user.name : t('projects.sprints.member', { id: userId.slice(0, 8) })
}

function SprintBacklog({ sprint, detail, tree, onOpen }: { sprint: SprintDto; detail: ProjectDetailDto; tree: IterationDto[]; onOpen: (key: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const name = useMemberName()
  const { members, total } = capacityBars(sprint)
  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }

  const bar = (label: string, b: (typeof members)[number], withBar = true) => (
    <div key={b.userId ?? 'none'} className="grid grid-cols-[minmax(0,10rem)_1fr_auto] items-center gap-3 text-sm">
      <span className="truncate">{label}</span>
      {withBar ? <Progress percent={b.percent} showInfo={false} size="small" status={b.over ? 'exception' : 'normal'} /> : <span />}
      <span className="tabular-nums" style={{ color: b.over && withBar ? token.colorError : token.colorTextSecondary }}>
        {t('projects.sprints.plannedOf', { planned: b.planned, capacity: b.capacity })}
      </span>
    </div>
  )

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-col gap-2 rounded-xl p-4" style={panel}>
        {bar(t('projects.sprints.total'), total)}
        {members.map((b) => bar(name(b.userId), b, b.userId != null))}
        <Typography.Text type="secondary" className="text-xs">
          {t('projects.sprints.points', { count: sprint.totalStoryPoints })}
        </Typography.Text>
      </div>
      <div className="overflow-hidden rounded-xl" style={panel}>
        <BacklogList items={sprint.items} detail={detail} iterations={tree} emptyText={t('projects.sprints.empty')} onOpen={onOpen} />
      </div>
    </div>
  )
}

function SprintBoard({ projectKey, iterationId, detail, onOpen }: { projectKey: string; iterationId: string; detail: ProjectDetailDto; onOpen: (key: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const [settingsOpen, setSettingsOpen] = useState(false)
  const { data: boards } = useBoards(projectKey, 'sprint')
  const boardId = boards?.[0]?.id
  const { data: board } = useBoard(projectKey, boardId, iterationId)
  if (!board) return <Skeleton active />
  return (
    <div className="flex flex-col gap-3">
      {detail.project.role === 'admin' && (
        <Button className="w-fit" icon={<SettingOutlined />} onClick={() => setSettingsOpen(true)}>
          {t('projects.boards.settings')}
        </Button>
      )}
      <div className="overflow-auto rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <BoardView board={board} detail={detail} onOpen={onOpen} />
      </div>
      {detail.project.role === 'admin' && (
        <BoardSettingsDrawer board={board} detail={detail} open={settingsOpen} onClose={() => setSettingsOpen(false)} onDeleted={() => setSettingsOpen(false)} />
      )}
    </div>
  )
}

const toDays = (list: Dayjs[] | null | undefined) => (list ?? []).map((d) => d.format('YYYY-MM-DD'))
const fromDays = (list: string[]) => list.map((d) => dayjs(d))

/** Hours per day and days off per member, the team's days off, and the hours they give; admins edit. */
function CapacityTab({ sprint, projectKey, readOnly }: { sprint: SprintDto; projectKey: string; readOnly: boolean }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message } = App.useApp()
  const name = useMemberName()
  const { data: members = [], isLoading } = useMembers(projectKey)
  const setCapacity = useSetCapacity()
  const updateIteration = useUpdateIteration()
  const iteration = sprint.iteration
  const [rows, setRows] = useState(() => new Map(sprint.capacity.map((c) => [c.userId, { hoursPerDay: c.hoursPerDay as number | null, daysOff: c.daysOff }])))
  const [teamDaysOff, setTeamDaysOff] = useState(iteration.daysOff)
  const range = { minDate: dayjs(iteration.startDate), maxDate: dayjs(iteration.endDate) }
  const row = (userId: string) => rows.get(userId) ?? { hoursPerDay: null, daysOff: [] }
  const edit = (userId: string, patch: Partial<ReturnType<typeof row>>) => setRows((prev) => new Map(prev).set(userId, { ...row(userId), ...patch }))

  async function save() {
    try {
      if (teamDaysOff.join() !== iteration.daysOff.join()) {
        const { name: n, startDate, endDate, goal } = iteration
        await updateIteration.mutateAsync({ key: projectKey, id: iteration.id, body: { name: n, startDate, endDate, goal, daysOff: teamDaysOff } })
      }
      // Members without hours per day have no capacity row.
      const body = [...rows].filter(([, r]) => r.hoursPerDay != null).map(([userId, r]) => ({ userId, hoursPerDay: r.hoursPerDay!, daysOff: r.daysOff }))
      await setCapacity.mutateAsync({ key: projectKey, id: iteration.id, rows: body })
      message.success(t('projects.sprints.capacitySaved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.process.saveError')))
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-3">
        <span className="text-sm">{t('projects.sprints.teamDaysOff')}</span>
        <DatePicker
          multiple
          className="w-full sm:w-80"
          aria-label={t('projects.sprints.teamDaysOff')}
          format="DD/MM/YYYY"
          disabled={readOnly}
          {...range}
          value={fromDays(teamDaysOff)}
          onChange={(v: Dayjs[] | null) => setTeamDaysOff(toDays(v))}
        />
        <Typography.Text type="secondary" className="text-sm tabular-nums">
          {t('projects.sprints.workingDays', { count: sprint.workingDays })}
        </Typography.Text>
      </div>
      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table<MemberDto>
          rowKey="userId"
          tableLayout="fixed"
          size="middle"
          pagination={false}
          loading={isLoading}
          dataSource={members}
          columns={[
            { title: t('projects.sprints.memberColumn'), key: 'member', render: (_, m) => <span className="truncate">{name(m.userId)}</span> },
            {
              title: t('projects.sprints.hoursPerDay'),
              key: 'hours',
              width: 130,
              render: (_, m) => (
                <InputNumber
                  aria-label={t('projects.sprints.hoursFor', { name: name(m.userId) })}
                  min={0}
                  max={24}
                  step={0.5}
                  className="w-full"
                  disabled={readOnly}
                  value={row(m.userId).hoursPerDay}
                  onChange={(v) => edit(m.userId, { hoursPerDay: v })}
                />
              ),
            },
            {
              title: t('projects.sprints.daysOff'),
              key: 'daysOff',
              responsive: ['md'],
              render: (_, m) => (
                <DatePicker
                  multiple
                  className="w-full"
                  format="DD/MM/YYYY"
                  disabled={readOnly}
                  {...range}
                  value={fromDays(row(m.userId).daysOff)}
                  onChange={(v: Dayjs[] | null) => edit(m.userId, { daysOff: toDays(v) })}
                />
              ),
            },
            {
              title: t('projects.sprints.hours'),
              key: 'capacity',
              width: 100,
              align: 'right',
              render: (_, m) => {
                const hours = sprint.capacity.find((c) => c.userId === m.userId)?.capacityHours
                return <span className="tabular-nums">{hours != null ? t('projects.boards.hours', { count: hours }) : '—'}</span>
              },
            },
          ]}
        />
      </div>
      {!readOnly && (
        <div className="flex justify-end">
          <Button type="primary" loading={setCapacity.isPending || updateIteration.isPending} onClick={() => void save()}>
            {t('common.save')}
          </Button>
        </div>
      )}
    </div>
  )
}

/** The requirement level's items not in any sprint yet, by priority: the `⋯` menu puts one in a sprint. */
function WorkQueue({ detail, tree, onOpen }: { detail: ProjectDetailDto; tree: IterationDto[]; onOpen: (key: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const levelId = detail.levels.find((l) => l.kind === 'requirement')?.id
  const { data, isLoading } = useBacklog(detail.project.key, levelId, false)
  const queue = (data?.items ?? []).filter((i) => i.iterationId == null)
  return (
    <div className="flex flex-col gap-3">
      <Typography.Text type="secondary">{t('projects.sprintsPage.queueHint')}</Typography.Text>
      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <BacklogList items={queue} detail={detail} iterations={tree} loading={isLoading} emptyText={t('projects.sprintsPage.queueEmpty')} onOpen={onOpen} />
      </div>
    </div>
  )
}

interface SprintForm {
  name: string
  dates: [Dayjs, Dayjs]
  goal?: string
}

/** A sprint is an iteration with dates, at the top of the tree; nesting it is done under Manage sprints. */
function NewSprintModal({ open, projectKey, onClose, onCreated }: { open: boolean; projectKey: string; onClose: () => void; onCreated: (id: string) => void }) {
  const { t } = useTranslation()
  const { run } = useProcessActions()
  const [form] = Form.useForm<SprintForm>()
  const create = useCreateIteration()

  async function save(v: SprintForm) {
    let id = ''
    const ok = await run(async () => {
      const body = {
        parentId: null,
        name: v.name.trim(),
        startDate: v.dates[0].format('YYYY-MM-DD'),
        endDate: v.dates[1].format('YYYY-MM-DD'),
        goal: v.goal?.trim() || null,
      }
      id = (await create.mutateAsync({ key: projectKey, body })).id
    }, t('projects.process.saved'))
    if (ok) {
      onClose()
      onCreated(id)
    }
  }

  return (
    <Modal
      open={open}
      title={t('projects.sprintsPage.new')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
      destroyOnHidden
    >
      <Form form={form} layout="vertical" onFinish={save}>
        <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
          <Input maxLength={60} autoFocus />
        </Form.Item>
        <Form.Item name="dates" label={t('projects.iterations.dates')} rules={[{ required: true, message: t('projects.sprintsPage.datesRequired') }]}>
          <DatePicker.RangePicker className="w-full" format="DD/MM/YYYY" />
        </Form.Item>
        <Form.Item name="goal" label={t('projects.iterations.goal')}>
          <Input.TextArea maxLength={500} autoSize={{ minRows: 2 }} />
        </Form.Item>
      </Form>
    </Modal>
  )
}
