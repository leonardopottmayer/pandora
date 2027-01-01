import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { Button, Dropdown, Space, Table, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { usePrivacyToggle } from '@/components/privacy'
import { PageHeading } from '@/components/settings/PageHeading'
import type { CollectionDto, CollectionTotalDto } from '../../models'
import { formatMoney } from '../../lib/format'
import { useCollections } from '../../hooks/useCollections'
import { TagLabel } from '../tags/TagLabel'
import { CollectionFormModal } from './CollectionFormModal'
import { useConfirmDeleteCollection } from './useConfirmDeleteCollection'

export function CollectionsListPage() {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const privacyToggle = usePrivacyToggle()
  const { data: collections = [], isLoading } = useCollections()
  const [formOpen, setFormOpen] = useState(false)
  const [editing, setEditing] = useState<CollectionDto | null>(null)
  const confirmDelete = useConfirmDeleteCollection()

  function openForm(collection: CollectionDto | null) {
    setEditing(collection)
    setFormOpen(true)
  }

  /** One line per currency; a dash when nothing in the collection counts. */
  const amounts = (collection: CollectionDto, pick: (total: CollectionTotalDto) => number) => (
    <span className="flex flex-col tabular-nums">
      {collection.totals.length === 0
        ? '—'
        : collection.totals.map((total) => <span key={total.currency}>{formatMoney(pick(total), total.currency)}</span>)}
    </span>
  )

  const columns: ColumnsType<CollectionDto> = [
    {
      title: t('finances.collections.name'),
      dataIndex: 'name',
      render: (name: string, c) => (
        <span className="flex min-w-0 flex-col">
          <TagLabel name={name} color={c.color} />
          <Typography.Text type="secondary" className="text-xs">
            {t('finances.transactions.count', { count: c.transactionCount })}
          </Typography.Text>
        </span>
      ),
    },
    {
      key: 'spent',
      title: t('finances.collections.spent'),
      width: 150,
      align: 'right',
      responsive: ['md'],
      render: (_, c) => amounts(c, (total) => total.spent),
    },
    {
      key: 'earned',
      title: t('finances.collections.earned'),
      width: 150,
      align: 'right',
      responsive: ['md'],
      render: (_, c) => amounts(c, (total) => total.earned),
    },
    {
      key: 'balance',
      title: t('finances.collections.balance'),
      width: 130,
      align: 'right',
      render: (_, c) => amounts(c, (total) => total.balance),
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, c) => (
        // The row opens the collection; its menu must not.
        <span onClick={(event) => event.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => openForm(c) },
                { type: 'divider' },
                { key: 'delete', label: t('common.delete'), danger: true, onClick: () => confirmDelete(c) },
              ],
            }}
          >
            <Button
              type="text"
              size="small"
              icon={<EllipsisOutlined />}
              aria-label={t('finances.collections.moreActions', { name: c.name })}
            />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.collections')} description={t('finances.collections.subtitle')} />
        <Space wrap>
          {privacyToggle}
          <Button type="primary" icon={<PlusOutlined />} onClick={() => openForm(null)}>
            {t('finances.collections.new')}
          </Button>
        </Space>
      </div>
      <div
        className="overflow-hidden rounded-xl"
        style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
      >
        <Table
          rowKey="id"
          loading={isLoading}
          dataSource={collections}
          columns={columns}
          tableLayout="fixed"
          size="middle"
          pagination={false}
          onRow={(c) => ({ onClick: () => navigate(`/finances/collections/${c.id}`), className: 'cursor-pointer' })}
          locale={{ emptyText: t('finances.collections.empty') }}
        />
      </div>
      <CollectionFormModal open={formOpen} collection={editing} onClose={() => setFormOpen(false)} />
    </div>
  )
}
