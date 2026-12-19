import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router-dom'
import { App, Button, Dropdown, Empty, Spin, Tag, Typography } from 'antd'
import { DownOutlined, EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import { formatDate } from '@/modules/finances/lib/format'
import { DOCUMENT_KINDS, type DocumentDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useDocuments } from '../hooks/useCareer'

/** Saved documents (spec §9.2, §9.4): resumes, LinkedIn texts and GitHub profiles; open, duplicate, delete. */
export function CareerDocumentsPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const navigate = useNavigate()
  const confirmDelete = useConfirmDelete()
  const documents = useDocuments()
  const { save, remove } = useCareerWrites(service.documents)

  async function duplicate(d: DocumentDto) {
    try {
      await save.mutateAsync({
        body: {
          kind: d.kind, title: t('career.copyOf', { name: d.title }), note: d.note, target: d.target, templateKey: d.templateKey,
          language: d.language, ruleProfileId: d.ruleProfileId, content: d.content, copiedFromId: d.id,
        },
      })
      message.success(t('career.saved'))
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  const open = (d: DocumentDto) => navigate(`/carreira/documentos/${d.id}`)
  const row = (d: DocumentDto) => (
    <div key={d.id} role="button" tabIndex={0} onClick={() => open(d)} onKeyDown={(e) => e.key === 'Enter' && open(d)}
      className="flex cursor-pointer items-start gap-3 border-b px-4 py-3 last:border-b-0" style={{ borderColor: 'var(--ant-color-border-secondary)' }}>
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          <span className="truncate font-medium">{d.title}</span>
          {d.kind !== 'resume' && <Tag className="m-0" color="purple">{t(`career.documents.kinds.${d.kind}`)}</Tag>}
          {d.templateKey && <Tag className="m-0">{t(`career.documents.templates.${d.templateKey}`)}</Tag>}
          <Tag className="m-0">{t(`career.achievements.languages.${d.language}`)}</Tag>
          {d.rules && <Tag className="m-0" color="blue">{d.rules.name}</Tag>}
        </div>
        <Typography.Text type="secondary" className="text-sm">
          {[formatDate((d.updatedAt ?? d.createdAt).slice(0, 10)), d.target].filter(Boolean).join(' · ')}
        </Typography.Text>
        {d.note && <Typography.Text type="secondary" className="text-sm" ellipsis>{d.note}</Typography.Text>}
      </div>
      <span onClick={(e) => e.stopPropagation()}>
        <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: [
          { key: 'open', label: t('career.documents.open'), onClick: () => open(d) },
          { key: 'duplicate', label: t('career.rules.duplicate'), onClick: () => duplicate(d) },
          { type: 'divider' as const },
          { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.documents.deleteConfirm'), d.title, () => remove.mutateAsync(d.id)) },
        ] }}>
          <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: d.title })} />
        </Dropdown>
      </span>
    </div>
  )

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerDocuments')} description={t('career.documents.subtitle')} />
        <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: DOCUMENT_KINDS.map((k) => ({
          key: k, label: t(`career.documents.new.${k}`),
          onClick: () => navigate(k === 'resume' ? '/carreira/documentos/novo' : `/carreira/documentos/novo?tipo=${k}`),
        })) }}>
          <Button type="primary" icon={<PlusOutlined />}>{t('career.documents.newButton')} <DownOutlined /></Button>
        </Dropdown>
      </div>
      {documents.isLoading ? <Spin /> : (
        <SettingsSection>
          {(documents.data ?? []).length === 0 ? <Empty className="py-8" description={t('career.documents.empty')} /> : documents.data!.map(row)}
        </SettingsSection>
      )}
    </div>
  )
}
