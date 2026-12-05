import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { App, Button, Dropdown, Segmented, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { toErrorMessage } from '@/lib/api/envelope'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { GoalFormModal } from '../components/GoalFormModal'
import { useDeleteGoal, useGoals, useSetGoalArchived } from '../hooks/useGoals'
import { useGoalFormat } from '../hooks/useGoalFormat'
import { DAY, targetOn } from '../lib/goals'
import type { GoalDto } from '../models'

/** All goals (`/goals/all`): the active ones or the archived ones, to edit, archive or delete. */
export function GoalsAllPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { message, modal } = App.useApp()
  const navigate = useNavigate()
  const { timeZone } = usePreferences()
  const today = todayIn(timeZone).format(DAY)
  const f = useGoalFormat()
  const [archived, setArchived] = useState(false)
  const [editing, setEditing] = useState<GoalDto | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const { data, isLoading } = useGoals(archived)
  const setGoalArchived = useSetGoalArchived()
  const deleteGoal = useDeleteGoal()
  const items = data ?? []

  function openForm(goal: GoalDto | null) {
    setEditing(goal)
    setFormOpen(true)
  }

  async function toggleArchived(goal: GoalDto) {
    try {
      await setGoalArchived.mutateAsync({ id: goal.id, archived: !goal.archivedAt })
      message.success(t(goal.archivedAt ? 'goals.unarchived' : 'goals.archived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('goals.saveError')))
    }
  }

  function confirmDelete(goal: GoalDto) {
    modal.confirm({
      title: t('goals.deleteConfirm'),
      content: goal.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await deleteGoal.mutateAsync(goal.id)
          message.success(t('goals.deleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('goals.saveError')))
          throw err
        }
      },
    })
  }

  const columns: ColumnsType<GoalDto> = [
    {
      title: t('goals.form.name'),
      key: 'name',
      render: (_, g) => {
        const target = targetOn(g, today)
        return (
          <div className="flex min-w-0 items-center gap-2">
            <span className="h-2.5 w-2.5 shrink-0 rounded-full" style={{ background: g.color ?? token.colorPrimary }} />
            <div className="flex min-w-0 flex-col">
              <span className="truncate">{g.name}</span>
              <Typography.Text type="secondary" className="truncate text-xs">
                {`${t(`goals.kinds.${g.kind}`)} · ${f.sentence(g, target?.target ?? null, target?.targetMax ?? null)}`}
              </Typography.Text>
            </div>
          </div>
        )
      },
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, g) => (
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => openForm(g) },
                { key: 'archive', label: t(g.archivedAt ? 'goals.unarchive' : 'goals.archive'), onClick: () => toggleArchived(g) },
                { type: 'divider' },
                { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(g) },
              ],
            }}
          >
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('goals.moreActions', { name: g.name })} />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.goalsAll')} description={t('goals.allSubtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
          {t('goals.new')}
        </Button>
      </div>

      <Segmented
        className="self-start"
        value={archived ? 'archived' : 'active'}
        onChange={(v) => setArchived(v === 'archived')}
        options={[
          { value: 'active', label: t('goals.activeTab') },
          { value: 'archived', label: t('goals.archivedTab') },
        ]}
      />

      <div className="overflow-hidden rounded-xl" style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}>
        <Table
          rowKey="id"
          loading={isLoading}
          dataSource={items}
          columns={columns}
          tableLayout="fixed"
          size="middle"
          pagination={false}
          onRow={(g) => ({ onClick: () => navigate(`/goals/${g.id}`), className: 'cursor-pointer' })}
          locale={{ emptyText: t('goals.emptyAll') }}
        />
        <Typography.Text
          type="secondary"
          className="block px-4 py-2 text-xs tabular-nums"
          style={{ borderTop: `1px solid ${token.colorBorderSecondary}` }}
        >
          {t('goals.count', { count: items.length })}
        </Typography.Text>
      </div>

      <GoalFormModal open={formOpen} goal={editing} onClose={() => setFormOpen(false)} />
    </div>
  )
}
