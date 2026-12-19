import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useSearchParams } from 'react-router-dom'
import { App, Button, Dropdown, Empty, Spin, Tag, Typography } from 'antd'
import { EllipsisOutlined, ImportOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import { toErrorMessage } from '@/lib/api/envelope'
import type { CompanyDto, DraftDto, ImportDto, PositionDto, ProjectDto } from '../models'
import { useCompanies, useCredentials, useDraftActions, useDrafts, useImports, usePositions, useProjects } from '../hooks/useCareer'
import { ImportModal } from '../components/ImportModal'
import { DraftEditModal } from '../components/DraftEditModal'
import { MergeDraftModal } from '../components/MergeDraftModal'
import { usePeriodLabel } from '../components/format'

/** What a draft is called in the list. */
function draftName(d: DraftDto): string {
  switch (d.kind) {
    case 'company': return d.payload.name ?? ''
    case 'position': return d.payload.title ?? ''
    case 'project': return d.payload.name ?? ''
    case 'credential': return d.payload.title ?? ''
    case 'log-entry': return d.payload.text ?? ''
  }
}

/**
 * The inbox (spec §7): drafts proposed by an import or by the Assistant, waiting to be approved, edited, merged into
 * an existing record or rejected. `?import=` shows every draft of one import, closed ones included.
 */
export function CareerInboxPage() {
  const { t } = useTranslation()
  const { message } = App.useApp()
  const period = usePeriodLabel()
  const [params, setParams] = useSearchParams()
  const importId = params.get('import') ?? undefined
  const drafts = useDrafts(importId)
  const imports = useImports()
  const companies = useCompanies()
  const positions = usePositions()
  const projects = useProjects()
  const credentials = useCredentials()
  const actions = useDraftActions()
  const [importing, setImporting] = useState(false)
  const [editing, setEditing] = useState<DraftDto | null>(null)
  const [merging, setMerging] = useState<DraftDto | null>(null)

  const all = drafts.data ?? []
  const groups = new Map<string, DraftDto[]>()
  for (const d of all) groups.set(d.importId ?? '', [...(groups.get(d.importId ?? '') ?? []), d])
  const importOf = (id: string) => imports.data?.find((i) => i.id === id)

  const run = (fn: () => Promise<unknown>, done: string) => async () => {
    try {
      await fn()
      message.success(done)
    } catch (err) {
      message.error(toErrorMessage(err, t('career.saveError')))
    }
  }

  // The records a draft of each kind can be merged into, and the name of the one it looks like.
  const recordsOf = (kind: DraftDto['kind']) => {
    const company = (id: string) => companies.data?.find((c) => c.id === id)?.name ?? ''
    switch (kind) {
      case 'company': return (companies.data ?? []).map((c: CompanyDto) => ({ value: c.id, label: c.name }))
      case 'position': return (positions.data ?? []).map((p: PositionDto) => ({ value: p.id, label: `${p.title} · ${company(p.companyId)}` }))
      case 'project': return (projects.data ?? []).map((p: ProjectDto) => ({ value: p.id, label: p.name }))
      case 'credential': return (credentials.data ?? []).map((c) => ({ value: c.id, label: c.title }))
      default: return []
    }
  }
  const matchName = (d: DraftDto) => (d.matchId ? recordsOf(d.kind).find((o) => o.value === d.matchId)?.label : undefined)

  const detail = (d: DraftDto) => {
    switch (d.kind) {
      case 'position': return period(d.payload.startDate, d.payload.endDate)
      case 'project': return period(d.payload.startDate, d.payload.endDate)
      case 'credential': return [d.payload.institution, period(d.payload.startDate, d.payload.endDate)].filter(Boolean).join(' · ')
      case 'log-entry': return d.payload.occurredOn ?? ''
      default: return d.payload.website ?? d.payload.location ?? ''
    }
  }

  const row = (d: DraftDto) => {
    const match = matchName(d)
    const pending = d.status === 'pending'
    return (
      <div key={d.id} className="flex items-start gap-3 border-b px-4 py-3 last:border-b-0" style={{ borderColor: 'var(--ant-color-border-secondary)' }}>
        <div className="flex min-w-0 flex-1 flex-col gap-1">
          <div className="flex min-w-0 flex-wrap items-center gap-2">
            <Tag className="m-0">{t(`career.inbox.kinds.${d.kind}`)}</Tag>
            <span className="truncate">{draftName(d)}</span>
            {!pending && <Tag className="m-0" color={d.status === 'rejected' ? 'default' : 'success'}>{t(`career.inbox.statuses.${d.status}`)}</Tag>}
          </div>
          <Typography.Text type="secondary" className="text-xs">
            {[detail(d), 'technologies' in d.payload && d.payload.technologies?.length ? d.payload.technologies.join(', ') : null].filter(Boolean).join(' · ')}
          </Typography.Text>
          {pending && match && <Typography.Text type="warning" className="text-xs">{t('career.inbox.looksLike', { name: match })}</Typography.Text>}
        </div>
        {pending && (
          <div className="flex shrink-0 items-center gap-1">
            {match
              ? <Button size="small" onClick={run(() => actions.merge.mutateAsync({ id: d.id, targetId: d.matchId }), t('career.inbox.merged'))}>{t('career.inbox.merge')}</Button>
              : <Button size="small" type="primary" onClick={run(() => actions.approve.mutateAsync(d.id), t('career.inbox.approved'))}>{t('career.inbox.approve')}</Button>}
            <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: [
              ...(match ? [{ key: 'approve', label: t('career.inbox.approveNew'), onClick: run(() => actions.approve.mutateAsync(d.id), t('career.inbox.approved')) }] : []),
              { key: 'edit', label: t('common.edit'), onClick: () => setEditing(d) },
              ...(d.kind !== 'log-entry' ? [{ key: 'merge', label: t('career.inbox.mergeInto'), onClick: () => setMerging(d) }] : []),
              { type: 'divider' as const },
              { key: 'reject', danger: true, label: t('career.inbox.reject'), onClick: run(() => actions.reject.mutateAsync(d.id), t('career.inbox.rejected')) },
            ] }}>
              <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: draftName(d) })} />
            </Dropdown>
          </div>
        )}
      </div>
    )
  }

  const groupTitle = (id: string) => {
    if (!id) return t('career.inbox.fromAssistant')
    const imp = importOf(id)
    const name = imp?.source === 'text' ? imp.textPreview : t('career.inbox.resumeFile')
    return imp ? `${name} · ${new Date(imp.createdAt).toLocaleDateString()}` : t('career.inbox.anImport')
  }

  const running = (imports.data ?? []).filter((i: ImportDto) => i.status === 'queued' || i.status === 'reading')
  const failed = (imports.data ?? []).filter((i) => i.status === 'failed').slice(0, 3)

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerInbox')} description={t('career.inbox.subtitle')} />
        <Button type="primary" icon={<ImportOutlined />} onClick={() => setImporting(true)}>{t('career.inbox.import')}</Button>
      </div>

      {running.map((i) => (
        <Typography.Text key={i.id} type="secondary"><Spin size="small" className="mr-2" />{t(`career.inbox.importStatus.${i.status}`)}</Typography.Text>
      ))}
      {failed.map((i) => (
        <Typography.Text key={i.id} type="danger">{t('career.inbox.importFailed', { error: i.error ?? '' })}</Typography.Text>
      ))}

      {importId && (
        <Typography.Link onClick={() => setParams({})}>{t('career.inbox.showAll')}</Typography.Link>
      )}

      {drafts.isLoading ? <Spin /> : groups.size === 0 ? (
        <SettingsSection><Empty className="py-8" description={t('career.inbox.empty')} /></SettingsSection>
      ) : [...groups.entries()].map(([id, items]) => (
        <SettingsSection
          key={id || 'assistant'}
          title={groupTitle(id)}
          extra={id && items.some((d) => d.status === 'pending') ? (
            <Button size="small" loading={actions.approveImport.isPending}
              onClick={run(() => actions.approveImport.mutateAsync(id), t('career.inbox.approvedAll'))}>{t('career.inbox.approveAll')}</Button>
          ) : undefined}
        >
          {items.map(row)}
        </SettingsSection>
      ))}

      <ImportModal open={importing} onClose={() => setImporting(false)} />
      <DraftEditModal draft={editing} siblings={editing ? groups.get(editing.importId ?? '') ?? [] : []}
        companies={companies.data ?? []} positions={positions.data ?? []} projects={projects.data ?? []} onClose={() => setEditing(null)} />
      <MergeDraftModal draft={merging} options={merging ? recordsOf(merging.kind) : []} onClose={() => setMerging(null)} />
    </div>
  )
}
