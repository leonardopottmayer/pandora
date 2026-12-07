import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Form, Input, Menu, Modal, Result, Segmented, Select, Skeleton, Space, Switch, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { CloseOutlined, DownloadOutlined, EditOutlined, PlayCircleOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { useAuth } from '@/modules/identity/context/auth-context'
import type { ProjectDetailDto, QueryDto, QueryMode, QuerySort, SavedQueryDto } from '../models'
import { useItems, useProject } from '../hooks/useProjects'
import {
  useCreateSavedQuery,
  useDeleteSavedQuery,
  useFormatQuery,
  useParseQuery,
  useRunQuery,
  useSavedQueries,
  useUpdateSavedQuery,
} from '../hooks/useQueries'
import { SYSTEM_FIELDS, asGroup, buildCsv, queryToRun, resultEntries, toFilter, type GroupNode, type ResultEntry } from '../lib/queries'
import { ProjectViews } from '../components/ProjectViews'
import { ItemDrawer } from '../components/ItemDrawer'
import { BulkEditDrawer } from '../components/BulkEditDrawer'
import { FilterBuilder } from '../components/queries/FilterBuilder'
import { useFilterContext } from '../components/queries/filterContext'

const NEW_QUERY: QueryDto = { filter: null, sort: [], columns: [], groupBy: null, mode: 'flat' }

/** `projects/:key/queries[/:queryId]`: saved queries on the left, the editor and its results on the right. */
export function QueriesPage() {
  const { key = '', queryId } = useParams()
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const openKey = params.get('item')
  const { data: detail, isLoading, isError } = useProject(key)
  const { data: saved = [], isLoading: savedLoading } = useSavedQueries(key)
  const { data: items = [] } = useItems(key)

  const openItem = (itemKey: string | null) =>
    setParams((p) => {
      if (itemKey) p.set('item', itemKey)
      else p.delete('item')
      return p
    })

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail || (queryId && savedLoading)) return <Skeleton active />
  const current = saved.find((q) => q.id === queryId)
  const group = (mine: boolean) => saved.filter((q) => q.isMine === mine).map((q) => ({ key: q.id, label: q.name }))

  return (
    <div className="flex flex-col gap-6">
      <div className="flex shrink-0 flex-wrap items-start justify-between gap-3">
        <div className="flex flex-col gap-3">
          <PageHeading title={detail.project.name} description={t('projects.queries.subtitle')} />
          <ProjectViews projectKey={key} current="queries" />
        </div>
      </div>

      <div className="flex flex-col gap-6 lg:flex-row lg:items-start">
        <div
          className="flex shrink-0 flex-col gap-2 overflow-hidden rounded-xl p-2 lg:w-60"
          style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
        >
          <Button icon={<PlusOutlined />} onClick={() => navigate(`/projects/${key}/queries`)}>
            {t('projects.queries.new')}
          </Button>
          {saved.length === 0 ? (
            <Typography.Text type="secondary" className="p-2 text-xs">{t('projects.queries.noSaved')}</Typography.Text>
          ) : (
            <Menu
              mode="inline"
              className="border-0"
              style={{ borderInlineEnd: 0 }}
              selectedKeys={queryId ? [queryId] : []}
              onClick={({ key: id }) => navigate(`/projects/${key}/queries/${id}`)}
              items={[
                { type: 'group', key: 'mine', label: t('projects.queries.mine'), children: group(true) },
                ...(saved.some((q) => !q.isMine) ? [{ type: 'group' as const, key: 'shared', label: t('projects.queries.shared'), children: group(false) }] : []),
              ]}
            />
          )}
        </div>
        {queryId && !current ? (
          <Result status="404" className="flex-1" title={t('projects.queries.unsaved')} />
        ) : (
          <QueryWorkspace key={queryId ?? 'new'} detail={detail} saved={current} onOpen={openItem} />
        )}
      </div>

      <ItemDrawer itemKey={openKey} detail={detail} items={items} onClose={() => openItem(null)} onOpen={openItem} />
    </div>
  )
}

