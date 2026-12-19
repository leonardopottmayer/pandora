import { useState, useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { Outlet, useNavigate, useLocation, useNavigation } from 'react-router-dom'
import { Layout, Menu, Dropdown, Avatar, Button, Drawer, Tooltip, theme, type MenuProps } from 'antd'
import {
  MenuFoldOutlined,
  MenuUnfoldOutlined,
  UserOutlined,
  LogoutOutlined,
  LockOutlined,
  BulbOutlined,
  BulbFilled,
} from '@ant-design/icons'
import { useAuth } from '@/modules/identity/context/auth-context'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { onAccent } from '@/app/theme'
import { useAccess } from '@/modules/identity/hooks/useAccess'
import { NotFoundPage } from '@/pages/NotFoundPage'
import { ForbiddenPage } from '@/pages/ForbiddenPage'
import { navigationModules, type NavModule, type NavScreen } from './navigation'
import { mobileShortcuts, routeAccess, screenAt, visibleModules } from './navigationAccess'
import { MobileTabBar, TAB_BAR_HEIGHT } from './MobileTabBar'
import { loadCollapsed, saveCollapsed } from './sidebarState'
import { CommandSearch } from './CommandSearch'
import { Can } from '@/modules/identity/components/Can'
import { NotificationBell } from '@/modules/channels/components/NotificationBell'
import { useProjectMenu } from '@/modules/projects/hooks/useProjectMenu'

const { Header, Sider, Content } = Layout
type MenuItem = NonNullable<MenuProps['items']>[number]

const MOBILE_BREAKPOINT = 768
const SIDER_WIDTH = 240
const SIDER_COLLAPSED_WIDTH = 72
const HEADER_HEIGHT = 64

export function AppLayout() {
  const { t } = useTranslation()
  const { user, loginLabel, logout } = useAuth()
  const { isDark, setTheme, mobileShortcuts: shortcutKeys } = usePreferences()
  const navigate = useNavigate()
  const location = useLocation()
  // Uma tela aberta pela primeira vez baixa o próprio pedaço do app; a tela atual fica enquanto isso.
  const loadingScreen = useNavigation().state === 'loading'
  const { token } = theme.useToken()
  const access = useAccess()
  const modules = visibleModules(navigationModules, access)
  const currentAccess = routeAccess(navigationModules, location.pathname, access)

  const [siderCollapsed, setSiderCollapsed] = useState(loadCollapsed)
  // Only the current screen's module opens by itself; what the user opens by hand lasts while they stay in it.
  const [opened, setOpened] = useState<{ in?: string; keys: string[] }>({ keys: [] })
  const [popupKeys, setPopupKeys] = useState<string[]>([])
  const [mobileDrawerOpen, setMobileDrawerOpen] = useState(false)
  const [isMobile, setIsMobile] = useState(
    typeof window !== 'undefined' && window.innerWidth < MOBILE_BREAKPOINT,
  )

  useEffect(() => {
    const handleResize = () => setIsMobile(window.innerWidth < MOBILE_BREAKPOINT)
    window.addEventListener('resize', handleResize)
    return () => window.removeEventListener('resize', handleResize)
  }, [])

  async function handleLogout() {
    await logout()
    navigate('/login', { replace: true })
  }

  const goTo = (path: string) => {
    navigate(path)
    if (isMobile) setMobileDrawerOpen(false)
  }
  // Projects lists the current project's sections under a project picker, not one fixed screen.
  const projectMenu = useProjectMenu(goTo)
  const screenItem = (screen: NavScreen): MenuItem => ({
    key: screen.path,
    icon: screen.icon,
    label: t(screen.labelKey),
    onClick: () => goTo(screen.path),
  })

  /** A module with one screen is a plain item; screens with a section are listed under its heading. */
  function moduleItem(mod: NavModule): MenuItem {
    if (mod.key === 'projects' && projectMenu) return projectMenu.item
    if (mod.screens.length === 1) return { ...screenItem(mod.screens[0]), icon: mod.icon, label: t(mod.labelKey) } as MenuItem
    const children: MenuItem[] = []
    let group = null as { type: 'group'; key: string; label: string; children: MenuItem[] } | null
    for (const screen of mod.screens) {
      if (!screen.section) {
        group = null
        children.push(screenItem(screen))
        continue
      }
      if (group?.key !== screen.section) {
        group = { type: 'group', key: screen.section, label: t(screen.section), children: [] }
        children.push(group)
      }
      group.children.push(screenItem(screen))
    }
    return { key: mod.key, icon: mod.icon, label: t(mod.labelKey), children }
  }

  const footerModules = modules.filter((m) => m.place === 'footer')
  const menuItems: MenuItem[] = [
    ...modules.filter((m) => !m.place).map(moduleItem),
    ...(footerModules.length > 0 ? [{ type: 'divider' } as MenuItem, ...footerModules.map(moduleItem)] : []),
  ]

  const here = screenAt(modules, location.pathname)
  const selectedKeys = projectMenu?.selectedKey ? [projectMenu.selectedKey] : here ? [here.screen.path] : []
  const currentModule = here?.mod.key
  const openModules = opened.in === currentModule ? opened.keys : currentModule ? [currentModule] : []

  const isCollapsed = !isMobile && siderCollapsed
  const pad = isMobile ? 12 : 24
  // A phone has less room above the page, and its bottom bar under it.
  const headerHeight = isMobile ? 56 : HEADER_HEIGHT
  const bottomPad = isMobile ? `calc(${pad + TAB_BAR_HEIGHT}px + env(safe-area-inset-bottom))` : `max(${pad}px, env(safe-area-inset-bottom))`

  // Collapsed, an open key is a hover popup, not the user's choice of what stays open: they are kept apart.
  function handleOpenChange(openKeys: string[]) {
    if (isCollapsed) {
      setPopupKeys(openKeys)
      return
    }
    setOpened({ in: currentModule, keys: openKeys })
  }

  function toggleCollapsed() {
    saveCollapsed(!siderCollapsed)
    setSiderCollapsed(!siderCollapsed)
    setPopupKeys([])
  }

  // Account screens live here and in the search, not in the sidebar.
  const accountScreens = modules.find((m) => m.place === 'user-menu')?.screens ?? []
  const userMenuItems: MenuProps['items'] = [
    ...accountScreens.map((screen) => ({ key: screen.key, icon: screen.icon, label: t(screen.labelKey), onClick: () => navigate(screen.path) })),
    {
      key: 'change-password',
      icon: <LockOutlined />,
      label: t('nav.changePassword'),
      onClick: () => navigate('/account/password'),
    },
    { type: 'divider' },
    { key: 'logout', icon: <LogoutOutlined />, label: t('nav.signOut'), danger: true, onClick: handleLogout },
  ]

  const displayName = user?.name ?? loginLabel ?? t('nav.account')

  const siderMenu = (
    <Menu
      mode="inline"
      selectedKeys={selectedKeys}
      openKeys={isCollapsed ? popupKeys : openModules}
      onOpenChange={handleOpenChange}
      items={menuItems}
      style={{ height: '100%', borderRight: 0, paddingTop: 8 }}
    />
  )

  return (
    // dvh, not vh: on a phone 100vh counts the address bar too, and the page always scrolls by its height.
    <Layout style={{ minHeight: '100dvh' }}>
      <Header
        style={{
          position: 'sticky',
          top: 0,
          zIndex: 1000,
          height: headerHeight,
          lineHeight: `${headerHeight}px`,
          // viewport-fit=cover: a phone on its side puts the notch over the page's edges.
          padding: '0 max(16px, env(safe-area-inset-right)) 0 max(16px, env(safe-area-inset-left))',
          background: token.colorBgContainer,
          borderBottom: `1px solid ${token.colorBorderSecondary}`,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
        }}
      >
        <div className="flex items-center gap-2">
          {!isMobile && (
            <Button
              type="text"
              icon={siderCollapsed ? <MenuUnfoldOutlined /> : <MenuFoldOutlined />}
              onClick={toggleCollapsed}
              style={{ fontSize: 16 }}
            />
          )}
          <div className="flex items-center gap-2 select-none">
            <div
              className="flex items-center justify-center rounded-lg font-bold text-sm"
              style={{
                width: 32,
                height: 32,
                background: `linear-gradient(135deg, ${token.colorPrimary}, ${token.colorPrimaryActive})`,
                color: onAccent(token.colorPrimary),
                flexShrink: 0,
              }}
            >
              P
            </div>
            <span
              className="hidden sm:block font-semibold text-base leading-none"
              style={{ color: token.colorText }}
            >
              Pandora
            </span>
          </div>
        </div>

        <div className={`flex min-w-0 px-3 ${isMobile ? 'ml-auto' : 'max-w-md flex-1'}`}>
          <CommandSearch
            modules={modules}
            compact={isMobile}
            onToggleTheme={() => setTheme(isDark ? 'light' : 'dark')}
            onSignOut={handleLogout}
          />
        </div>

        <div className="flex items-center gap-1">
          <Can permission="channels.notifications.read">
            <NotificationBell />
          </Can>
          <Tooltip title={isDark ? t('theme.toLight') : t('theme.toDark')}>
            <Button
              type="text"
              icon={isDark ? <BulbFilled style={{ color: '#fadb14' }} /> : <BulbOutlined />}
              onClick={() => setTheme(isDark ? 'light' : 'dark')}
              style={{ fontSize: 16 }}
            />
          </Tooltip>

          <Dropdown menu={{ items: userMenuItems }} trigger={['click']} placement="bottomRight">
            <div
              className="flex items-center gap-2 cursor-pointer rounded-lg px-2 py-1 transition-colors hover:bg-black/5"
              style={{ userSelect: 'none' }}
            >
              <Avatar
                size="small"
                icon={<UserOutlined />}
                style={{ background: token.colorPrimary, color: onAccent(token.colorPrimary), flexShrink: 0 }}
              />
              <span
                className="hidden sm:block text-sm font-medium max-w-[160px] truncate"
                style={{ color: token.colorText }}
              >
                {displayName}
              </span>
            </div>
          </Dropdown>
        </div>
      </Header>

      <Layout style={{ flex: 1 }}>
        {!isMobile && (
          <Sider
            collapsed={siderCollapsed}
            width={SIDER_WIDTH}
            collapsedWidth={SIDER_COLLAPSED_WIDTH}
            style={{
              position: 'sticky',
              top: HEADER_HEIGHT,
              height: `calc(100dvh - ${HEADER_HEIGHT}px)`,
              overflow: 'auto',
              flexShrink: 0,
              background: token.colorBgContainer,
              borderRight: `1px solid ${token.colorBorderSecondary}`,
            }}
          >
            {siderMenu}
          </Sider>
        )}

        {isMobile && (
          <Drawer
            placement="bottom"
            open={mobileDrawerOpen}
            onClose={() => setMobileDrawerOpen(false)}
            size="85dvh"
            styles={{ body: { padding: '0 0 env(safe-area-inset-bottom)' } }}
            title={
              <div className="flex items-center gap-2">
                <div
                  className="flex items-center justify-center rounded-lg font-bold text-sm"
                  style={{
                    width: 28,
                    height: 28,
                    background: `linear-gradient(135deg, ${token.colorPrimary}, ${token.colorPrimaryActive})`,
                    color: onAccent(token.colorPrimary),
                  }}
                >
                  P
                </div>
                <span className="font-semibold">Pandora</span>
              </div>
            }
          >
            {siderMenu}
          </Drawer>
        )}

        <Content
          style={{
            padding: `${pad}px max(${pad}px, env(safe-area-inset-right)) ${bottomPad} max(${pad}px, env(safe-area-inset-left))`,
            background: token.colorBgLayout,
            minHeight: `calc(100dvh - ${headerHeight}px)`,
            overflow: 'auto',
          }}
        >
          {loadingScreen && (
            <div
              aria-hidden
              className="fixed left-0 top-0 z-[1100] h-0.5 w-full animate-pulse"
              style={{ background: token.colorPrimary }}
            />
          )}
          {currentAccess === 'allowed' && <Outlet />}
          {currentAccess === 'feature-off' && <NotFoundPage />}
          {currentAccess === 'forbidden' && <ForbiddenPage />}
        </Content>
      </Layout>

      {isMobile && (
        <MobileTabBar
          screens={mobileShortcuts(modules, shortcutKeys)}
          currentKey={here?.screen.key}
          onOpen={goTo}
          onMore={() => setMobileDrawerOpen(true)}
        />
      )}
    </Layout>
  )
}
