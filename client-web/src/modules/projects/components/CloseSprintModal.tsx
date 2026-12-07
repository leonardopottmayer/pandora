import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Modal, Radio, Typography } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import type { IterationDto } from '../models'
import { useCloseSprint } from '../hooks/usePlanning'
import { closeTargets } from '../lib/planning'

const BACKLOG = 'backlog'

interface CloseSprintModalProps {
  open: boolean
  projectKey: string
  sprint: IterationDto
  tree: IterationDto[]
  onClose: () => void
}

/** Closes a sprint, asking where its unfinished items go: another open sprint (the next one first) or the backlog. */
export function CloseSprintModal({ open, projectKey, sprint, tree, onClose }: CloseSprintModalProps) {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const close = useCloseSprint()
  const targets = closeTargets(tree, sprint)
  const [choice, setChoice] = useState<string | null>(null)
  const value = choice ?? targets[0]?.id ?? BACKLOG

  async function confirm() {
    try {
      const { moved } = await close.mutateAsync({ key: projectKey, id: sprint.id, moveTo: value === BACKLOG ? null : value })
      message.success(t('projects.sprints.closed', { count: moved }))
      onClose()
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.process.saveError')))
    }
  }

  return (
    <Modal
      open={open}
      title={t('projects.sprints.closeTitle', { name: sprint.name })}
      okText={t('projects.sprints.close')}
      cancelText={t('common.cancel')}
      confirmLoading={close.isPending}
      onOk={() => void confirm()}
      onCancel={onClose}
      afterClose={() => setChoice(null)}
      destroyOnHidden
    >
      <Typography.Paragraph type="secondary">{t('projects.sprints.closeHint')}</Typography.Paragraph>
      <Radio.Group
        vertical
        value={value}
        onChange={(e) => setChoice(e.target.value)}
        options={[...targets.map((s) => ({ value: s.id, label: s.path })), { value: BACKLOG, label: t('projects.backlog.backlog') }]}
      />
    </Modal>
  )
}
