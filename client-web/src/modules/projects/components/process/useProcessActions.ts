import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { App } from 'antd'
import type { MenuProps } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'

/** Runs a process change and reports it: the success message when given, the backend's message on failure. */
export function useProcessActions() {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()

  async function run(action: () => Promise<unknown>, success?: string): Promise<boolean> {
    try {
      await action()
      if (success) message.success(success)
      return true
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.process.saveError')))
      return false
    }
  }

  /** Asks before removing `name`; `content` explains what goes with it. */
  function confirmDelete(title: string, content: ReactNode, onOk: () => Promise<unknown>) {
    modal.confirm({
      title,
      content,
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: () => run(onOk, t('projects.process.deleted')),
    })
  }

  /** "Move up" and "Move down" for the row at `index` of `count`. */
  function moveItems(index: number, count: number, move: (delta: number) => void): NonNullable<MenuProps['items']> {
    return [
      { key: 'up', label: t('projects.process.moveUp'), disabled: index === 0, onClick: () => move(-1) },
      { key: 'down', label: t('projects.process.moveDown'), disabled: index === count - 1, onClick: () => move(1) },
    ]
  }

  return { run, confirmDelete, moveItems, modal }
}
