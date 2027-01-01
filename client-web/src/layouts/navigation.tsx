import {
  DashboardOutlined,
  HomeOutlined,
  SettingOutlined,
  SafetyOutlined,
  WalletOutlined,
  BankOutlined,
  SwapOutlined,
  CreditCardOutlined,
  AppstoreAddOutlined,
  RobotOutlined,
  TagsOutlined,
  AuditOutlined,
  RetweetOutlined,
  RiseOutlined,
  InboxOutlined,
  ContainerOutlined,
  StarOutlined,
  CalculatorOutlined,
  FundProjectionScreenOutlined,
  CloudUploadOutlined,
  LayoutOutlined,
  BookOutlined,
  FileTextOutlined,
  ScheduleOutlined,
  CalendarOutlined,
  CheckSquareOutlined,
  BellOutlined,
  NotificationOutlined,
  ApiOutlined,
  KeyOutlined,
  FolderOpenOutlined,
  HddOutlined,
  FilterOutlined,
  CheckSquareFilled,
  MailOutlined,
  UserOutlined,
  ControlOutlined,
  TeamOutlined,
  SafetyCertificateOutlined,
  HistoryOutlined,
  AimOutlined,
  UnorderedListOutlined,
  ProjectOutlined,
  BlockOutlined,
  RadarChartOutlined,
  ReadOutlined,
  SolutionOutlined,
  EditOutlined,
  CodeOutlined,
  TrophyOutlined,
  IdcardOutlined,
} from '@ant-design/icons'
import type { ReactNode } from 'react'

/** A screen shows (in the menu and at its route) when its feature is on and the user holds its permission. */
export interface NavScreen {
  key: string
  labelKey: string
  path: string
  icon?: ReactNode
  /** Overrides the module's feature (Finances imports have their own flag). */
  feature?: string
  permission?: string
  /** Heading (i18n key) the screen is listed under; screens of a section stay together. */
  section?: string
}

export interface NavModule {
  key: string
  labelKey: string
  icon: ReactNode
  /** The flag that switches the whole module off. A module with no screen left is hidden too. */
  feature?: string
  /** `footer`: last in the sidebar, after a divider. `user-menu`: only in the user menu and the search. */
  place?: 'footer' | 'user-menu'
  screens: NavScreen[]
}

