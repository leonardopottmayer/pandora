import { useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Skeleton } from 'antd'
import { PageHeading } from '@/components/settings/PageHeading'
import { useProject } from '../hooks/useProjects'
import { ReleasesTab } from '../components/process/ReleasesTab'
import { ProjectPicker } from '../components/ProjectPicker'

/** `projects/:key/releases`: the project's releases, a planning screen of their own. */
export function ReleasesPage() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const { data: detail } = useProject(key)
  if (!detail) return <Skeleton active />
  return (
    <div className="flex max-w-4xl flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <PageHeading title={t('projects.nav.releases')} description={t('projects.nav.releasesHint')} />
        <ProjectPicker />
      </div>
      <ReleasesTab detail={detail} />
    </div>
  )
}
