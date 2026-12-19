import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { usePrivacyToggle } from '@/components/privacy'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { App, Breadcrumb, Button, Dropdown, Empty, Skeleton, Spin, Tag, Typography, theme } from 'antd'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import type { Dayjs } from 'dayjs'
import { todayIn } from '@/lib/today'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { SUPPORTED_BANKS, type TransactionDto } from '../../models'
import { ACCOUNT_TYPE_META, kindDirection, transactionKindLabelKey } from '../../lib/enums'
import { formatDay, formatMoney } from '../../lib/format'
import { CurrencyAmount } from '../../components/CurrencyAmount'
import { EntityTags } from '../../components/EntityTags'
import { EnumTag } from '../../components/EnumTag'
import { MonthNavigator } from '../../components/MonthNavigator'
import { StatTile } from '../../components/StatTile'
import { TransactionDetailDrawer } from '../../components/TransactionDetailDrawer'
import { PositionDetailDrawer } from '../../components/PositionDetailDrawer'
import { PositionRow } from '../../components/PositionRow'
import {
  useAccount,
  useAccountBalance,
  useAllAccountTransactions,
  useDeleteAccount,
  useSetAccountArchived,
} from '../../hooks/useAccounts'
import { useCategoryNames } from '../../hooks/useCategories'
import { useAssetClassMap, usePositions } from '../../hooks/useInvestments'
import { TransactionFormModal } from '../transactions/TransactionFormModal'
import { PositionFormModal } from '../investments/PositionFormModal'
import { AccountFormModal } from './AccountFormModal'

