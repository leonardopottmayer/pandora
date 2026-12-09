import { useTranslation } from 'react-i18next'
import { Modal, Typography } from 'antd'
import { SHORTCUTS } from '../engine/shortcuts'

/** The board's shortcuts, from the list the engine reads (spec Q4). */
export function ShortcutsDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { t } = useTranslation()
  return (
    <Modal open={open} onCancel={onClose} footer={null} title={t('whiteboards.shortcuts.title')} width={520}>
      <dl className="grid grid-cols-[1fr_auto] gap-x-6 gap-y-1">
        {SHORTCUTS.map((s) => (
          <div key={s.action} className="contents">
            <dt>{t(`whiteboards.shortcuts.${s.action}`)}</dt>
            <dd className="m-0 text-right">
              <Typography.Text keyboard>{s.keys}</Typography.Text>
            </dd>
          </div>
        ))}
      </dl>
    </Modal>
  )
}
