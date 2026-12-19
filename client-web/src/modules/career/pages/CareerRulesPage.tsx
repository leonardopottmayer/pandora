import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Dropdown, Empty, Spin, Tag, Typography } from 'antd'
import { EllipsisOutlined, PlusOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { SettingsSection } from '@/components/settings/SettingsSection'
import type { RuleProfileDto } from '../models'
import * as service from '../services/career.service'
import { useConfirmDelete } from '../components/useConfirmDelete'
import { useCareerWrites, useRuleProfiles } from '../hooks/useCareer'
import { RuleProfileFormModal, type RuleProfileEditing } from '../components/RuleProfileFormModal'

/** Rule profiles (spec §9.1): create, edit, duplicate. A document keeps a copy of the rules it was saved with. */
export function CareerRulesPage() {
  const { t } = useTranslation()
  const confirmDelete = useConfirmDelete()
  const profiles = useRuleProfiles()
  const { remove } = useCareerWrites(service.ruleProfiles)
  const [editing, setEditing] = useState<RuleProfileEditing | null>(null)

  const summary = (p: RuleProfileDto) => [
    t(`career.achievements.languages.${p.language}`),
    p.maxPages && t('career.rules.pagesCount', { count: p.maxPages }),
    (p.minAchievementsPerPosition != null || p.maxAchievementsPerPosition != null)
      && t('career.rules.perPosition', { min: p.minAchievementsPerPosition ?? 0, max: p.maxAchievementsPerPosition ?? '∞' }),
    p.achievementFormat !== 'any' && t(`career.rules.formats.${p.achievementFormat}`),
    p.requireMetric && t('career.rules.requireMetric'),
  ].filter(Boolean)

  const row = (p: RuleProfileDto) => {
    const { id, ...values } = p
    return (
      <div key={id} role="button" tabIndex={0} onClick={() => setEditing({ id, values })} onKeyDown={(e) => e.key === 'Enter' && setEditing({ id, values })}
        className="flex cursor-pointer items-start gap-3 border-b px-4 py-3 last:border-b-0" style={{ borderColor: 'var(--ant-color-border-secondary)' }}>
        <div className="flex min-w-0 flex-1 flex-col gap-1">
          <span className="truncate font-medium">{p.name}</span>
          <div className="flex flex-wrap gap-1">{summary(p).map((s) => <Tag key={String(s)} className="m-0">{s}</Tag>)}</div>
          {p.instructions && <Typography.Text type="secondary" className="text-sm" ellipsis>{p.instructions}</Typography.Text>}
        </div>
        <span onClick={(e) => e.stopPropagation()}>
          <Dropdown trigger={['click']} placement="bottomRight" menu={{ items: [
            { key: 'edit', label: t('common.edit'), onClick: () => setEditing({ id, values }) },
            { key: 'duplicate', label: t('career.rules.duplicate'), onClick: () => setEditing({ id: null, values: { ...values, name: t('career.copyOf', { name: p.name }) } }) },
            { type: 'divider' as const },
            { key: 'delete', danger: true, label: t('common.delete'), onClick: () => confirmDelete(t('career.rules.deleteConfirm'), p.name, () => remove.mutateAsync(id)) },
          ] }}>
            <Button type="text" size="small" icon={<EllipsisOutlined />} aria-label={t('career.moreActions', { name: p.name })} />
          </Dropdown>
        </span>
      </div>
    )
  }

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('nav.careerRules')} description={t('career.rules.subtitle')} />
        <Button type="primary" icon={<PlusOutlined />} onClick={() => setEditing({ id: null, values: {} })}>{t('career.rules.new')}</Button>
      </div>
      {profiles.isLoading ? <Spin /> : (
        <SettingsSection>
          {(profiles.data ?? []).length === 0 ? <Empty className="py-8" description={t('career.rules.empty')} /> : profiles.data!.map(row)}
        </SettingsSection>
      )}
      <RuleProfileFormModal editing={editing} onClose={() => setEditing(null)} />
    </div>
  )
}