export function AccountDetailPage() {
  const { timeZone } = usePreferences()
  const { t } = useTranslation()
  const privacyToggle = usePrivacyToggle()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const { id = '' } = useParams<{ id: string }>()

  const [month, setMonth] = useState<Dayjs>(() => todayIn(timeZone).startOf('month'))
  const [editing, setEditing] = useState(false)
  const [adding, setAdding] = useState(false)
  const [detailId, setDetailId] = useState<string | null>(null)
  const [positionId, setPositionId] = useState<string | null>(null)
  const [addingPosition, setAddingPosition] = useState(false)

  const { data: account, isLoading: loadingAccount } = useAccount(id)
  const { data: balance } = useAccountBalance(id)
  const { data: transactions, isLoading: loadingTx } = useAllAccountTransactions(id, {
    from: month.format('YYYY-MM-DD'),
    to: month.endOf('month').format('YYYY-MM-DD'),
  })
  const categoryNames = useCategoryNames()
  const { data: positions } = usePositions({ accountId: id })
  const assetClasses = useAssetClassMap()
  const deleteMutation = useDeleteAccount()
  const archiveMutation = useSetAccountArchived()

  const currency = account?.currency ?? balance?.currency ?? 'BRL'

  async function handleArchive() {
    if (!account) return
    const archived = !account.archivedAt
    try {
      await archiveMutation.mutateAsync({ id: account.id, archived })
      message.success(archived ? t('finances.accounts.archived') : t('finances.accounts.unarchived'))
    } catch (err) {
      message.error(toErrorMessage(err, t('finances.accounts.saveError')))
    }
  }

  function confirmDelete() {
    if (!account) return
    modal.confirm({
      title: t('finances.accounts.deleteConfirm'),
      content: account.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await deleteMutation.mutateAsync(account.id)
          message.success(t('finances.accounts.deleted'))
          navigate('/finances/accounts')
        } catch (err) {
          message.error(toErrorMessage(err, t('finances.accounts.deleteError')))
        }
      },
    })
  }

  // Newest day first; within a day, as the server sent them.
  const days = new Map<string, TransactionDto[]>()
  for (const tx of [...(transactions ?? [])].sort((a, b) => b.occurredOn.localeCompare(a.occurredOn)))
    days.set(tx.occurredOn, [...(days.get(tx.occurredOn) ?? []), tx])

  function renderTransaction(tx: TransactionDto, first: boolean) {
    const categoryId = tx.systemCategoryId ?? tx.userCategoryId
    const voided = tx.status === 'void'
    return (
      <button
        key={tx.id}
        type="button"
        onClick={() => setDetailId(tx.id)}
        className="flex w-full cursor-pointer items-center gap-3 border-0 bg-transparent px-4 py-2.5 text-left"
        style={{ borderTop: first ? undefined : `1px solid ${token.colorBorderSecondary}`, color: token.colorText }}
      >
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="flex min-w-0 items-center gap-2">
            <Typography.Text delete={voided} type={voided ? 'secondary' : undefined} className="truncate">
              {tx.description}
            </Typography.Text>
            {tx.status === 'pending' && <Tag color="gold">{t('finances.enums.transactionStatus.pending')}</Tag>}
          </span>
          <Typography.Text type="secondary" className="truncate text-xs">
            {(categoryId && categoryNames.get(categoryId)) || t(transactionKindLabelKey(tx.kind))}
          </Typography.Text>
        </span>
        <span className="shrink-0 tabular-nums">
          <CurrencyAmount
            amount={tx.amount}
            currency={tx.currency}
            direction={voided ? undefined : kindDirection(tx.kind)}
          />
        </span>
      </button>
    )
  }

  if (loadingAccount) return <Skeleton active />
  if (!account) return <Empty className="mt-16" image={Empty.PRESENTED_IMAGE_SIMPLE} />

  const bank = SUPPORTED_BANKS.find((b) => b.code === account.bankCode)?.name
  const wallet = account.benefitWallet && t(`finances.enums.benefitWallet.${account.benefitWallet}`)
  const facts = [account.institution, bank && bank !== account.institution ? bank : null, wallet, account.currency]
    .filter(Boolean)
    .join(' · ')
  const toPost = balance ? balance.projected - balance.posted : 0
  const hasPositions = (positions?.length ?? 0) > 0

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <Breadcrumb
        items={[{ title: <Link to="/finances/accounts">{t('nav.accounts')}</Link> }, { title: account.name }]}
      />

      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-col gap-1">
          <span className="flex flex-wrap items-center gap-2">
            <Typography.Title level={4} className="!mb-0">
              {account.name}
            </Typography.Title>
            <EnumTag meta={ACCOUNT_TYPE_META[account.type]} />
            {account.archivedAt && <Tag>{t('finances.accounts.archivedStatus')}</Tag>}
          </span>
          <Typography.Text type="secondary">{facts}</Typography.Text>
          {account.description && (
            <Typography.Text type="secondary" className="max-w-prose text-sm">
              {account.description}
            </Typography.Text>
          )}
          <div className="mt-1 w-full max-w-md">
            <EntityTags entityType="account" entityId={account.id} />
          </div>
        </div>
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
                {
                  key: 'archive',
                  label: account.archivedAt ? t('finances.accounts.unarchive') : t('finances.accounts.archive'),
                  onClick: () => void handleArchive(),
                },
                { type: 'divider' as const },
                { key: 'delete', danger: true, label: t('common.delete'), onClick: confirmDelete },
              ],
            }}
          >
            <Button icon={<EllipsisOutlined />} aria-label={t('finances.accounts.moreActions', { name: account.name })} />
          </Dropdown>
        </span>
      </div>

      <div className="flex flex-wrap gap-3">
        {hasPositions && (
          <StatTile
            label={t('finances.accounts.total', { currency })}
            value={balance ? <span className="tabular-nums">{formatMoney(balance.total, currency)}</span> : '—'}
            note={balance && t('finances.accounts.totalNote', { amount: formatMoney(balance.positionsValue, currency) })}
          />
        )}
        <StatTile
          label={t('finances.accounts.postedBalance')}
          value={balance ? <span className="tabular-nums">{formatMoney(balance.posted, currency)}</span> : '—'}
        />
        <StatTile
          label={t('finances.accounts.projectedBalance')}
          value={balance ? <span className="tabular-nums">{formatMoney(balance.projected, currency)}</span> : '—'}
          note={
            toPost !== 0 &&
            t(toPost > 0 ? 'finances.accounts.toComeIn' : 'finances.accounts.toGoOut', {
              amount: formatMoney(Math.abs(toPost), currency),
            })
          }
        />
      </div>

      {(hasPositions || account.type === 'investment') && (
        <section className="flex flex-col gap-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2 px-0.5">
            <Typography.Text strong type="secondary" className="text-xs uppercase tracking-wider">
              {t('finances.accounts.positions')}
            </Typography.Text>
            {!account.archivedAt && (
              <Button size="small" icon={<PlusOutlined />} onClick={() => setAddingPosition(true)}>
                {t('finances.investments.newPosition')}
              </Button>
            )}
          </div>
          <SettingsSection>
            {hasPositions ? (
              positions!.map((p, index) => (
                <PositionRow
                  key={p.id}
                  position={p}
                  assetClass={assetClasses.get(p.assetClassId)}
                  today={todayIn(timeZone)}
                  first={index === 0}
                  onOpen={setPositionId}
                />
              ))
            ) : (
              <Empty className="my-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('finances.investments.accountEmpty')} />
            )}
          </SettingsSection>
        </section>
      )}

      <section className="flex flex-col gap-2.5">
        <div className="flex flex-wrap items-center justify-between gap-2 px-0.5">
          <Typography.Text strong type="secondary" className="text-xs uppercase tracking-wider">
            {t('finances.accounts.statement')}
          </Typography.Text>
          <MonthNavigator value={month} onChange={setMonth} />
        </div>

        {loadingTx ? (
          <Spin className="m-6" />
        ) : days.size === 0 ? (
          <SettingsSection>
            <Empty className="my-6" image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('finances.accounts.noTransactions')} />
          </SettingsSection>
        ) : (
          [...days].map(([day, items]) => (
            <SettingsSection key={day} title={formatDay(day)}>
              {items.map((tx, index) => renderTransaction(tx, index === 0))}
            </SettingsSection>
          ))
        )}
      </section>

      <AccountFormModal open={editing} account={account} onClose={() => setEditing(false)} />
      <TransactionFormModal open={adding} defaultAccountId={account.id} onClose={() => setAdding(false)} />
      <TransactionDetailDrawer transactionId={detailId} onClose={() => setDetailId(null)} />
      <PositionDetailDrawer positionId={positionId} onClose={() => setPositionId(null)} />
      <PositionFormModal open={addingPosition} defaultAccountId={account.id} onClose={() => setAddingPosition(false)} />
    </div>
  )
}
