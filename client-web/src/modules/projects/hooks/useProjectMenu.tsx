import { useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import type { MenuProps } from 'antd'
import {
  BarChartOutlined,
  CalendarOutlined,
  DashboardOutlined,
  FlagOutlined,
  HomeOutlined,
  ProjectOutlined,
  SearchOutlined,
  SettingOutlined,
  ThunderboltOutlined,
  UnorderedListOutlined,
} from '@ant-design/icons'
import type { ReactNode } from 'react'
import { useProjectList } from './useProjects'
import { useCurrentProject } from '../lib/currentProject'

type MenuItem = NonNullable<MenuProps['items']>[number]

interface Entry {
  section: string
  /** The first segment under `/projects/:key`; '' is the overview. */
  path: string
  icon: ReactNode
  /** Other first segments that belong to the same section (the backlog and an item's page are Items). */
  also?: string[]
}

const GROUPS: { title?: string; entries: Entry[]; adminOnly?: boolean }[] = [
  { entries: [{ section: 'overview', path: '', icon: <HomeOutlined /> }] },
  {
    title: 'work',
    entries: [
      { section: 'items', path: 'items', icon: <UnorderedListOutlined />, also: ['backlog'] },
      { section: 'board', path: 'boards', icon: <ProjectOutlined /> },
    ],
  },
  {
    title: 'planning',
    entries: [
      { section: 'sprints', path: 'sprints', icon: <ThunderboltOutlined /> },
      { section: 'roadmap', path: 'roadmap', icon: <CalendarOutlined /> },
      { section: 'releases', path: 'releases', icon: <FlagOutlined /> },
    ],
  },
  {
    title: 'analysis',
    entries: [
      { section: 'queries', path: 'queries', icon: <SearchOutlined /> },
      { section: 'reports', path: 'reports', icon: <BarChartOutlined /> },
      { section: 'dashboards', path: 'dashboards', icon: <DashboardOutlined /> },
    ],
  },
  { title: 'setup', adminOnly: true, entries: [{ section: 'settings', path: 'settings', icon: <SettingOutlined /> }] },
]

/**
 * The Projects module in the app's sidebar: the current project's sections grouped like Finances (work, planning,
 * analysis, setup). The current project is shared with the screens (their picker switches it); with none yet, null
 * and the sidebar keeps the plain Projects entry.
 */
export function useProjectMenu(goTo: (path: string) => void): { item: MenuItem; selectedKey: string | null } | null {
  const { t } = useTranslation()
  const { pathname } = useLocation()
  const { data: projects = [] } = useProjectList()
  const [, routeKey, first = ''] = decodeURIComponent(pathname).match(/^\/projects\/([^/]+)\/?([^/]*)/) ?? []
  const stored = useCurrentProject()
  const wanted = (routeKey ?? stored ?? '').toUpperCase()
  // An old key opens the project too (its aliases).
  const project = projects.find((p) => p.key === wanted || p.previousKeys.includes(wanted))
  if (!project) return null

  const base = `/projects/${project.key}`
  const to = (e: Entry) => (e.path ? `${base}/${e.path}` : base)
  const current = routeKey ? GROUPS.flatMap((g) => g.entries).find((e) => e.path === first || e.also?.includes(first)) : undefined

  const children: MenuItem[] = []
  for (const g of GROUPS) {
    if (g.adminOnly && project.role !== 'admin') continue
    const items = g.entries.map((e) => ({ key: to(e), icon: e.icon, label: t(`projects.nav.${e.section}`), onClick: () => goTo(to(e)) }))
    children.push(g.title ? { type: 'group', key: `projects-${g.title}`, label: t(`projects.nav.${g.title}`), children: items } : items[0])
  }

  return {
    item: { key: 'projects', icon: <ProjectOutlined />, label: t('nav.projects'), children },
    selectedKey: current ? to(current) : null,
  }
}
