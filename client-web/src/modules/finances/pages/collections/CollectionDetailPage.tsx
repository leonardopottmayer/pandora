import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { App, Breadcrumb, Button, Dropdown, Empty, Progress, Skeleton, Table, Tag, Typography, theme } from 'antd'
import type { ColumnsType } from 'antd/es/table'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { usePrivacyToggle } from '@/components/privacy'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { CollectionTotalDto, TransactionDto } from '../../models'
import { TRANSACTION_STATUS_META, kindDirection, transactionKindLabelKey } from '../../lib/enums'
import { formatDate, formatMoney } from '../../lib/format'
import { CurrencyAmount } from '../../components/CurrencyAmount'
import { StatTile } from '../../components/StatTile'
import { TransactionDetailDrawer } from '../../components/TransactionDetailDrawer'
import { useAccountNames } from '../../hooks/useAccounts'
import { useCardNames } from '../../hooks/useCards'
import { useCategoryColors, useCategoryNames } from '../../hooks/useCategories'
import { useCollection, useRemoveCollectionTransactions } from '../../hooks/useCollections'
import { useAllTransactions } from '../../hooks/useTransactions'
import { TagLabel } from '../tags/TagLabel'
import { TransactionFormModal } from '../transactions/TransactionFormModal'
import { CollectionFormModal } from './CollectionFormModal'
import { useConfirmDeleteCollection } from './useConfirmDeleteCollection'

