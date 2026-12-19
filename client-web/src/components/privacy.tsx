import { useSyncExternalStore } from 'react'
import { useTranslation } from 'react-i18next'
import { Button, Tooltip } from 'antd'
import { EyeInvisibleOutlined, EyeOutlined } from '@ant-design/icons'

// Privacy mode: money formatters (Finances, Career salaries) print a mask instead of the amount. Remembered in this browser.
// The key keeps its Finances name so the choice saved before the move survives.
const KEY = 'finances.hideAmounts'
const listeners = new Set<() => void>()

function read(): boolean {
  try {
    return localStorage.getItem(KEY) === '1'
  } catch {
    return false
  }
}

let hidden = read()

export function amountsHidden(): boolean {
  return hidden
}

function setHidden(value: boolean) {
  hidden = value
  try {
    localStorage.setItem(KEY, value ? '1' : '0')
  } catch {
    // Storage blocked: the mode still works until the page reloads.
  }
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => listeners.delete(listener)
}

/**
 * The eye button for a screen heading that shows money. Calling it subscribes the screen, so the whole screen
 * redraws its amounts when the mode changes.
 */
export function usePrivacyToggle() {
  const { t } = useTranslation()
  const isHidden = useSyncExternalStore(subscribe, amountsHidden)
  const label = t(isHidden ? 'common.privacy.show' : 'common.privacy.hide')
  return (
    <Tooltip title={label}>
      <Button
        icon={isHidden ? <EyeInvisibleOutlined /> : <EyeOutlined />}
        aria-label={label}
        aria-pressed={isHidden}
        onClick={() => setHidden(!isHidden)}
      />
    </Tooltip>
  )
}
