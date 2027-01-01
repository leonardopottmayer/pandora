import type { ComponentType } from 'react'
import { Navigate, createBrowserRouter } from 'react-router-dom'
import { ProtectedRoute, PublicOnlyRoute } from '@/modules/identity/components/RouteGuards'
import { LoginPage } from '@/modules/identity/pages/LoginPage'
import { RegisterPage } from '@/modules/identity/pages/RegisterPage'
import { MfaChallengePage } from '@/modules/identity/pages/MfaChallengePage'
import { ForgotPasswordPage } from '@/modules/identity/pages/ForgotPasswordPage'
import { ResetPasswordPage } from '@/modules/identity/pages/ResetPasswordPage'
import { ActivateAccountPage } from '@/modules/identity/pages/ActivateAccountPage'
import { NotFoundPage } from '@/pages/NotFoundPage'

// Each screen downloads when it is first opened, not with the app: one bundle with every module was
// 3.9 MB. The router waits for the chunk before it navigates, so the current screen stays meanwhile.
const page = <M,>(load: () => Promise<M>, name: keyof M) => async () => ({
  Component: (await load())[name] as ComponentType,
})

export const router = createBrowserRouter([
  // Public (redirect if already authenticated)
  { path: '/login', element: <PublicOnlyRoute><LoginPage /></PublicOnlyRoute> },
  { path: '/register', element: <PublicOnlyRoute><RegisterPage /></PublicOnlyRoute> },
  { path: '/mfa', element: <PublicOnlyRoute><MfaChallengePage /></PublicOnlyRoute> },
  { path: '/forgot-password', element: <PublicOnlyRoute><ForgotPasswordPage /></PublicOnlyRoute> },

  // Open public routes (accessed via email link)
  { path: '/reset-password', element: <ResetPasswordPage /> },
  { path: '/activate', element: <ActivateAccountPage /> },
  // A page's public link: read without signing in, whoever opens it.
  { path: '/p/:token', lazy: page(() => import('@/modules/notes/pages/PublicPage'), 'PublicPage') },

  // Protected (inside the AppLayout)
  {
    element: <ProtectedRoute />,
    children: [
      { index: true, lazy: page(() => import('@/pages/HomePage'), 'HomePage') },
      { path: 'account', lazy: page(() => import('@/modules/identity/pages/ProfilePage'), 'ProfilePage') },
      { path: 'account/security', lazy: page(() => import('@/modules/identity/pages/SecurityPage'), 'SecurityPage') },
      { path: 'account/password', lazy: page(() => import('@/modules/identity/pages/ChangePasswordPage'), 'ChangePasswordPage') },
      { path: 'account/api-keys', lazy: page(() => import('@/modules/identity/pages/apiKeys/ApiKeysPage'), 'ApiKeysPage') },
      // Devices became API keys (2026-12).
      { path: 'account/devices', element: <Navigate to="/account/api-keys" replace /> },
      { path: 'settings', lazy: page(() => import('@/modules/identity/pages/SettingsPage'), 'SettingsPage') },
      { path: 'settings/assistant', lazy: page(() => import('@/modules/assistant/pages/AssistantSettingsPage'), 'AssistantSettingsPage') },
      { path: 'assistant', lazy: page(() => import('@/modules/assistant/pages/AssistantPage'), 'AssistantPage') },

      // Integrations
      { path: 'integrations/connections', lazy: page(() => import('@/modules/integrations/pages/ConnectionsPage'), 'ConnectionsPage') },

      // Channels
      { path: 'channels/notifications', lazy: page(() => import('@/modules/channels/pages/NotificationsPage'), 'NotificationsPage') },

      // Goals
      { path: 'radar', lazy: page(() => import('@/modules/radar/pages/RadarFeedPage'), 'RadarFeedPage') },
      { path: 'radar/:radarId', lazy: page(() => import('@/modules/radar/pages/RadarFeedPage'), 'RadarFeedPage') },
      { path: 'radar/:radarId/sources', lazy: page(() => import('@/modules/radar/pages/RadarSourcesPage'), 'RadarSourcesPage') },
      { path: 'radar/:radarId/settings', lazy: page(() => import('@/modules/radar/pages/RadarSettingsPage'), 'RadarSettingsPage') },
      { path: 'goals', lazy: page(() => import('@/modules/goals/pages/GoalsTodayPage'), 'GoalsTodayPage') },
      { path: 'goals/all', lazy: page(() => import('@/modules/goals/pages/GoalsAllPage'), 'GoalsAllPage') },
      { path: 'goals/:id', lazy: page(() => import('@/modules/goals/pages/GoalDetailPage'), 'GoalDetailPage') },
      { path: 'study', lazy: page(() => import('@/modules/study/pages/StudyTodayPage'), 'StudyTodayPage') },
      { path: 'study/review', lazy: page(() => import('@/modules/study/pages/StudyReviewPage'), 'StudyReviewPage') },
      { path: 'study/settings', lazy: page(() => import('@/modules/study/pages/StudySettingsPage'), 'StudySettingsPage') },
      { path: 'study/topics', lazy: page(() => import('@/modules/study/pages/StudyTopicsPage'), 'StudyTopicsPage') },
      { path: 'study/topics/:id', lazy: page(() => import('@/modules/study/pages/StudyTopicPage'), 'StudyTopicPage') },
      { path: 'study/topics/:id/drafts', lazy: page(() => import('@/modules/study/pages/StudyDraftsPage'), 'StudyDraftsPage') },

      { path: 'carreira', lazy: page(() => import('@/modules/career/pages/CareerOverviewPage'), 'CareerOverviewPage') },
      { path: 'carreira/caixa', lazy: page(() => import('@/modules/career/pages/CareerInboxPage'), 'CareerInboxPage') },
      { path: 'carreira/conquistas', lazy: page(() => import('@/modules/career/pages/CareerAchievementsPage'), 'CareerAchievementsPage') },
      { path: 'carreira/documentos', lazy: page(() => import('@/modules/career/pages/CareerDocumentsPage'), 'CareerDocumentsPage') },
      { path: 'carreira/documentos/:id', lazy: page(() => import('@/modules/career/pages/CareerDocumentEditorPage'), 'CareerDocumentEditorPage') },
      { path: 'carreira/regras', lazy: page(() => import('@/modules/career/pages/CareerRulesPage'), 'CareerRulesPage') },
      { path: 'carreira/registro', lazy: page(() => import('@/modules/career/pages/CareerLogPage'), 'CareerLogPage') },
      { path: 'carreira/empresas', lazy: page(() => import('@/modules/career/pages/CareerCompaniesPage'), 'CareerCompaniesPage') },
      { path: 'carreira/projetos', lazy: page(() => import('@/modules/career/pages/CareerProjectsPage'), 'CareerProjectsPage') },
      { path: 'carreira/tecnologias', lazy: page(() => import('@/modules/career/pages/CareerTechnologiesPage'), 'CareerTechnologiesPage') },
      { path: 'carreira/formacao', lazy: page(() => import('@/modules/career/pages/CareerCredentialsPage'), 'CareerCredentialsPage') },
      { path: 'carreira/perfil', lazy: page(() => import('@/modules/career/pages/CareerProfilePage'), 'CareerProfilePage') },
      { path: 'whiteboards', lazy: page(() => import('@/modules/whiteboards/pages/WhiteboardsListPage'), 'WhiteboardsListPage') },
      { path: 'whiteboards/:id', lazy: page(() => import('@/modules/whiteboards/pages/BoardPage'), 'BoardPage') },
      { path: 'projects', lazy: page(() => import('@/modules/projects/pages/ProjectsListPage'), 'ProjectsListPage') },
      {
        path: 'projects/:key',
        lazy: page(() => import('@/modules/projects/pages/ProjectLayout'), 'ProjectLayout'),
        children: [
          { index: true, lazy: page(() => import('@/modules/projects/pages/OverviewPage'), 'OverviewPage') },
          { path: 'items', lazy: page(() => import('@/modules/projects/pages/ProjectPage'), 'ProjectPage') },
          { path: 'items/:itemKey', lazy: page(() => import('@/modules/projects/pages/ItemPage'), 'ItemPage') },
          { path: 'boards', lazy: page(() => import('@/modules/projects/pages/BoardPage'), 'BoardPage') },
          { path: 'boards/:boardId', lazy: page(() => import('@/modules/projects/pages/BoardPage'), 'BoardPage') },
          { path: 'backlog', lazy: page(() => import('@/modules/projects/pages/BacklogPage'), 'BacklogPage') },
          { path: 'backlog/:levelId', lazy: page(() => import('@/modules/projects/pages/BacklogPage'), 'BacklogPage') },
          { path: 'sprints', lazy: page(() => import('@/modules/projects/pages/SprintsPage'), 'SprintsPage') },
          { path: 'sprints/:iterationId', lazy: page(() => import('@/modules/projects/pages/SprintsPage'), 'SprintsPage') },
          { path: 'roadmap', lazy: page(() => import('@/modules/projects/pages/RoadmapPage'), 'RoadmapPage') },
          { path: 'releases', lazy: page(() => import('@/modules/projects/pages/ReleasesPage'), 'ReleasesPage') },
          { path: 'queries', lazy: page(() => import('@/modules/projects/pages/QueriesPage'), 'QueriesPage') },
          { path: 'queries/:queryId', lazy: page(() => import('@/modules/projects/pages/QueriesPage'), 'QueriesPage') },
          { path: 'reports', lazy: page(() => import('@/modules/projects/pages/ReportsPage'), 'ReportsPage') },
          { path: 'dashboards', lazy: page(() => import('@/modules/projects/pages/DashboardsPage'), 'DashboardsPage') },
          { path: 'dashboards/:dashboardId', lazy: page(() => import('@/modules/projects/pages/DashboardsPage'), 'DashboardsPage') },
          { path: 'settings', lazy: page(() => import('@/modules/projects/pages/SettingsPage'), 'SettingsPage') },
          { path: 'settings/:section', lazy: page(() => import('@/modules/projects/pages/SettingsPage'), 'SettingsPage') },
        ],
      },

      // Finances (telas reais substituem o placeholder conforme cada area e implementada)
      { path: 'finances/overview', lazy: page(() => import('@/modules/finances/pages/overview/OverviewPage'), 'OverviewPage') },
      { path: 'finances/budgets', lazy: page(() => import('@/modules/finances/pages/budgets/BudgetsPage'), 'BudgetsPage') },
      { path: 'finances/calculator', lazy: page(() => import('@/modules/finances/pages/calculator/CalculatorPage'), 'CalculatorPage') },
      { path: 'finances/accounts', lazy: page(() => import('@/modules/finances/pages/accounts/AccountsListPage'), 'AccountsListPage') },
      { path: 'finances/accounts/:id', lazy: page(() => import('@/modules/finances/pages/accounts/AccountDetailPage'), 'AccountDetailPage') },
      { path: 'finances/transactions', lazy: page(() => import('@/modules/finances/pages/transactions/TransactionsListPage'), 'TransactionsListPage') },
      { path: 'finances/recurring', lazy: page(() => import('@/modules/finances/pages/recurring/RecurringTransactionsListPage'), 'RecurringTransactionsListPage') },
      { path: 'finances/investments', lazy: page(() => import('@/modules/finances/pages/investments/InvestmentsPage'), 'InvestmentsPage') },
      { path: 'finances/investments/classes', lazy: page(() => import('@/modules/finances/pages/investments/AssetClassesPage'), 'AssetClassesPage') },
      { path: 'finances/inbox', lazy: page(() => import('@/modules/finances/pages/inbox/InboxPage'), 'InboxPage') },
      { path: 'finances/cards', lazy: page(() => import('@/modules/finances/pages/cards/CardsListPage'), 'CardsListPage') },
      { path: 'finances/cards/:id', lazy: page(() => import('@/modules/finances/pages/cards/CardDetailPage'), 'CardDetailPage') },
      { path: 'finances/statements/:id', lazy: page(() => import('@/modules/finances/pages/statements/StatementDetailPage'), 'StatementDetailPage') },
      { path: 'finances/categories', lazy: page(() => import('@/modules/finances/pages/categories/CategoriesListPage'), 'CategoriesListPage') },
      { path: 'finances/collections', lazy: page(() => import('@/modules/finances/pages/collections/CollectionsListPage'), 'CollectionsListPage') },
      { path: 'finances/collections/:id', lazy: page(() => import('@/modules/finances/pages/collections/CollectionDetailPage'), 'CollectionDetailPage') },
      { path: 'finances/tags', lazy: page(() => import('@/modules/finances/pages/tags/TagsListPage'), 'TagsListPage') },
      { path: 'finances/audit', lazy: page(() => import('@/modules/finances/pages/audit/AuditPage'), 'AuditPage') },
      { path: 'finances/imports', lazy: page(() => import('@/modules/finances/pages/imports/ImportsListPage'), 'ImportsListPage') },
      { path: 'finances/imports/:id', lazy: page(() => import('@/modules/finances/pages/imports/ImportDetailPage'), 'ImportDetailPage') },
      { path: 'finances/settings', lazy: page(() => import('@/modules/finances/pages/settings/FinancesSettingsPage'), 'FinancesSettingsPage') },
      { path: 'finances/import-layouts', lazy: page(() => import('@/modules/finances/pages/imports/ImportLayoutsPage'), 'ImportLayoutsPage') },

      // Notes
      // Agenda
      { path: 'agenda', lazy: page(() => import('@/modules/agenda/pages/today/TodayPage'), 'TodayPage') },
      { path: 'agenda/reminders', lazy: page(() => import('@/modules/agenda/pages/reminders/RemindersListPage'), 'RemindersListPage') },
      { path: 'agenda/tasks', lazy: page(() => import('@/modules/agenda/pages/tasks/TasksListPage'), 'TasksListPage') },
      { path: 'agenda/calendar', lazy: page(() => import('@/modules/agenda/pages/calendar/CalendarPage'), 'CalendarPage') },
      { path: 'agenda/settings', lazy: page(() => import('@/modules/agenda/pages/settings/AgendaSettingsPage'), 'AgendaSettingsPage') },

      { path: 'notes', lazy: page(() => import('@/modules/notes/pages/SpacesPage'), 'SpacesPage') },
      // Before the :id route, so "graph" is read as the view and not as a page id.
      { path: 'notes/graph', lazy: page(() => import('@/modules/notes/pages/NotesGraphPage'), 'NotesGraphPage') },
      // The Notes library became the shared one in Files.
      { path: 'notes/library', element: <Navigate to="/files/library" replace /> },
      { path: 'notes/s/:spaceId', lazy: page(() => import('@/modules/notes/pages/NotesPage'), 'NotesPage') },
      { path: 'notes/f/:folderId', lazy: page(() => import('@/modules/notes/pages/NotesPage'), 'NotesPage') },
      { path: 'notes/:id', lazy: page(() => import('@/modules/notes/pages/NotesPage'), 'NotesPage') },

      // Files
      { path: 'files/library', lazy: page(() => import('@/modules/files/pages/LibraryPage'), 'LibraryPage') },
      { path: 'files', lazy: page(() => import('@/modules/files/pages/CatalogPage'), 'CatalogPage') },
      { path: 'files/roots', lazy: page(() => import('@/modules/files/pages/RootsPage'), 'RootsPage') },
      { path: 'files/filters', lazy: page(() => import('@/modules/files/pages/FiltersPage'), 'FiltersPage') },
      { path: 'files/review', lazy: page(() => import('@/modules/files/pages/ReviewPage'), 'ReviewPage') },
      { path: 'files/settings', lazy: page(() => import('@/modules/files/pages/FilesSettingsPage'), 'FilesSettingsPage') },

      // Communications
      { path: 'mail', lazy: page(() => import('@/modules/communications/pages/MailPage'), 'MailPage') },
      { path: 'mail/accounts', lazy: page(() => import('@/modules/communications/pages/MailAccountsPage'), 'MailAccountsPage') },
      { path: 'mail/rules', lazy: page(() => import('@/modules/communications/pages/MailRulesPage'), 'MailRulesPage') },

      // Admin
      { path: 'admin/users', lazy: page(() => import('@/modules/admin/pages/users/UsersPage'), 'UsersPage') },
      { path: 'admin/roles', lazy: page(() => import('@/modules/admin/pages/roles/RolesPage'), 'RolesPage') },
      { path: 'admin/features', lazy: page(() => import('@/modules/admin/pages/features/FeaturesPage'), 'FeaturesPage') },
      { path: 'admin/api-keys', lazy: page(() => import('@/modules/admin/pages/apiKeys/AdminApiKeysPage'), 'AdminApiKeysPage') },
      { path: 'admin/audit', lazy: page(() => import('@/modules/admin/pages/audit/AuditPage'), 'AuditPage') },
    ],
  },

  { path: '*', element: <NotFoundPage /> },
])