// Apenas modulos com endpoints reais no backend. labelKey e traduzido no AppLayout.
export const navigationModules: NavModule[] = [
  {
    key: 'dashboard',
    labelKey: 'nav.home',
    icon: <HomeOutlined />,
    screens: [{ key: 'home', labelKey: 'nav.home', path: '/', icon: <HomeOutlined /> }],
  },
  {
    key: 'finances',
    feature: 'finances',
    labelKey: 'nav.finances',
    icon: <WalletOutlined />,
    screens: [
      { key: 'fin-overview', section: 'nav.sectionDaily', labelKey: 'nav.overview', path: '/finances/overview', icon: <DashboardOutlined />, permission: 'finances.analytics.read' },
      { key: 'fin-transactions', section: 'nav.sectionDaily', labelKey: 'nav.transactions', path: '/finances/transactions', icon: <SwapOutlined />, permission: 'finances.transactions.read' },
      { key: 'fin-collections', section: 'nav.sectionDaily', labelKey: 'nav.collections', path: '/finances/collections', icon: <ContainerOutlined />, permission: 'finances.collections.read' },
      { key: 'fin-inbox', section: 'nav.sectionDaily', labelKey: 'nav.inbox', path: '/finances/inbox', icon: <InboxOutlined />, permission: 'finances.pending.read' },
      { key: 'fin-recurring', section: 'nav.sectionDaily', labelKey: 'nav.recurring', path: '/finances/recurring', icon: <RetweetOutlined />, permission: 'finances.recurrences.read' },
      { key: 'fin-budgets', section: 'nav.sectionDaily', labelKey: 'nav.budgets', path: '/finances/budgets', icon: <CalculatorOutlined />, permission: 'finances.budgets.read' },
      { key: 'fin-accounts', section: 'nav.sectionWealth', labelKey: 'nav.accounts', path: '/finances/accounts', icon: <BankOutlined />, permission: 'finances.accounts.read' },
      { key: 'fin-cards', section: 'nav.sectionWealth', labelKey: 'nav.cards', path: '/finances/cards', icon: <CreditCardOutlined />, permission: 'finances.cards.read' },
      { key: 'fin-investments', section: 'nav.sectionWealth', labelKey: 'nav.investments', path: '/finances/investments', icon: <RiseOutlined />, permission: 'finances.investments.read' },
      { key: 'fin-calculator', section: 'nav.sectionTools', labelKey: 'nav.calculator', path: '/finances/calculator', icon: <FundProjectionScreenOutlined /> },
      { key: 'fin-imports', section: 'nav.sectionTools', labelKey: 'nav.imports', path: '/finances/imports', icon: <CloudUploadOutlined />, permission: 'finances.imports.read', feature: 'finances.import' },
      { key: 'fin-categories', section: 'nav.sectionSetup', labelKey: 'nav.categories', path: '/finances/categories', icon: <AppstoreAddOutlined />, permission: 'finances.categories.read' },
      { key: 'fin-tags', section: 'nav.sectionSetup', labelKey: 'nav.tags', path: '/finances/tags', icon: <TagsOutlined />, permission: 'finances.tags.read' },
      { key: 'fin-import-layouts', section: 'nav.sectionSetup', labelKey: 'nav.importLayouts', path: '/finances/import-layouts', icon: <LayoutOutlined />, permission: 'finances.imports.read', feature: 'finances.import' },
      { key: 'fin-audit', section: 'nav.sectionSetup', labelKey: 'nav.audit', path: '/finances/audit', icon: <AuditOutlined />, permission: 'finances.audit.read' },
      { key: 'fin-settings', section: 'nav.sectionSetup', labelKey: 'nav.financesSettings', path: '/finances/settings', icon: <SettingOutlined />, permission: 'finances.preferences.read' },
    ],
  },
  {
    key: 'agenda',
    feature: 'agenda',
    labelKey: 'nav.agenda',
    icon: <ScheduleOutlined />,
    screens: [
      { key: 'agenda-today', labelKey: 'nav.agendaToday', path: '/agenda', icon: <ScheduleOutlined />, permission: 'agenda.events.read' },
      { key: 'agenda-calendar', labelKey: 'nav.agendaCalendar', path: '/agenda/calendar', icon: <CalendarOutlined />, permission: 'agenda.events.read' },
      { key: 'agenda-tasks', labelKey: 'nav.agendaTasks', path: '/agenda/tasks', icon: <CheckSquareOutlined />, permission: 'agenda.tasks.read' },
      { key: 'agenda-reminders', labelKey: 'nav.agendaReminders', path: '/agenda/reminders', icon: <BellOutlined />, permission: 'agenda.reminders.read' },
      { key: 'agenda-settings', labelKey: 'nav.agendaSettings', path: '/agenda/settings', icon: <SettingOutlined />, permission: 'agenda.preferences.read' },
    ],
  },
  {
    key: 'goals',
    feature: 'goals',
    labelKey: 'nav.goals',
    icon: <AimOutlined />,
    screens: [
      { key: 'goals-today', labelKey: 'nav.goalsToday', path: '/goals', icon: <AimOutlined />, permission: 'goals.goals.read' },
      { key: 'goals-all', labelKey: 'nav.goalsAll', path: '/goals/all', icon: <UnorderedListOutlined />, permission: 'goals.goals.read' },
    ],
  },
  {
    key: 'radar',
    feature: 'radar',
    labelKey: 'nav.radar',
    icon: <RadarChartOutlined />,
    screens: [
      { key: 'radar-feed', labelKey: 'nav.radarFeed', path: '/radar', icon: <RadarChartOutlined />, permission: 'radar.items.read' },
    ],
  },
  {
    key: 'study',
    feature: 'study',
    labelKey: 'nav.study',
    icon: <ReadOutlined />,
    screens: [
      { key: 'study-today', labelKey: 'nav.studyToday', path: '/study', icon: <ReadOutlined />, permission: 'study.topics.read' },
      { key: 'study-topics', labelKey: 'nav.studyTopics', path: '/study/topics', icon: <UnorderedListOutlined />, permission: 'study.topics.read' },
      { key: 'study-settings', labelKey: 'nav.studySettings', path: '/study/settings', icon: <SettingOutlined />, permission: 'study.topics.read' },
    ],
  },
  {
    key: 'career',
    feature: 'career',
    labelKey: 'nav.career',
    icon: <SolutionOutlined />,
    screens: [
      { key: 'career-overview', section: 'nav.sectionDaily', labelKey: 'nav.careerOverview', path: '/carreira', icon: <DashboardOutlined />, permission: 'career.positions.read' },
      { key: 'career-log', section: 'nav.sectionDaily', labelKey: 'nav.careerLog', path: '/carreira/registro', icon: <EditOutlined />, permission: 'career.log.read' },
      { key: 'career-inbox', section: 'nav.sectionDaily', labelKey: 'nav.careerInbox', path: '/carreira/caixa', icon: <InboxOutlined />, permission: 'career.inbox.read' },
      { key: 'career-achievements', section: 'nav.sectionDaily', labelKey: 'nav.careerAchievements', path: '/carreira/conquistas', icon: <StarOutlined />, permission: 'career.achievements.read' },
      { key: 'career-documents', section: 'nav.sectionDaily', labelKey: 'nav.careerDocuments', path: '/carreira/documentos', icon: <FileTextOutlined />, permission: 'career.documents.read' },
      { key: 'career-rules', section: 'nav.sectionDaily', labelKey: 'nav.careerRules', path: '/carreira/regras', icon: <ControlOutlined />, permission: 'career.rules.read' },
      { key: 'career-companies', section: 'nav.sectionRecords', labelKey: 'nav.careerCompanies', path: '/carreira/empresas', icon: <BankOutlined />, permission: 'career.companies.read' },
      { key: 'career-projects', section: 'nav.sectionRecords', labelKey: 'nav.careerProjects', path: '/carreira/projetos', icon: <ProjectOutlined />, permission: 'career.projects.read' },
      { key: 'career-technologies', section: 'nav.sectionRecords', labelKey: 'nav.careerTechnologies', path: '/carreira/tecnologias', icon: <CodeOutlined />, permission: 'career.technologies.read' },
      { key: 'career-credentials', section: 'nav.sectionRecords', labelKey: 'nav.careerCredentials', path: '/carreira/formacao', icon: <TrophyOutlined />, permission: 'career.credentials.read' },
      { key: 'career-profile', section: 'nav.sectionRecords', labelKey: 'nav.careerProfile', path: '/carreira/perfil', icon: <IdcardOutlined />, permission: 'career.profile.read' },
    ],
  },
  {
    key: 'projects',
    feature: 'projects',
    labelKey: 'nav.projects',
    icon: <ProjectOutlined />,
    screens: [
      { key: 'projects-list', labelKey: 'nav.projects', path: '/projects', icon: <ProjectOutlined />, permission: 'projects.projects.read' },
    ],
  },
  {
    key: 'whiteboards',
    feature: 'whiteboards',
    labelKey: 'nav.whiteboards',
    icon: <BlockOutlined />,
    screens: [
      { key: 'whiteboards-list', labelKey: 'nav.whiteboards', path: '/whiteboards', icon: <BlockOutlined />, permission: 'whiteboards.boards.read' },
    ],
  },
  {
    key: 'notes',
    feature: 'notes',
    labelKey: 'nav.notes',
    icon: <BookOutlined />,
    screens: [
      { key: 'notes-spaces', labelKey: 'nav.notesSpaces', path: '/notes', icon: <FileTextOutlined />, permission: 'notes.spaces.read' },
    ],
  },
  {
    key: 'mail',
    feature: 'communications',
    labelKey: 'nav.mail',
    icon: <MailOutlined />,
    screens: [
      { key: 'mail-inbox', labelKey: 'nav.mailInbox', path: '/mail', icon: <MailOutlined />, permission: 'communications.messages.read' },
      { key: 'mail-accounts', labelKey: 'nav.mailAccounts', path: '/mail/accounts', icon: <UserOutlined />, permission: 'communications.mailboxes.read' },
      { key: 'mail-rules', labelKey: 'nav.mailRules', path: '/mail/rules', icon: <FilterOutlined />, permission: 'communications.rules.read' },
    ],
  },
  {
    key: 'files',
    feature: 'files',
    labelKey: 'nav.files',
    icon: <FolderOpenOutlined />,
    screens: [
      { key: 'files-library', labelKey: 'nav.filesLibrary', path: '/files/library', icon: <BookOutlined />, permission: 'files.library.read' },
      { key: 'files-catalog', labelKey: 'nav.filesCatalog', path: '/files', icon: <FolderOpenOutlined />, permission: 'files.entries.read' },
      { key: 'files-roots', labelKey: 'nav.filesRoots', path: '/files/roots', icon: <HddOutlined />, permission: 'files.roots.read' },
      { key: 'files-filters', labelKey: 'nav.filesFilters', path: '/files/filters', icon: <FilterOutlined />, permission: 'files.filters.read' },
      { key: 'files-review', labelKey: 'nav.filesReview', path: '/files/review', icon: <CheckSquareFilled />, permission: 'files.review.read' },
      { key: 'files-settings', labelKey: 'nav.filesSettings', path: '/files/settings', icon: <SettingOutlined />, permission: 'files.preferences.read' },
    ],
  },
  {
    key: 'assistant',
    feature: 'assistant',
    labelKey: 'nav.assistant',
    icon: <RobotOutlined />,
    screens: [
      { key: 'assistant-bar', labelKey: 'nav.assistantBar', path: '/assistant', icon: <RobotOutlined />, permission: 'assistant.commands.run' },
      { key: 'assistant-settings', labelKey: 'nav.assistantSettings', path: '/settings/assistant', icon: <SettingOutlined />, permission: 'assistant.profile.read' },
    ],
  },
  {
    key: 'integrations',
    feature: 'integrations',
    labelKey: 'nav.integrations',
    icon: <ApiOutlined />,
    screens: [
      { key: 'connections', labelKey: 'nav.connections', path: '/integrations/connections', icon: <ApiOutlined />, permission: 'integrations.accounts.read' },
    ],
  },
  {
    key: 'channels',
    feature: 'channels',
    labelKey: 'nav.channels',
    icon: <NotificationOutlined />,
    screens: [
      { key: 'notifications', labelKey: 'nav.notifications', path: '/channels/notifications', icon: <NotificationOutlined />, permission: 'channels.notifications.read' },
    ],
  },
  {
    key: 'account',
    place: 'user-menu',
    labelKey: 'nav.account',
    icon: <SafetyOutlined />,
    screens: [
      { key: 'profile', labelKey: 'nav.profile', path: '/account', icon: <HomeOutlined /> },
      { key: 'security', labelKey: 'nav.security', path: '/account/security', icon: <SafetyOutlined /> },
      { key: 'api-keys', labelKey: 'nav.apiKeys', path: '/account/api-keys', icon: <KeyOutlined /> },
      { key: 'settings', labelKey: 'nav.settings', path: '/settings', icon: <SettingOutlined /> },
    ],
  },
  {
    key: 'admin',
    place: 'footer',
    labelKey: 'nav.admin',
    icon: <ControlOutlined />,
    screens: [
      { key: 'admin-users', labelKey: 'nav.adminUsers', path: '/admin/users', icon: <TeamOutlined />, permission: 'admin.users.read' },
      { key: 'admin-roles', labelKey: 'nav.adminRoles', path: '/admin/roles', icon: <SafetyCertificateOutlined />, permission: 'admin.roles.read' },
      { key: 'admin-features', labelKey: 'nav.adminFeatures', path: '/admin/features', icon: <ControlOutlined />, permission: 'admin.features.manage' },
      { key: 'admin-api-keys', labelKey: 'nav.adminApiKeys', path: '/admin/api-keys', icon: <KeyOutlined />, permission: 'admin.keys.read' },
      { key: 'admin-audit', labelKey: 'nav.adminAudit', path: '/admin/audit', icon: <HistoryOutlined />, permission: 'admin.audit.read' },
    ],
  },
]
