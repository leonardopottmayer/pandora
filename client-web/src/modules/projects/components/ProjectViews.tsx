import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Segmented } from 'antd'

/** The project's sub-navigation: its items as a tree, or its boards. */
export function ProjectViews({ projectKey, current }: { projectKey: string; current: 'items' | 'boards' }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  return (
    <Segmented
      className="w-fit"
      value={current}
      options={[
        { value: 'items', label: t('projects.views.items') },
        { value: 'boards', label: t('projects.views.boards') },
      ]}
      onChange={(v) => navigate(v === 'items' ? `/projects/${projectKey}` : `/projects/${projectKey}/boards`)}
    />
  )
}
