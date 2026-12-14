import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocation, useNavigate } from 'react-router-dom'
import { Input, Modal, Typography, theme, type InputRef } from 'antd'
import {
  BellOutlined,
  BulbOutlined,
  CheckSquareOutlined,
  ClockCircleOutlined,
  LockOutlined,
  LogoutOutlined,
  PlusOutlined,
  SearchOutlined,
  ReadOutlined,
} from '@ant-design/icons'
import type { CreateLinkState } from '@/lib/useCreateFromLink'
import type { NavModule } from './navigation'
import { screenAt } from './navigationAccess'
import { loadRecent, matches, saveRecent } from './searchState'

interface Entry {
  key: string
  label: string
  hint?: string
  icon?: ReactNode
  run: () => void
}

/** "New …" actions open the form of a screen the user can see; the screen reads it with useCreateFromLink. */
const CREATE_ACTIONS = [
  { key: 'new-transaction', labelKey: 'search.newTransaction', path: '/finances/transactions', icon: <PlusOutlined /> },
  { key: 'new-reminder', labelKey: 'search.newReminder', path: '/agenda/reminders', icon: <BellOutlined /> },
  { key: 'new-task', labelKey: 'search.newTask', path: '/agenda/tasks', icon: <CheckSquareOutlined /> },
]

const isMac = typeof navigator !== 'undefined' && /Mac|iPhone|iPad/.test(navigator.userAgent)

