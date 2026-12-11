import { useEffect } from 'react'
import { Link, Outlet, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Result, Skeleton } from 'antd'
import { useProject } from '../hooks/useProjects'
import { setCurrentProject } from '../lib/currentProject'

/** Every screen of a project; opening one makes it the current project the sidebar and the other screens follow. */
export function ProjectLayout() {
  const { key = '' } = useParams()
  const { t } = useTranslation()
  const { data: detail, isLoading, isError } = useProject(key)
  const projectKey = detail?.project.key

  useEffect(() => {
    if (projectKey) setCurrentProject(projectKey)
  }, [projectKey])

  if (isError) return <Result status="404" title={t('projects.projects.notFound')} extra={<Link to="/projects">{t('nav.projects')}</Link>} />
  if (isLoading || !detail) return <Skeleton active />
  return <Outlet />
}
