import { useTranslation } from 'react-i18next'
import { App } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { CollectionDto } from '../../models'
import { useDeleteCollection } from '../../hooks/useCollections'

/** Asks before deleting a collection; its transactions stay. */
export function useConfirmDeleteCollection(onDeleted?: () => void) {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const remove = useDeleteCollection()

  return (collection: CollectionDto) =>
    modal.confirm({
      title: t('finances.collections.deleteConfirm'),
      content: collection.name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync(collection.id)
          message.success(t('finances.collections.deleted'))
          onDeleted?.()
        } catch (err) {
          message.error(toErrorMessage(err, t('finances.collections.deleteError')))
          throw err
        }
      },
    })
}
