import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Select, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { DraftDto } from '../models'
import { useDraftActions } from '../hooks/useCareer'

/** Picks the existing record a draft fills: only its empty fields change, and the draft's technologies are added. */
export function MergeDraftModal({ draft, options, onClose }: {
  draft: DraftDto | null
  /** The user's records of the draft's kind. */
  options: { value: string; label: string }[]
  onClose: () => void
}) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const { merge } = useDraftActions()
  const [target, setTarget] = useState<string | undefined>()
  const value = target ?? draft?.matchId ?? undefined

  async function submit() {
    if (!draft || !value) return
    try {
      await merge.mutateAsync({ id: draft.id, targetId: value })
      message.success(t('career.inbox.merged'))
      setTarget(undefined)
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  return (
    <Modal
      open={!!draft}
      title={t('career.inbox.mergeTitle')}
      onCancel={() => { setTarget(undefined); onClose() }}
      onOk={submit}
      okText={t('career.inbox.merge')}
      cancelText={t('common.cancel')}
      okButtonProps={{ loading: merge.isPending, disabled: !value }}
      destroyOnHidden
    >
      <Typography.Paragraph type="secondary">{t('career.inbox.mergeHelp')}</Typography.Paragraph>
      <Select className="w-full" showSearch={{ optionFilterProp: 'label' }} value={value} onChange={setTarget} options={options}
        placeholder={t('career.inbox.mergePick')} aria-label={t('career.inbox.mergePick')} />
    </Modal>
  )
}