function QueryWorkspace({ detail, saved, onOpen }: { detail: ProjectDetailDto; saved: SavedQueryDto | undefined; onOpen: (key: string) => void }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const { user } = useAuth()
  const key = detail.project.key
  const ctx = useFilterContext(detail)
  const { data: items = [] } = useItems(key)
  const run = useRunQuery(key)
  const parse = useParseQuery(key)
  const format = useFormatQuery(key)
  const create = useCreateSavedQuery(key)
  const update = useUpdateSavedQuery(key)
  const remove = useDeleteSavedQuery(key)
  const [query, setQuery] = useState<QueryDto>(saved?.query ?? NEW_QUERY)
  const [text, setText] = useState('')
  const [textError, setTextError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string[]>([])
  const [bulkOpen, setBulkOpen] = useState(false)
  const [naming, setNaming] = useState(false)
  const [form] = Form.useForm<{ name: string; isShared: boolean }>()
  // The text last formatted or parsed: leaving the box unchanged parses nothing.
  const applied = useRef('')
  const formatTimer = useRef<ReturnType<typeof setTimeout>>(undefined)
  const formatSeq = useRef(0)
  const result = run.data
  const canSave = !saved || saved.isMine

  const fieldOptions = [
    ...SYSTEM_FIELDS.filter(([, kind]) => kind !== 'relation').map(([f]) => ({ value: f, label: t(`projects.fields.${f}`, { defaultValue: f }) })),
    ...detail.fields.map((f) => ({ value: `custom:${f.id}`, label: f.name })),
  ]

  /** The builder changed: its text follows once the edits settle. */
  function refreshText(q: QueryDto) {
    clearTimeout(formatTimer.current)
    formatTimer.current = setTimeout(async () => {
      const seq = ++formatSeq.current
      try {
        const next = await format.mutateAsync({ filter: q.filter ?? null, sort: q.sort ?? [] })
        if (seq !== formatSeq.current) return
        applied.current = next
        setText(next)
        setTextError(null)
      } catch (err) {
        if (seq === formatSeq.current) setTextError(toErrorMessage(err, t('projects.queries.runError')))
      }
    }, 300)
  }

  function change(next: QueryDto, reformat = true) {
    setQuery(next)
    if (reformat) refreshText(next)
  }

  /** The text changed: the filter and sort become what it says; a syntax error leaves the builder as it was. */
  async function applyText() {
    const source = text.trim()
    if (source === applied.current) return
    formatSeq.current++ // a pending format must not overwrite what the user typed
    clearTimeout(formatTimer.current)
    if (!source) {
      applied.current = ''
      setTextError(null)
      change({ ...query, filter: null, sort: [] }, false)
      return
    }
    try {
      const parsed = await parse.mutateAsync(source)
      applied.current = source
      setTextError(null)
      change({ ...query, filter: parsed.filter ?? null, sort: parsed.sort ?? [] }, false)
    } catch (err) {
      setTextError(toErrorMessage(err, t('projects.queries.runError')))
    }
  }

  function execute(q: QueryDto = query) {
    setSelected([])
    run.mutate(queryToRun(q), { onError: (err) => message.error(toErrorMessage(err, t('projects.queries.runError'))) })
  }

  // A saved query opens with its text and its results.
  useEffect(() => {
    if (!saved) return
    refreshText(saved.query)
    run.mutate(queryToRun(saved.query), { onError: (err) => message.error(toErrorMessage(err, t('projects.queries.runError'))) })
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  async function save() {
    if (!saved) return setNaming(true)
    try {
      await update.mutateAsync({ id: saved.id, body: { name: saved.name, query, isShared: saved.isShared } })
      message.success(t('projects.queries.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.queries.saveError')))
    }
  }

  async function saveAs(v: { name: string; isShared: boolean }) {
    try {
      const created = await create.mutateAsync({ name: v.name.trim(), query, isShared: v.isShared })
      message.success(t('projects.queries.saved'))
      setNaming(false)
      navigate(`/projects/${key}/queries/${created.id}`)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.queries.saveError')))
    }
  }

  function confirmDelete(q: SavedQueryDto) {
    modal.confirm({
      title: t('projects.queries.deleteConfirm'),
      content: q.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(q.id)
          message.success(t('projects.queries.deleted'))
          navigate(`/projects/${key}/queries`)
        } catch (err) {
          message.error(toErrorMessage(err, t('projects.queries.saveError')))
        }
      },
    })
  }

  function exportCsv() {
    if (!result) return
    // The BOM lets spreadsheets read the accents as UTF-8.
    const blob = new Blob(['﻿', buildCsv(result.columns, result.rows)], { type: 'text/csv;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = `${key}-${saved?.name ?? 'query'}.csv`
    a.click()
    URL.revokeObjectURL(url)
  }

  const sort = query.sort ?? []
  const setSort = (next: QuerySort[]) => change({ ...query, sort: next })
  const panel = { border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }
  const selectedItems = items.filter((i) => selected.includes(i.id)).map((i) => ({ key: i.key, itemTypeId: i.itemTypeId }))

  return (
    <div className="flex min-w-0 flex-1 flex-col gap-6">
      <div className="flex flex-col gap-4 rounded-xl p-4" style={panel}>
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Typography.Title level={5} className="m-0">{saved?.name ?? t('projects.queries.unsaved')}</Typography.Title>
          <Space wrap>
            {canSave && (
              <Button loading={update.isPending} onClick={() => void save()}>
                {t('projects.queries.save')}
              </Button>
            )}
            <Button onClick={() => setNaming(true)}>{t('projects.queries.saveAs')}</Button>
            {saved?.isMine && (
              <Button danger onClick={() => confirmDelete(saved)}>
                {t('projects.queries.delete')}
              </Button>
            )}
            <Button type="primary" icon={<PlayCircleOutlined />} loading={run.isPending} onClick={() => execute()}>
              {t('projects.queries.run')}
            </Button>
          </Space>
        </div>
        {!canSave && <Typography.Text type="secondary" className="text-xs">{t('projects.queries.notMine')}</Typography.Text>}

        <FilterBuilder value={asGroup(query.filter)} onChange={(g: GroupNode) => change({ ...query, filter: toFilter(g) })} ctx={ctx} />

        <div className="flex flex-col gap-1">
          <Typography.Text strong>{t('projects.queries.text')}</Typography.Text>
          <Input.TextArea
            aria-label={t('projects.queries.text')}
            className="font-mono"
            autoSize={{ minRows: 2, maxRows: 6 }}
            placeholder={t('projects.queries.textPlaceholder')}
            value={text}
            status={textError ? 'error' : undefined}
            onChange={(e) => setText(e.target.value)}
            onBlur={() => void applyText()}
            onPressEnter={(e) => {
              if (e.shiftKey) return
              e.preventDefault()
              void applyText()
            }}
          />
          <Typography.Text type={textError ? 'danger' : 'secondary'} className="text-xs" role={textError ? 'alert' : undefined}>
            {textError ?? t('projects.queries.textHint')}
          </Typography.Text>
        </div>

        <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
          <label className="flex flex-col gap-1 text-sm">
            {t('projects.queries.columns')}
            <Select
              mode="multiple"
              aria-label={t('projects.queries.columns')}
              placeholder={fieldOptions.filter((o) => ['key', 'title', 'type', 'state', 'assignee'].includes(o.value)).map((o) => o.label).join(', ')}
              value={query.columns ?? []}
              onChange={(columns: string[]) => change({ ...query, columns }, false)}
              options={fieldOptions}
              showSearch={{ optionFilterProp: 'label' }}
            />
          </label>
          <div className="grid grid-cols-2 gap-3">
            <label className="flex flex-col gap-1 text-sm">
              {t('projects.queries.groupBy')}
              <Select
                allowClear
                aria-label={t('projects.queries.groupBy')}
                placeholder={t('projects.queries.noGroup')}
                value={query.groupBy ?? undefined}
                onChange={(groupBy?: string) => change({ ...query, groupBy: groupBy ?? null }, false)}
                options={fieldOptions}
                showSearch={{ optionFilterProp: 'label' }}
              />
            </label>
            <div className="flex flex-col gap-1 text-sm">
              <span>&nbsp;</span>
              <Segmented<QueryMode>
                value={query.mode ?? 'flat'}
                onChange={(mode) => change({ ...query, mode }, false)}
                options={(['flat', 'tree'] as const).map((m) => ({ value: m, label: t(`projects.queries.modes.${m}`) }))}
              />
            </div>
          </div>
        </div>
        <div className="flex flex-col gap-2">
          <Typography.Text strong>{t('projects.queries.sort')}</Typography.Text>
          {sort.map((s, i) => (
            <Space.Compact key={i} className="w-full sm:w-96">
              <Select
                className="min-w-0 flex-1"
                aria-label={t('projects.queries.sort')}
                value={s.field}
                onChange={(field: string) => setSort(sort.map((x, j) => (j === i ? { ...x, field } : x)))}
                options={[...fieldOptions, { value: 'rank', label: t('projects.fields.rank') }]}
                showSearch={{ optionFilterProp: 'label' }}
              />
              <Select
                className="w-36"
                value={s.dir}
                onChange={(dir: 'asc' | 'desc') => setSort(sort.map((x, j) => (j === i ? { ...x, dir } : x)))}
                options={[
                  { value: 'asc', label: t('projects.queries.asc') },
                  { value: 'desc', label: t('projects.queries.desc') },
                ]}
              />
              <Button icon={<CloseOutlined />} aria-label={t('projects.queries.removeNode')} onClick={() => setSort(sort.filter((_, j) => j !== i))} />
            </Space.Compact>
          ))}
          <Button className="w-fit" size="small" icon={<PlusOutlined />} onClick={() => setSort([...sort, { field: 'priority', dir: 'asc' }])}>
            {t('projects.queries.addSort')}
          </Button>
        </div>
      </div>

      <ResultsPanel
        result={result}
        loading={run.isPending}
        selected={selected}
        onSelect={setSelected}
        meId={user?.id}
        meName={user?.name}
        labels={Object.fromEntries(fieldOptions.map((o) => [o.value, o.label]))}
        onOpen={onOpen}
        toolbar={
          result && (
            <Space wrap>
              {selected.length > 0 && detail.project.role !== 'reader' && (
                <Button icon={<EditOutlined />} onClick={() => setBulkOpen(true)}>
                  {t('projects.queries.bulkEdit', { count: selected.length })}
                </Button>
              )}
              <Button icon={<DownloadOutlined />} onClick={exportCsv}>
                {t('projects.queries.exportCsv')}
              </Button>
            </Space>
          )
        }
      />

      <BulkEditDrawer
        open={bulkOpen}
        detail={detail}
        items={selectedItems}
        onClose={() => setBulkOpen(false)}
        onDone={() => {
          setBulkOpen(false)
          execute()
        }}
      />
      <Modal
        open={naming}
        title={t('projects.queries.saveAs')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={create.isPending}
        onOk={() => form.submit()}
        onCancel={() => setNaming(false)}
        destroyOnHidden
      >
        <Form form={form} layout="vertical" onFinish={saveAs} initialValues={{ name: saved?.name ?? '', isShared: false }}>
          <Form.Item name="name" label={t('projects.queries.name')} rules={[{ required: true, whitespace: true, message: t('projects.queries.nameRequired') }]}>
            <Input maxLength={100} autoFocus />
          </Form.Item>
          <Form.Item name="isShared" label={t('projects.queries.shareLabel')} valuePropName="checked" extra={t('projects.queries.shareHint')}>
            <Switch />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}

interface ResultsPanelProps {
  result: ReturnType<typeof useRunQuery>['data']
  loading: boolean
  selected: string[]
  onSelect: (ids: string[]) => void
  meId: string | undefined
  meName: string | undefined
  /** The screen's labels by field, so system columns follow the UI language. */
  labels: Record<string, string>
  onOpen: (key: string) => void
  toolbar: ReactNode
}

function ResultsPanel({ result, loading, selected, onSelect, meId, meName, labels, onOpen, toolbar }: ResultsPanelProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const entries = result ? resultEntries(result, result.query.groupBy) : []
  const resultColumns = (result?.columns ?? []).map((c) => ({ ...c, label: labels[c.field] ?? c.label }))
  const groupLabel = resultColumns.find((c) => c.field === result?.query.groupBy)?.label ?? result?.query.groupBy
  const display = (field: string, v: unknown) => (v == null ? '' : field === 'assignee' && v === meId ? meName : String(v))

  const columns: ColumnsType<ResultEntry> = resultColumns.map((c, ci) => ({
    title: c.label,
    key: c.field,
    ellipsis: true,
    onCell: (e) => (e.group ? { colSpan: ci === 0 ? resultColumns.length : 0 } : {}),
    render: (_, e) => {
      if (e.group) {
        if (ci > 0) return null
        const sums = Object.entries(e.group.sums).map(([f, n]) => `${resultColumns.find((x) => x.field === f)?.label ?? f}: ${n}`)
        return (
          <span className="text-xs font-semibold uppercase tracking-wider" style={{ color: token.colorTextSecondary }}>
            {[`${groupLabel}: ${e.group.value ?? t('projects.queries.groupNone')}`, String(e.group.count), ...sums].join(' · ')}
          </span>
        )
      }
      return (
        <span className="tabular-nums" style={ci === 0 ? { paddingLeft: e.depth * 20 } : undefined}>
          {display(c.field, e.row!.values[c.field])}
        </span>
      )
    },
  }))

  return (
    <div className="flex flex-col overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
      {result && (
        <div className="flex flex-wrap items-center justify-between gap-3 border-x-0 border-t-0 border-b border-solid px-4 py-2" style={{ borderColor: token.colorBorderSecondary }}>
          <Typography.Text type="secondary" className="text-xs">
            {t('projects.queries.results', { count: result.total })}
            {result.truncated && ` · ${t('projects.queries.truncated', { count: result.rows.length })}`}
          </Typography.Text>
          {toolbar}
        </div>
      )}
      <div className="overflow-auto">
        <Table
          rowKey="key"
          size="middle"
          pagination={false}
          loading={loading}
          dataSource={entries}
          columns={columns}
          locale={{ emptyText: result ? t('projects.queries.empty') : t('projects.queries.notRun') }}
          rowSelection={{
            selectedRowKeys: selected,
            onChange: (keys) => onSelect(keys.map(String).filter((k) => !k.startsWith('group:'))),
            getCheckboxProps: (e) => ({ disabled: !e.row }),
            renderCell: (_checked, e, _i, node) => (e.row ? node : null),
          }}
          onRow={(e) =>
            e.row
              ? {
                  onClick: () => onOpen(e.row!.key),
                  className: 'cursor-pointer',
                  // Tree mode: the ancestors shown only to place a match are greyed.
                  style: e.row.matched ? undefined : { color: token.colorTextTertiary },
                }
              : { style: { background: token.colorFillAlter } }
          }
        />
      </div>
    </div>
  )
}