/** The header's search (Ctrl/⌘ K): every screen the user can open, quick actions and the last screens visited. */
export function CommandSearch({
  modules,
  compact,
  onToggleTheme,
  onSignOut,
}: {
  modules: NavModule[]
  compact: boolean
  onToggleTheme: () => void
  onSignOut: () => void
}) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [open, setOpen] = useState(false)
  const [query, setQuery] = useState('')
  const [active, setActive] = useState(0)
  const inputRef = useRef<InputRef>(null)

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setOpen((o) => !o)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  useEffect(() => {
    const here = screenAt(modules, pathname)
    if (here) saveRecent(here.screen.path)
  }, [modules, pathname])

  const groups = useMemo(() => {
    if (!open) return []
    const screens: Entry[] = modules.flatMap((mod) =>
      mod.screens.map((screen) => {
        const label = t(screen.labelKey)
        const module = t(mod.labelKey)
        return { key: screen.path, label, hint: module !== label ? module : undefined, icon: screen.icon ?? mod.icon, run: () => navigate(screen.path) }
      }),
    )
    const visible = new Set(screens.map((s) => s.key))
    const actions: Entry[] = [
      ...CREATE_ACTIONS.filter((a) => visible.has(a.path)).map((a) => ({
        key: a.key,
        label: t(a.labelKey),
        icon: a.icon,
        run: () => navigate(a.path, { state: { create: Date.now() } satisfies CreateLinkState }),
      })),
      ...(visible.has('/study') ? [{ key: 'study-review', label: t('search.startReview'), icon: <ReadOutlined />, run: () => navigate('/study/review') }] : []),
      { key: 'password', label: t('nav.changePassword'), icon: <LockOutlined />, run: () => navigate('/account/password') },
      { key: 'theme', label: t('search.toggleTheme'), icon: <BulbOutlined />, run: onToggleTheme },
      { key: 'sign-out', label: t('nav.signOut'), icon: <LogoutOutlined />, run: onSignOut },
    ]
    const find = (list: Entry[]) => list.filter((e) => matches(query, `${e.label} ${e.hint ?? ''}`))
    const recent = query.trim()
      ? []
      : loadRecent().flatMap((path) => screens.filter((s) => s.key === path)).map((s) => ({ ...s, key: `recent:${s.key}`, icon: <ClockCircleOutlined /> }))
    return [
      { title: t('search.recent'), entries: recent },
      { title: t('search.actions'), entries: find(actions) },
      { title: t('search.screens'), entries: find(screens) },
    ].filter((g) => g.entries.length > 0)
  }, [open, modules, query, t, navigate, onToggleTheme, onSignOut])

  const flat = groups.flatMap((g) => g.entries)
  const current = Math.min(active, flat.length - 1)

  useEffect(() => {
    if (open) document.getElementById(`search-${flat[current]?.key}`)?.scrollIntoView({ block: 'nearest' })
  }, [open, current, flat])

  function close() {
    setOpen(false)
    setQuery('')
    setActive(0)
  }

  function run(entry: Entry | undefined) {
    if (!entry) return
    close()
    entry.run()
  }

  function onKeyDown(e: React.KeyboardEvent) {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
      e.preventDefault()
      const step = e.key === 'ArrowDown' ? 1 : -1
      setActive((current + step + flat.length) % Math.max(flat.length, 1))
    } else if (e.key === 'Enter') {
      e.preventDefault()
      run(flat[current])
    }
  }

  return (
    <>
      <button
        type="button"
        aria-label={t('search.open')}
        onClick={() => setOpen(true)}
        className="flex h-8 cursor-pointer items-center gap-2 rounded-lg px-3 text-sm leading-none transition-colors"
        style={{
          width: compact ? 32 : '100%',
          justifyContent: compact ? 'center' : 'flex-start',
          padding: compact ? 0 : undefined,
          border: `1px solid ${token.colorBorderSecondary}`,
          background: token.colorFillQuaternary,
          color: token.colorTextTertiary,
        }}
      >
        <SearchOutlined />
        {!compact && (
          <>
            <span className="flex-1 truncate text-left">{t('search.placeholder')}</span>
            <kbd
              className="rounded px-1.5 py-0.5 font-sans text-xs"
              style={{ border: `1px solid ${token.colorBorderSecondary}`, background: token.colorBgContainer }}
            >
              {isMac ? '⌘K' : 'Ctrl K'}
            </kbd>
          </>
        )}
      </button>

      <Modal
        open={open}
        onCancel={close}
        footer={null}
        closable={false}
        width={560}
        style={{ top: 80 }}
        destroyOnHidden
        afterOpenChange={(o) => o && inputRef.current?.focus()}
        styles={{ container: { padding: 0, overflow: 'hidden' } }}
      >
        <Input
          ref={inputRef}
          size="large"
          variant="borderless"
          prefix={<SearchOutlined style={{ color: token.colorTextTertiary }} />}
          placeholder={t('search.placeholder')}
          value={query}
          onChange={(e) => {
            setQuery(e.target.value)
            setActive(0)
          }}
          onKeyDown={onKeyDown}
          role="combobox"
          aria-expanded
          aria-controls="search-results"
          aria-activedescendant={flat[current] ? `search-${flat[current].key}` : undefined}
          style={{ padding: '12px 16px', borderBottom: `1px solid ${token.colorBorderSecondary}`, borderRadius: 0 }}
        />
        <div id="search-results" role="listbox" className="max-h-[60vh] overflow-y-auto p-2">
          {flat.length === 0 && (
            <Typography.Text type="secondary" className="block px-3 py-6 text-center">
              {t('search.empty')}
            </Typography.Text>
          )}
          {groups.map((group) => (
            <div key={group.title} role="group" aria-label={group.title} className="mb-1">
              <div className="px-3 pb-1 pt-2 text-xs font-semibold uppercase tracking-wider" style={{ color: token.colorTextTertiary }}>
                {group.title}
              </div>
              {group.entries.map((entry) => {
                const selected = flat[current]?.key === entry.key
                return (
                  <div
                    key={entry.key}
                    id={`search-${entry.key}`}
                    role="option"
                    aria-selected={selected}
                    onMouseMove={() => setActive(flat.indexOf(entry))}
                    onClick={() => run(entry)}
                    className="flex cursor-pointer items-center gap-3 rounded-lg px-3 py-2"
                    style={{ background: selected ? token.colorFillSecondary : undefined }}
                  >
                    <span style={{ color: token.colorTextSecondary }}>{entry.icon}</span>
                    <span className="flex-1 truncate">{entry.label}</span>
                    {entry.hint && <span className="text-xs" style={{ color: token.colorTextTertiary }}>{entry.hint}</span>}
                  </div>
                )
              })}
            </div>
          ))}
        </div>
      </Modal>
    </>
  )
}
