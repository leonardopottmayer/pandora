import { useTranslation } from 'react-i18next'
import { App } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useSetTransactionCollections, useTransactionCollections } from '../hooks/useCollections'
import { CollectionPicker } from './CollectionPicker'

/** The collections one transaction is in, saved as soon as the selection changes. */
export function TransactionCollections({ transactionId }: { transactionId: string }) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { data, isLoading } = useTransactionCollections(transactionId)
  const save = useSetTransactionCollections(transactionId)

  function change(collectionIds: string[]) {
    save.mutate(collectionIds, {
      onError: (err) => message.error(toErrorMessage(err, t('finances.collections.linkError'))),
    })
  }

  return (
    <CollectionPicker
      aria-label={t('finances.collections.label')}
      value={save.isPending ? save.variables : data}
      disabled={isLoading || save.isPending}
      onChange={change}
    />
  )
}
