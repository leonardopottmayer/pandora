import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Segmented } from 'antd'

type View = 'items' | 'backlog' | 'boards' | 'sprints' | 'queries' | 'reports' | 'dashboards' | 'roadmap'

/** The project's sub-navigation: its items as a tree, its backlogs, its boards, its sprints, its queries, its reports, its dashboards or its roadmap. */
export function ProjectViews({ projectKey, current }: { projectKey: string; current: View }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const views: View[] = ['items', 'backlog', 'boards', 'sprints', 'queries', 'reports', 'dashboards', 'roadmap']
  return (
    <Segmented
      className="w-fit max-w-full overflow-x-auto"
      value={current}
      options={views.map((v) => ({ value: v, label: t(`projects.views.${v}`) }))}
      onChange={(v) => navigate(v === 'items' ? `/projects/${projectKey}` : `/projects/${projectKey}/${v}`)}
    />
  )
}
