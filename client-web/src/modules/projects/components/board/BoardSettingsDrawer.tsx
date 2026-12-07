import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Button, Checkbox, ColorPicker, Drawer, Form, Grid, Input, InputNumber, Modal, Select, Tabs, Typography, theme } from 'antd'
import type { Color } from 'antd/es/color-picker'
import { CloseOutlined, PlusOutlined } from '@ant-design/icons'
import { CARD_FIELDS, type BoardColumnDto, type BoardDto, type BoardLaneDto, type ProjectDetailDto } from '../../models'
import { useSavedQueries } from '../../hooks/useQueries'
import { asGroup, toFilter, type GroupNode } from '../../lib/queries'
import { FilterBuilder } from '../queries/FilterBuilder'
import { useFilterContext } from '../queries/filterContext'
import {
  useAddColumn,
  useAddLane,
  useDeleteBoard,
  useDeleteColumn,
  useDeleteLane,
  useMapColumnStates,
  useMoveColumn,
  useOrderLanes,
  useRenameLane,
  useUpdateBoard,
  useUpdateColumn,
} from '../../hooks/useBoards'
import { columnMoves, flattenColumns, laneName, type ColumnTarget } from '../../lib/boards'
import { moveId } from '../../lib/process'
import { ItemTypeMark } from '../ProcessMarks'
import { RowMenu } from '../process/RowMenu'
import { useProcessActions } from '../process/useProcessActions'

interface Props {
  board: BoardDto
  detail: ProjectDetailDto
  open: boolean
  onClose: () => void
  onDeleted: () => void
}

/** A board's settings, for the project's admins: name and card fields, the column tree, the lanes, the filter and style rules. */
export function BoardSettingsDrawer({ board, detail, open, onClose, onDeleted }: Props) {
  const { t } = useTranslation()
  const screens = Grid.useBreakpoint()
  return (
    <Drawer open={open} onClose={onClose} size={screens.lg ? 640 : '100%'} title={t('projects.boards.settings')} destroyOnHidden>
      <Tabs
        items={[
          { key: 'general', label: t('projects.process.general'), children: <GeneralTab board={board} detail={detail} onDeleted={onDeleted} /> },
          { key: 'columns', label: t('projects.boards.columns'), children: <ColumnsTab board={board} detail={detail} /> },
          { key: 'lanes', label: t('projects.boards.lanes'), children: <LanesTab board={board} /> },
          { key: 'filter', label: t('projects.boardFilter.tab'), children: <FilterTab board={board} detail={detail} /> },
        ]}
      />
    </Drawer>
  )
}

const levelTypes = (board: BoardDto, detail: ProjectDetailDto) =>
  detail.types.filter((type) => type.backlogLevelId === board.backlogLevelId).sort((a, b) => a.position - b.position)

function GeneralTab({ board, detail, onDeleted }: { board: BoardDto; detail: ProjectDetailDto; onDeleted: () => void }) {
  const { t } = useTranslation()
  const { run, confirmDelete } = useProcessActions()
  const update = useUpdateBoard()
  const remove = useDeleteBoard()
  const key = board.projectKey
  // The custom fields of the level's types.
  const fieldIds = new Set(levelTypes(board, detail).flatMap((type) => type.fields.map((f) => f.fieldId)))
  const options = [
    ...CARD_FIELDS.map((f) => ({ value: f as string, label: t(`projects.boards.cardFields.${f}`) })),
    ...detail.fields.filter((f) => fieldIds.has(f.id)).map((f) => ({ value: f.id, label: f.name })),
  ]

  return (
    <Form
      layout="vertical"
      initialValues={{ name: board.name, cardFields: board.cardFields }}
      onFinish={(v: { name: string; cardFields: string[] }) =>
        run(() => update.mutateAsync({ key, id: board.id, body: { name: v.name.trim(), cardFields: v.cardFields, filter: board.filter, styleRules: board.styleRules } }), t('projects.process.saved'))
      }
    >
      <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
        <Input maxLength={60} />
      </Form.Item>
      <Form.Item name="cardFields" label={t('projects.boards.cardFieldsLabel')} extra={t('projects.boards.cardFieldsHint')}>
        <Checkbox.Group className="grid grid-cols-1 gap-2 sm:grid-cols-2" options={options} />
      </Form.Item>
      <div className="flex flex-wrap justify-between gap-3">
        {!board.isDefault ? (
          <Button
            danger
            onClick={() =>
              confirmDelete(t('projects.boards.deleteConfirm'), board.name, async () => {
                await remove.mutateAsync({ key, id: board.id })
                onDeleted()
              })
            }
          >
            {t('projects.boards.delete')}
          </Button>
        ) : (
          <span />
        )}
        <Button type="primary" htmlType="submit" loading={update.isPending}>
          {t('common.save')}
        </Button>
      </div>
    </Form>
  )
}

