import { allows, isFeatureOn, type Access } from '@/modules/identity/lib/access'
import type { NavModule, NavScreen } from './navigation'

/** The modules and screens the user can open; a module with no screen left is dropped. */
export function visibleModules(modules: NavModule[], access: Access | null): NavModule[] {
  return modules
    .filter((mod) => !mod.feature || isFeatureOn(access, mod.feature))
    .map((mod) => ({ ...mod, screens: mod.screens.filter((screen) => allows(access, screen)) }))
    .filter((mod) => mod.screens.length > 0)
}

export type RouteAccess = 'allowed' | 'feature-off' | 'forbidden'

/** The screen a path belongs to: the one whose path is its longest prefix (`/finances/accounts/42` → Accounts). */
export function screenAt(modules: NavModule[], pathname: string): { mod: NavModule; screen: NavScreen } | null {
  let match: { mod: NavModule; screen: NavScreen } | null = null
  for (const mod of modules) {
    for (const screen of mod.screens) {
      const covers = screen.path === '/' ? pathname === '/' : pathname === screen.path || pathname.startsWith(`${screen.path}/`)
      if (covers && (!match || screen.path.length > match.screen.path.length)) match = { mod, screen }
    }
  }
  return match
}

/** Whether the user may open a path, judged by the screen it falls under; a path under no screen is allowed. */
export function routeAccess(modules: NavModule[], pathname: string, access: Access | null): RouteAccess {
  const match = screenAt(modules, pathname)
  if (!match) return 'allowed'

  const feature = match.screen.feature ?? match.mod.feature
  if (feature && !isFeatureOn(access, feature)) return 'feature-off'
  if (match.screen.permission && !allows(access, { permission: match.screen.permission })) return 'forbidden'
  return 'allowed'
}

/** The phone's bottom bar until the user picks their own. */
export const DEFAULT_MOBILE_SHORTCUTS = ['home', 'fin-transactions', 'agenda-today', 'notes-spaces']
export const MAX_MOBILE_SHORTCUTS = 4

/**
 * The bottom bar's screens: the chosen ones the user can open, in order; a key that is gone is skipped.
 * A module's first screen is named after the module ("Agenda", not "Today").
 */
export function mobileShortcuts(modules: NavModule[], keys: string[] | null): NavScreen[] {
  const screens = modules.flatMap((mod) =>
    mod.screens.map((screen, i) => (i === 0 ? { ...screen, labelKey: mod.labelKey } : screen)),
  )
  return (keys ?? DEFAULT_MOBILE_SHORTCUTS)
    .map((key) => screens.find((screen) => screen.key === key))
    .filter((screen): screen is NavScreen => !!screen)
    .slice(0, MAX_MOBILE_SHORTCUTS)
}
