import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Button, Checkbox, ColorPicker, Form, Input, Modal, Select, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import type { Color } from 'antd/es/color-picker'
import { PlusOutlined } from '@ant-design/icons'
import { STATE_CATEGORIES, type ItemTypeDto, type StateCategory, type StateDto } from '../../models'
import { useCreateState, useDeleteState, useOrderStates, useSetTransitions, useUpdateState } from '../../hooks/useProjects'
import { moveId } from '../../lib/process'
import { StateLabel } from '../ProcessMarks'
import { RowMenu } from './RowMenu'
import { useProcessActions } from './useProcessActions'

const sorted = (type: ItemTypeDto) => [...type.states].sort((a, b) => a.position - b.position)

/** The type's states in workflow order, each with its category. */
export function TypeStatesEditor({ projectKey: key, type }: { projectKey: string; type: ItemTypeDto }) {
  const { t } = useTranslation()
  const { run, moveItems, modal } = useProcessActions()
  const [editing, setEditing] = useState<StateDto | 'new' | null>(null)
  const order = useOrderStates()
  const remove = useDeleteState()
  const states = sorted(type)

  // Items in the deleted state move to another one, so the user picks which; the same category comes first.
  function confirmDelete(state: StateDto) {
    const others = states.filter((s) => s.id !== state.id)
    let moveTo = (others.find((s) => s.category === state.category) ?? others[0])?.id
    modal.confirm({
      title: t('projects.process.deleteState', { name: state.name }),
      content: (
        <div className="flex flex-col gap-2">
          <Typography.Text type="secondary">{t('projects.process.moveItemsTo')}</Typography.Text>
          <Select
            className="w-full"
            defaultValue={moveTo}
            onChange={(id: string) => (moveTo = id)}
            aria-label={t('projects.process.moveItemsTo')}
            options={others.map((s) => ({ value: s.id, label: <StateLabel state={s} /> }))}
          />
        </div>
      ),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: () => run(() => remove.mutateAsync({ key, typeId: type.id, id: state.id, moveTo }), t('projects.process.deleted')),
    })
  }

  const columns: ColumnsType<StateDto> = [
    {
      key: 'name',
      render: (_, state) => (
        <div className="flex min-w-0 flex-col">
          <StateLabel state={state} />
          <Typography.Text type="secondary" className="text-xs">{t(`projects.categories.${state.category}`)}</Typography.Text>
        </div>
      ),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, state, index) => (
        <RowMenu
          label={t('projects.process.moreActions', { name: state.name })}
          items={[
            { key: 'edit', label: t('common.edit'), onClick: () => setEditing(state) },
            ...moveItems(index, states.length, (delta) =>
              run(() => order.mutateAsync({ key, typeId: type.id, ids: moveId(states.map((s) => s.id), index, delta) })),
            ),
            { type: 'divider' },
            { key: 'delete', danger: true, label: t('common.delete'), disabled: states.length < 2, onClick: () => confirmDelete(state) },
          ]}
        />
      ),
    },
  ]

  return (
    <div className="flex flex-col gap-3">
      <Typography.Text type="secondary">{t('projects.process.statesHint')}</Typography.Text>
      <Table
        rowKey="id"
        size="small"
        tableLayout="fixed"
        showHeader={false}
        pagination={false}
        dataSource={states}
        columns={columns}
        onRow={(state) => ({ onClick: () => setEditing(state), className: 'cursor-pointer' })}
      />
      <Button icon={<PlusOutlined />} className="w-fit" onClick={() => setEditing('new')}>
        {t('projects.process.newState')}
      </Button>
      {editing && <StateModal projectKey={key} type={type} state={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
    </div>
  )
}

interface StateForm {
  name: string
  color: string | Color
  category: StateCategory
}

function StateModal({ projectKey: key, type, state, onClose }: { projectKey: string; type: ItemTypeDto; state: StateDto | null; onClose: () => void }) {
  const { t } = useTranslation()
  const { run } = useProcessActions()
  const [form] = Form.useForm<StateForm>()
  const create = useCreateState()
  const update = useUpdateState()

  async function save(v: StateForm) {
    const body = { name: v.name.trim(), color: typeof v.color === 'string' ? v.color : v.color.toHexString(), category: v.category }
    const ok = state
      ? await run(() => update.mutateAsync({ key, typeId: type.id, id: state.id, body }), t('projects.process.saved'))
      : await run(() => create.mutateAsync({ key, typeId: type.id, body }), t('projects.process.saved'))
    if (ok) onClose()
  }

  return (
    <Modal
      open
      title={state ? t('projects.process.editState') : t('projects.process.newState')}
      okText={t('common.save')}
      cancelText={t('common.cancel')}
      confirmLoading={create.isPending || update.isPending}
      onOk={() => form.submit()}
      onCancel={onClose}
    >
      <Form
        form={form}
        layout="vertical"
        onFinish={save}
        initialValues={{ name: state?.name, color: state?.color ?? '#8c8c8c', category: state?.category ?? 'in-progress' }}
      >
        <Form.Item name="name" label={t('projects.process.name')} rules={[{ required: true, whitespace: true, message: t('projects.process.nameRequired') }]}>
          <Input maxLength={60} autoFocus />
        </Form.Item>
        <div className="grid grid-cols-1 gap-x-3 sm:grid-cols-2">
          <Form.Item name="category" label={t('projects.process.category')} extra={t('projects.process.categoryHint')}>
            <Select options={STATE_CATEGORIES.map((c) => ({ value: c, label: t(`projects.categories.${c}`) }))} />
          </Form.Item>
          <Form.Item name="color" label={t('projects.process.color')}>
            <ColorPicker format="hex" showText />
          </Form.Item>
        </div>
      </Form>
    </Modal>
  )
}

const pair = (from: string, to: string) => `${from}>${to}`

/** Which moves the workflow allows, as a from × to grid, and the reasons each move offers. */
export function TypeTransitionsEditor({ projectKey: key, type }: { projectKey: string; type: ItemTypeDto }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { run } = useProcessActions()
  const save = useSetTransitions()
  const states = sorted(type)
  // The draft: a key per allowed move, with its reasons.
  const [moves, setMoves] = useState(() => new Map(type.transitions.map((tr) => [pair(tr.fromStateId, tr.toStateId), tr.reasons])))
  const checked = states.flatMap((from) => states.filter((to) => moves.has(pair(from.id, to.id))).map((to) => ({ from, to })))

  function toggle(from: string, to: string, on: boolean) {
    setMoves((m) => {
      const next = new Map(m)
      if (on) next.set(pair(from, to), [])
      else next.delete(pair(from, to))
      return next
    })
  }

  const cell = { borderColor: token.colorBorderSecondary }

  return (
    <div className="flex flex-col gap-4">
      <Alert type="info" showIcon title={t(checked.length ? 'projects.process.transitionsHint' : 'projects.process.anyMove')} />
      <div className="overflow-x-auto">
        <table className="border-collapse text-sm">
          <thead>
            <tr>
              <th className="p-2 text-left text-xs font-normal" style={{ color: token.colorTextSecondary }}>
                {t('projects.process.fromTo')}
              </th>
              {states.map((to) => (
                <th key={to.id} className="max-w-24 truncate p-2 text-xs font-medium" title={to.name}>
                  {to.name}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {states.map((from) => (
              <tr key={from.id} className="border-x-0 border-b-0 border-t border-solid" style={cell}>
                <th className="max-w-32 p-2 text-left font-normal">
                  <StateLabel state={from} />
                </th>
                {states.map((to) => (
                  <td key={to.id} className="p-2 text-center">
                    {from.id === to.id ? (
                      <span style={{ color: token.colorTextQuaternary }}>—</span>
                    ) : (
                      <Checkbox
                        checked={moves.has(pair(from.id, to.id))}
                        onChange={(e) => toggle(from.id, to.id, e.target.checked)}
                        aria-label={`${from.name} → ${to.name}`}
                      />
                    )}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {checked.length > 0 && (
        <div className="flex flex-col gap-2">
          <Typography.Text strong>{t('projects.process.reasons')}</Typography.Text>
          <Typography.Text type="secondary">{t('projects.process.reasonsHint')}</Typography.Text>
          {checked.map(({ from, to }) => (
            <div key={pair(from.id, to.id)} className="grid grid-cols-1 items-center gap-1 sm:grid-cols-[minmax(0,200px)_1fr] sm:gap-3">
              <span className="truncate text-sm">{from.name} → {to.name}</span>
              <Select
                mode="tags"
                tokenSeparators={[',']}
                open={false}
                suffix={null}
                value={moves.get(pair(from.id, to.id))}
                onChange={(reasons: string[]) => setMoves((m) => new Map(m).set(pair(from.id, to.id), reasons.map((r) => r.trim().slice(0, 60)).filter(Boolean)))}
                aria-label={t('projects.process.reasonsFor', { from: from.name, to: to.name })}
              />
            </div>
          ))}
        </div>
      )}

      <div className="flex justify-end">
        <Button
          type="primary"
          loading={save.isPending}
          onClick={() =>
            run(
              () =>
                save.mutateAsync({
                  key,
                  typeId: type.id,
                  body: checked.map(({ from, to }) => ({ fromStateId: from.id, toStateId: to.id, reasons: moves.get(pair(from.id, to.id)) ?? [] })),
                }),
              t('projects.process.saved'),
            )
          }
        >
          {t('common.save')}
        </Button>
      </div>
    </div>
  )
}