interface ColumnForm {
  name: string
  color: string | Color | null
  wipLimit: number | null
  definitionOfDone: string | null
}

function ColumnsTab({ board, detail }: { board: BoardDto; detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { run, confirmDelete } = useProcessActions()
  const [editing, setEditing] = useState<{ parentId: string | null; column?: BoardColumnDto } | null>(null)
  const [form] = Form.useForm<ColumnForm>()
  const add = useAddColumn()
  const update = useUpdateColumn()
  const moveColumn = useMoveColumn()
  const remove = useDeleteColumn()
  const mapStates = useMapColumnStates()
  const ids = { key: board.projectKey, id: board.id }
  const flat = flattenColumns(board.columns)
  const types = levelTypes(board, detail)
  const unmapped = board.unmappedStates.map(({ itemTypeId, stateId }) => {
    const type = detail.types.find((x) => x.id === itemTypeId)
    return `${type?.name ?? '?'}: ${type?.states.find((s) => s.id === stateId)?.name ?? '?'}`
  })

  async function save(v: ColumnForm) {
    const body = {
      name: v.name.trim(),
      color: !v.color ? null : typeof v.color === 'string' ? v.color : v.color.toHexString(),
      wipLimit: v.wipLimit ?? null,
      definitionOfDone: v.definitionOfDone?.trim() || null,
    }
    const column = editing?.column
    const ok = column
      ? await run(() => update.mutateAsync({ ...ids, columnId: column.id, body }), t('projects.process.saved'))
      : await run(() => add.mutateAsync({ ...ids, body: { ...body, parentId: editing?.parentId ?? null } }), t('projects.process.saved'))
    if (ok) setEditing(null)
  }

  const go = (columnId: string, target: ColumnTarget) => run(() => moveColumn.mutateAsync({ ...ids, columnId, body: target }))

  function setMapping(column: BoardColumnDto, itemTypeId: string, stateId: string | undefined) {
    const body = column.mappings.filter((m) => m.itemTypeId !== itemTypeId)
    if (stateId) body.push({ itemTypeId, stateId })
    void run(() => mapStates.mutateAsync({ ...ids, columnId: column.id, body }))
  }

  return (
    <div className="flex flex-col gap-4">
      {unmapped.length > 0 && <Alert type="warning" showIcon title={t('projects.boards.unmapped')} description={unmapped.join(' · ')} />}
      <div className="flex justify-end">
        <Button icon={<PlusOutlined />} onClick={() => setEditing({ parentId: null })}>
          {t('projects.boards.addColumn')}
        </Button>
      </div>
      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
        {flat.map((entry) => {
          const { column, depth } = entry
          const moves = columnMoves(flat, entry)
          const leaf = column.children.length === 0
          return (
            <div
              key={column.id}
              className="flex flex-col gap-2 border-x-0 border-b border-t-0 border-solid py-2.5 pr-3 last:border-b-0"
              style={{ borderColor: token.colorBorderSecondary, paddingLeft: 12 + depth * 24 }}
            >
              <div className="flex items-center gap-2">
                <span
                  aria-hidden
                  className="inline-block h-2.5 w-2.5 shrink-0 rounded-full"
                  // The column's color is the user's choice.
                  style={{ background: column.color ?? token.colorFillSecondary }}
                />
                <span className="min-w-0 flex-1 truncate">{column.name}</span>
                {column.wipLimit != null && (
                  <Typography.Text type="secondary" className="text-xs tabular-nums">{t('projects.boards.wipShort', { limit: column.wipLimit })}</Typography.Text>
                )}
                <RowMenu
                  label={t('projects.process.moreActions', { name: column.name })}
                  items={[
                    { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ parentId: column.parentId, column }) },
                    { key: 'child', label: t('projects.boards.addChild'), onClick: () => setEditing({ parentId: column.id }) },
                    { key: 'up', label: t('projects.process.moveUp'), disabled: !moves.up, onClick: () => moves.up && go(column.id, moves.up) },
                    { key: 'down', label: t('projects.process.moveDown'), disabled: !moves.down, onClick: () => moves.down && go(column.id, moves.down) },
                    { key: 'indent', label: t('projects.boards.indent'), disabled: !moves.indent, onClick: () => moves.indent && go(column.id, moves.indent) },
                    { key: 'outdent', label: t('projects.boards.outdent'), disabled: !moves.outdent, onClick: () => moves.outdent && go(column.id, moves.outdent) },
                    { type: 'divider' },
                    {
                      key: 'delete',
                      danger: true,
                      label: t('common.delete'),
                      onClick: () =>
                        confirmDelete(t('projects.boards.deleteColumn'), leaf ? column.name : t('projects.boards.deleteGroupHint', { name: column.name }), () =>
                          remove.mutateAsync({ ...ids, columnId: column.id }),
                        ),
                    },
                  ]}
                />
              </div>
              {leaf && (
                <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                  {types.map((type) => (
                    <label key={type.id} className="flex min-w-0 items-center gap-2 text-sm">
                      <ItemTypeMark type={type} />
                      <span className="w-24 shrink-0 truncate">{type.name}</span>
                      <Select
                        size="small"
                        allowClear
                        className="min-w-0 flex-1"
                        aria-label={t('projects.boards.stateFor', { column: column.name, type: type.name })}
                        placeholder={t('projects.boards.noState')}
                        value={column.mappings.find((m) => m.itemTypeId === type.id)?.stateId}
                        onChange={(stateId?: string) => setMapping(column, type.id, stateId)}
                        options={type.states.filter((s) => s.category !== 'removed').map((s) => ({ value: s.id, label: s.name }))}
                      />
                    </label>
                  ))}
                </div>
              )}
            </div>
          )
        })}
      </div>
      <Modal
        open={!!editing}
        title={editing?.column ? t('projects.boards.editColumn') : t('projects.boards.addColumn')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={add.isPending || update.isPending}
        onOk={() => form.submit()}
        onCancel={() => setEditing(null)}
        destroyOnHidden
      >
        {editing && !editing.column && flat.find((f) => f.column.id === editing.parentId)?.column.children.length === 0 && (
          <Typography.Paragraph type="secondary">{t('projects.boards.childHint')}</Typography.Paragraph>
        )}
        <Form
          form={form}
          layout="vertical"
          onFinish={save}
          initialValues={{
            name: editing?.column?.name ?? '',
            color: editing?.column?.color ?? null,
            wipLimit: editing?.column?.wipLimit ?? null,
            definitionOfDone: editing?.column?.definitionOfDone ?? '',
          }}
        >
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
          <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
            <Form.Item name="color" label={t('projects.process.color')}>
              <ColorPicker format="hex" showText allowClear />
            </Form.Item>
            <Form.Item name="wipLimit" label={t('projects.boards.wipLimit')} extra={t('projects.boards.wipHint')}>
              <InputNumber min={1} precision={0} className="w-full" />
            </Form.Item>
          </div>
          <Form.Item name="definitionOfDone" label={t('projects.boards.definitionOfDone')}>
            <Input.TextArea maxLength={1000} autoSize={{ minRows: 2, maxRows: 6 }} />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}

function LanesTab({ board }: { board: BoardDto }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { run, confirmDelete, moveItems } = useProcessActions()
  const [naming, setNaming] = useState<BoardLaneDto | 'new' | null>(null)
  const [form] = Form.useForm<{ name: string }>()
  const add = useAddLane()
  const rename = useRenameLane()
  const order = useOrderLanes()
  const remove = useDeleteLane()
  const ids = { key: board.projectKey, id: board.id }
  const lanes = [...board.lanes].sort((a, b) => a.position - b.position)

  async function save({ name }: { name: string }) {
    const ok =
      naming === 'new'
        ? await run(() => add.mutateAsync({ ...ids, name: name.trim() }), t('projects.process.saved'))
        : await run(() => rename.mutateAsync({ ...ids, laneId: (naming as BoardLaneDto).id, name: name.trim() }), t('projects.process.saved'))
    if (ok) setNaming(null)
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex justify-end">
        <Button icon={<PlusOutlined />} onClick={() => setNaming('new')}>
          {t('projects.boards.addLane')}
        </Button>
      </div>
      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
        {lanes.map((lane, index) => (
          <div
            key={lane.id}
            className="flex items-center gap-2 border-x-0 border-b border-t-0 border-solid px-3 py-2.5 last:border-b-0"
            style={{ borderColor: token.colorBorderSecondary }}
          >
            <span className="min-w-0 flex-1 truncate">{laneName(lane, t)}</span>
            {lane.isDefault && <Typography.Text type="secondary" className="text-xs">{t('projects.process.default')}</Typography.Text>}
            <RowMenu
              label={t('projects.process.moreActions', { name: laneName(lane, t) })}
              items={[
                { key: 'rename', label: t('projects.process.rename'), onClick: () => setNaming(lane) },
                ...moveItems(index, lanes.length, (delta) =>
                  run(() => order.mutateAsync({ ...ids, ids: moveId(lanes.map((l) => l.id), index, delta) })),
                ),
                ...(lane.isDefault
                  ? []
                  : [
                      { type: 'divider' as const },
                      {
                        key: 'delete',
                        danger: true,
                        label: t('common.delete'),
                        onClick: () =>
                          confirmDelete(t('projects.boards.deleteLane'), t('projects.boards.deleteLaneHint', { name: lane.name }), () =>
                            remove.mutateAsync({ ...ids, laneId: lane.id }),
                          ),
                      },
                    ]),
              ]}
            />
          </div>
        ))}
      </div>
      <Modal
        open={!!naming}
        title={naming === 'new' ? t('projects.boards.addLane') : t('projects.boards.renameLane')}
        okText={t('common.save')}
        cancelText={t('common.cancel')}
        confirmLoading={add.isPending || rename.isPending}
        onOk={() => form.submit()}
        onCancel={() => setNaming(null)}
        destroyOnHidden
      >
        <Form form={form} layout="vertical" onFinish={save} initialValues={{ name: naming && naming !== 'new' ? laneName(naming, t) : '' }}>
          <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
            <Input maxLength={60} autoFocus />
          </Form.Item>
        </Form>
      </Modal>
    </div>
  )
}

/** Which cards the board shows, and the color rules: the same query trees as the queries screen. */
function FilterTab({ board, detail }: { board: BoardDto; detail: ProjectDetailDto }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { run } = useProcessActions()
  const update = useUpdateBoard()
  const ctx = useFilterContext(detail)
  const { data: saved = [] } = useSavedQueries(board.projectKey)
  const [filter, setFilter] = useState<GroupNode>(asGroup(board.filter))
  const [rules, setRules] = useState(board.styleRules.map((r) => ({ color: r.color, filter: asGroup(r.filter) })))
  const setRule = (i: number, patch: Partial<(typeof rules)[number]>) => setRules(rules.map((r, j) => (j === i ? { ...r, ...patch } : r)))

  const save = () =>
    run(
      () =>
        update.mutateAsync({
          key: board.projectKey,
          id: board.id,
          body: {
            name: board.name,
            cardFields: board.cardFields,
            filter: toFilter(filter),
            styleRules: rules.map((r) => ({ color: r.color, filter: toFilter(r.filter) ?? { and: [] } })),
          },
        }),
      t('projects.process.saved'),
    )

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-col gap-2">
        <Typography.Text strong>{t('projects.boardFilter.filter')}</Typography.Text>
        <Typography.Text type="secondary" className="text-xs">{t('projects.boardFilter.filterHint')}</Typography.Text>
        {saved.length > 0 && (
          <Select
            className="w-full sm:w-72"
            aria-label={t('projects.boardFilter.useSaved')}
            placeholder={t('projects.boardFilter.useSaved')}
            value={null}
            onChange={(id: string) => setFilter(asGroup(saved.find((q) => q.id === id)?.query.filter))}
            options={saved.map((q) => ({ value: q.id, label: q.name }))}
          />
        )}
        <FilterBuilder value={filter} onChange={setFilter} ctx={ctx} />
      </div>
      <div className="flex flex-col gap-2">
        <div className="flex items-center justify-between gap-2">
          <Typography.Text strong>{t('projects.boardFilter.styles')}</Typography.Text>
          <Button
            size="small"
            icon={<PlusOutlined />}
            disabled={rules.length >= 20}
            onClick={() => setRules([...rules, { color: token.colorWarning, filter: { and: [] } }])}
          >
            {t('projects.boardFilter.addRule')}
          </Button>
        </div>
        <Typography.Text type="secondary" className="text-xs">{t('projects.boardFilter.stylesHint')}</Typography.Text>
        {rules.map((rule, i) => (
          <div key={i} className="flex flex-col gap-2 rounded-lg p-2" style={{ border: `1px solid ${token.colorBorderSecondary}` }}>
            <div className="flex items-center gap-2">
              <span className="flex-1 text-sm">{t('projects.boardFilter.rule', { n: i + 1 })}</span>
              <ColorPicker
                size="small"
                format="hex"
                aria-label={t('projects.boardFilter.color')}
                value={rule.color}
                onChange={(c) => setRule(i, { color: c.toHexString() })}
              />
              <Button
                size="small"
                type="text"
                icon={<CloseOutlined />}
                aria-label={t('projects.boardFilter.removeRule', { n: i + 1 })}
                onClick={() => setRules(rules.filter((_, j) => j !== i))}
              />
            </div>
            <FilterBuilder value={rule.filter} onChange={(f) => setRule(i, { filter: f })} ctx={ctx} />
          </div>
        ))}
      </div>
      <div className="flex justify-end">
        <Button type="primary" loading={update.isPending} onClick={() => void save()}>
          {t('common.save')}
        </Button>
      </div>
    </div>
  )
}
