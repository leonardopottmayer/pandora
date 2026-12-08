import { useNavigate } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Segmented, Typography } from 'antd'

/** Items as a tree (`items`) or by priority (`backlog`): the same items, two ways to read them. */
export function ItemsModeSwitch({ projectKey, mode }: { projectKey: string; mode: 'tree' | 'priority' }) {
  const { t } = useTranslation()
  const navigate = useNavigate()
  return (
    <div className="flex flex-wrap items-center gap-3">
      <Segmented
        value={mode}
        options={[
          { value: 'tree', label: t('projects.itemsView.tree') },
          { value: 'priority', label: t('projects.itemsView.priority') },
        ]}
        onChange={(m) => navigate(`/projects/${projectKey}/${m === 'tree' ? 'items' : 'backlog'}`)}
      />
      <Typography.Text type="secondary" className="text-sm">
        {t(mode === 'tree' ? 'projects.itemsView.treeHint' : 'projects.itemsView.priorityHint')}
      </Typography.Text>
    </div>
  )
}