/** One collection: what it adds up to, where the money went, and its transactions. */
export function CollectionDetailPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const privacyToggle = usePrivacyToggle()
  const { id = '' } = useParams<{ id: string }>()

  const { data: collection, isLoading } = useCollection(id)
  const { data: transactions, isLoading: loadingTx } = useAllTransactions({ collections: [id] })
  const categoryNames = useCategoryNames()
  const categoryColors = useCategoryColors()
  const accountNames = useAccountNames()
  const cardNames = useCardNames()
  const remove = useRemoveCollectionTransactions()
  const confirmDelete = useConfirmDeleteCollection(() => navigate('/finances/collections'))

  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState(false)
  const [detailId, setDetailId] = useState<string | null>(null)

  async function handleRemove(tx: TransactionDto) {
    try {
      await remove.mutateAsync({ id, transactionIds: [tx.id] })
      message.success(t('finances.collections.removed'))
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.collections.linkError')))
    }
  }

  if (isLoading) return <Skeleton active />
  if (!collection) return <Empty className="mt-16" image={Empty.PRESENTED_IMAGE_SIMPLE} />

  const { totals } = collection
  /** The currency shows in the label only when there is more than one. */
  const label = (key: 'spent' | 'earned' | 'balance' | 'byCategory', total: CollectionTotalDto) =>
    totals.length > 1 ? `${t(`finances.collections.${key}`)} · ${total.currency}` : t(`finances.collections.${key}`)
  const money = (amount: number, currency: string) => <span className="tabular-nums">{formatMoney(amount, currency)}</span>

  const columns: ColumnsType<TransactionDto> = [
    {
      title: t('finances.transactions.occurredOn'),
      dataIndex: 'occurredOn',
      width: 110,
      responsive: ['md'],
      render: (value: string) => <span className="tabular-nums">{formatDate(value)}</span>,
      sorter: (a, b) => a.occurredOn.localeCompare(b.occurredOn),
      defaultSortOrder: 'descend',
    },
    {
      title: t('finances.transactions.description'),
      dataIndex: 'description',
      render: (_, tx) => {
        const categoryId = tx.systemCategoryId ?? tx.userCategoryId
        const voided = tx.status === 'void'
        const details = [
          (categoryId && categoryNames.get(categoryId)) || t(transactionKindLabelKey(tx.kind)),
          tx.cardId ? cardNames.get(tx.cardId) : tx.accountId ? accountNames.get(tx.accountId) : null,
          tx.installmentPlanId && tx.installmentNumber != null && t('finances.transactions.installmentN', { n: tx.installmentNumber }),
        ].filter(Boolean)
        return (
          <div className="flex min-w-0 flex-col">
            <span className="flex min-w-0 items-center gap-2">
              <Typography.Text delete={voided} type={voided ? 'secondary' : undefined} className="truncate">
                {tx.description}
              </Typography.Text>
              {tx.status === 'pending' && <Tag color="gold">{t(TRANSACTION_STATUS_META.pending.labelKey)}</Tag>}
            </span>
            <Typography.Text type="secondary" className="block truncate text-xs">
              {/* The date column hides on a narrow screen; the date moves here. */}
              <span className="md:hidden">{formatDate(tx.occurredOn)} · </span>
              {details.join(' · ')}
            </Typography.Text>
          </div>
        )
      },
    },
    {
      title: t('finances.transactions.amount'),
      dataIndex: 'amount',
      width: 124,
      align: 'right',
      render: (_, tx) => (
        <span className="tabular-nums">
          <CurrencyAmount
            amount={tx.amount}
            currency={tx.currency}
            direction={tx.status === 'void' ? undefined : kindDirection(tx.kind)}
          />
        </span>
      ),
      sorter: (a, b) => a.amount - b.amount,
    },
    {
      key: 'actions',
      width: 48,
      align: 'right',
      render: (_, tx) => (
        // The row opens the transaction; its menu must not.
        <span onClick={(event) => event.stopPropagation()}>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'open', label: t('finances.transactions.open'), onClick: () => setDetailId(tx.id) },
                { key: 'remove', label: t('finances.collections.remove'), onClick: () => void handleRemove(tx) },
              ],
            }}
          >
            <Button
              type="text"
              size="small"
              icon={<EllipsisOutlined />}
              aria-label={t('finances.transactions.moreActions', { description: tx.description })}
            />
          </Dropdown>
        </span>
      ),
    },
  ]

  return (
    <div className="mx-auto flex w-full min-w-0 max-w-5xl flex-col gap-6">
      <Breadcrumb
        items={[{ title: <Link to="/finances/collections">{t('nav.collections')}</Link> }, { title: collection.name }]}
      />

      <div className="flex flex-wrap items-start justify-between gap-3">
        <Typography.Title level={4} className="!mb-0 min-w-0">
          <TagLabel name={collection.name} color={collection.color} />
        </Typography.Title>
        <span className="flex items-center gap-1">
          {privacyToggle}
          <Button type="primary" icon={<PlusOutlined />} onClick={() => setAdding(true)}>
            {t('finances.transactions.new')}
          </Button>
          <Dropdown
            trigger={['click']}
            placement="bottomRight"
            menu={{
              items: [
                { key: 'edit', label: t('common.edit'), onClick: () => setEditing(true) },
                { type: 'divider' },
                { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(collection) },
              ],
            }}
          >
            <Button
              icon={<EllipsisOutlined />}
              aria-label={t('finances.collections.moreActions', { name: collection.name })}
            />
          </Dropdown>
        </span>
      </div>

      {totals.map((total) => (
        <div key={total.currency} className="flex flex-wrap gap-3">
          <StatTile label={label('spent', total)} value={money(total.spent, total.currency)} />
          <StatTile label={label('earned', total)} value={money(total.earned, total.currency)} />
          <StatTile
            label={label('balance', total)}
            value={
              <span style={{ color: total.balance < 0 ? token.colorError : undefined }}>
                {money(total.balance, total.currency)}
              </span>
            }
          />
        </div>
      ))}

      {totals
        .filter((total) => total.categories.length > 0)
        .map((total) => {
          const sum = total.categories.reduce((acc, c) => acc + c.amount, 0)
          return (
            <SettingsSection key={total.currency} title={label('byCategory', total)} bodyClassName="flex flex-col gap-3 px-4 py-3">
              {total.categories.map((c) => (
                <div key={c.categoryId ?? 'none'} className="flex flex-col">
                  <span className="flex items-baseline justify-between gap-3">
                    <Typography.Text className="truncate">
                      {c.categoryId
                        ? (categoryNames.get(c.categoryId) ?? t('finances.charts.otherCategory'))
                        : t('finances.charts.noCategory')}
                    </Typography.Text>
                    <span className="shrink-0">
                      {money(c.amount, total.currency)}{' '}
                      <Typography.Text type="secondary" className="text-xs tabular-nums">
                        {Math.round((c.amount / sum) * 100)}%
                      </Typography.Text>
                    </span>
                  </span>
                  <Progress
                    aria-hidden
                    percent={(c.amount / sum) * 100}
                    showInfo={false}
                    size="small"
                    strokeColor={(c.categoryId && categoryColors.get(c.categoryId)) || token.colorPrimary}
                  />
                </div>
              ))}
            </SettingsSection>
          )
        })}

      <SettingsSection title={t('nav.transactions')}>
        <Table
          rowKey="id"
          loading={loadingTx}
          dataSource={transactions}
          columns={columns}
          tableLayout="fixed"
          size="middle"
          pagination={false}
          onRow={(tx) => ({ onClick: () => setDetailId(tx.id), className: 'cursor-pointer' })}
          locale={{
            emptyText: (
              <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('finances.collections.noTransactions')}>
                <Button onClick={() => navigate('/finances/transactions')}>{t('finances.collections.goSelect')}</Button>
              </Empty>
            ),
          }}
        />
      </SettingsSection>

      <CollectionFormModal open={editing} collection={collection} onClose={() => setEditing(false)} />
      <TransactionFormModal open={adding} defaultCollectionId={collection.id} onClose={() => setAdding(false)} />
      <TransactionDetailDrawer transactionId={detailId} onClose={() => setDetailId(null)} />
    </div>
  )
}
