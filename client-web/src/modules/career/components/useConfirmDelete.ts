import { useTranslation } from 'react-i18next'
import { App } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'

/** Asks before deleting (the item's name as the content), then deletes and reports. */
export function useConfirmDelete() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  return (title: string, name: string, remove: () => Promise<unknown>) =>
    modal.confirm({
      title,
      content: name,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove()
          message.success(t('career.deleted'))
        } catch (err) {
          message.error(toErrorMessage(err, t('career.deleteError')))
        }
      },
    })
}
