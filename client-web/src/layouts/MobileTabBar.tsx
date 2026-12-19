import { useTranslation } from 'react-i18next'
import { theme } from 'antd'
import { MenuOutlined } from '@ant-design/icons'
import type { ReactNode } from 'react'
import type { NavScreen } from './navigation'

export const TAB_BAR_HEIGHT = 56

interface MobileTabBarProps {
  screens: NavScreen[]
  /** Key of the screen the user is on, to mark its tab. */
  currentKey?: string
  onOpen: (path: string) => void
  onMore: () => void
}

/** The phone's main navigation: the user's shortcuts and "More", which opens the whole menu. */
export function MobileTabBar({ screens, currentKey, onOpen, onMore }: MobileTabBarProps) {
  const { t } = useTranslation()
  const { token } = theme.useToken()

  const tab = (key: string, icon: ReactNode, label: string, onClick: () => void, active = false) => (
    <button
      key={key}
      type="button"
      onClick={onClick}
      aria-current={active ? 'page' : undefined}
      className="flex min-w-0 flex-1 cursor-pointer flex-col items-center justify-center gap-0.5 border-0 bg-transparent p-0"
      style={{ color: active ? token.colorPrimaryText : token.colorTextSecondary }}
    >
      <span className="text-xl leading-none">{icon}</span>
      <span className="w-full truncate text-[11px] leading-tight">{label}</span>
    </button>
  )

  return (
    <nav
      aria-label={t('nav.mobileBar')}
      className="fixed inset-x-0 bottom-0 z-[1000] flex"
      style={{
        height: `calc(${TAB_BAR_HEIGHT}px + env(safe-area-inset-bottom))`,
        padding: '0 env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)',
        background: token.colorBgContainer,
        borderTop: `1px solid ${token.colorBorderSecondary}`,
      }}
    >
      {screens.map((screen) =>
        tab(screen.key, screen.icon, t(screen.labelKey), () => onOpen(screen.path), screen.key === currentKey),
      )}
      {tab('more', <MenuOutlined />, t('nav.more'), onMore)}
    </nav>
  )
}
