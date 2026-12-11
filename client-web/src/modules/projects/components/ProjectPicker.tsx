import { useLocation, useNavigate, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Select } from 'antd'
import { ProjectOutlined } from '@ant-design/icons'
import { useProjectList } from '../hooks/useProjects'

const ALL = '__all__'

/**
 * The project switcher for a Projects screen's heading. Picking one opens the same kind of screen in it (a board,
 * sprint or item of the old project would not exist there); the layout then makes it the shared current project.
 */
export function ProjectPicker() {
  const { t } = useTranslation()
  const { key = '' } = useParams()
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const { data: projects = [] } = useProjectList()
  const current = projects.find((p) => p.key === key.toUpperCase() || p.previousKeys.includes(key.toUpperCase()))
  const first = decodeURIComponent(pathname).split('/')[3] ?? ''

  return (
    <Select
      className="w-48"
      aria-label={t('projects.nav.pick')}
      prefix={<ProjectOutlined />}
      value={current?.key ?? key}
      showSearch={{ optionFilterProp: 'label' }}
      onChange={(next: string) =>
        navigate(next === ALL ? '/projects' : `/projects/${next}${first ? `/${first === 'backlog' ? 'items' : first}` : ''}`)
      }
      options={[...projects.map((p) => ({ value: p.key, label: p.name })), { value: ALL, label: t('projects.nav.allProjects') }]}
    />
  )
}
