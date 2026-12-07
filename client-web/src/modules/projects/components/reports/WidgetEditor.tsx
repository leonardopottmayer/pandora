import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Form, Input, Modal, Select } from 'antd'
import type { DashboardWidget, ProjectDetailDto, SavedQueryDto, WidgetKind } from '../../models'
import { REPORT_KINDS, defaultConfig, isIncomplete } from '../../lib/reports'
import { ReportParams } from './ReportParams'

interface WidgetEditorProps {
  projectKey: string
  detail: ProjectDetailDto
  saved: SavedQueryDto[]
  /** The widget being edited; its place on the grid is kept. */
  widget: DashboardWidget
  onSave: (widget: DashboardWidget) => void
  onClose: () => void
}

/** A widget's kind, title and settings. Saves only once the kind has what it needs (a saved query, a sprint). */
export function WidgetEditor({ projectKey, detail, saved, widget, onSave, onClose }: WidgetEditorProps) {
  const { t } = useTranslation()
  const [draft, setDraft] = useState(widget)

  return (
    <Modal
      open
      title={widget.id ? t('projects.dashboards.editWidget') : t('projects.dashboards.addWidget')}
      okText={t('common.save')}
      okButtonProps={{ disabled: isIncomplete(draft) }}
      onOk={() => onSave({ ...draft, title: draft.title?.trim() || null })}
      onCancel={onClose}
    >
      <Form layout="vertical">
        <Form.Item label={t('projects.dashboards.kind')}>
          <Select
            aria-label={t('projects.dashboards.kind')}
            value={draft.kind}
            onChange={(kind: WidgetKind) => setDraft({ ...draft, kind, config: defaultConfig(kind) })}
            options={REPORT_KINDS.map((k) => ({ value: k, label: t(`projects.reports.kinds.${k}`) }))}
          />
        </Form.Item>
        <Form.Item label={t('projects.dashboards.widgetTitle')}>
          <Input
            maxLength={100}
            value={draft.title ?? ''}
            placeholder={t(`projects.reports.kinds.${draft.kind}`)}
            onChange={(e) => setDraft({ ...draft, title: e.target.value })}
          />
        </Form.Item>
      </Form>
      <ReportParams projectKey={projectKey} detail={detail} saved={saved} spec={draft} layout="vertical" onChange={(config) => setDraft({ ...draft, config })} />
    </Modal>
  )
}
