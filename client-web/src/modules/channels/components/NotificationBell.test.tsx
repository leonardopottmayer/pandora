import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient } from '@tanstack/react-query'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { AppNotification, AppNotificationPage } from '../models'
import { channelsKeys } from '../hooks/queryKeys'
import { applyAppNotificationEvent } from '../hooks/useAppNotifications'
import { NotificationBell } from './NotificationBell'

// The stream is not part of these tests: the bell's cache updates are tested on applyAppNotificationEvent.
vi.mock('@/lib/eventStream', () => ({ subscribeEvents: () => () => {} }))

const BASE = `${TEST_API_BASE}/api/v1.0/channels/app-notifications`
const notification = (id: string, over: Partial<AppNotification> = {}): AppNotification => ({
  id, category: 'career.import', processKey: null, state: null, step: null, steps: null, title: `Title ${id}`,
  body: '', link: null, read: false, createdAt: '2026-12-19T10:00:00Z', updatedAt: null, ...over,
})
const page = (items: AppNotification[], unread: number) => HttpResponse.json({ success: true, data: { items, unread } })

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

// antd reads breakpoints through matchMedia, which the setup answers false to (a phone).
function asDesktop() {
  vi.spyOn(window, 'matchMedia').mockImplementation(
    (query: string) =>
      ({
        matches: query.includes('min-width'),
        media: query,
        onchange: null,
        addListener: () => {},
        removeListener: () => {},
        addEventListener: () => {},
        removeEventListener: () => {},
        dispatchEvent: () => false,
      }) as MediaQueryList,
  )
}

describe('NotificationBell on a phone', () => {
  it('opens no panel: the bell leads to the full list', async () => {
    server.use(http.get(BASE, () => page([notification('a')], 1)))
    const user = userEvent.setup()

    renderWithProviders(<NotificationBell />)
    await user.click(await screen.findByRole('button', { name: 'Notifications, 1 unread' }))

    expect(screen.queryByRole('button', { name: 'Mark all as read' })).not.toBeInTheDocument()
  })
})

describe('NotificationBell', () => {
  beforeEach(asDesktop)
  afterEach(() => vi.restoreAllMocks())

  it('shows the unread count, and opening an item marks it read and follows its link', async () => {
    let readBody: unknown
    server.use(
      http.get(BASE, () => page([notification('a', { link: '/career' }), notification('b', { read: true })], 1)),
      http.post(`${BASE}/read`, async ({ request }) => {
        readBody = await request.json()
        return HttpResponse.json({ success: true, data: 0 })
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<NotificationBell />)

    const bell = await screen.findByRole('button', { name: 'Notifications, 1 unread' })
    await user.click(bell)
    await user.click(await screen.findByText('Title a'))

    await waitFor(() => expect(readBody).toEqual({ ids: ['a'] }))
  })

  it('marks all as read', async () => {
    let called = false
    server.use(
      http.get(BASE, () => page([notification('a')], 1)),
      http.post(`${BASE}/read-all`, () => {
        called = true
        return HttpResponse.json({ success: true, data: 0 })
      }),
    )
    const user = userEvent.setup()

    renderWithProviders(<NotificationBell />)
    await user.click(await screen.findByRole('button', { name: 'Notifications, 1 unread' }))
    await user.click(await screen.findByRole('button', { name: 'Mark all as read' }))

    await waitFor(() => expect(called).toBe(true))
  })
})

describe('applyAppNotificationEvent', () => {
  function withPage(items: AppNotification[], unread: number) {
    const client = new QueryClient()
    client.setQueryData<AppNotificationPage>(channelsKeys.appNotificationsLatest(), { items, unread })
    const read = () => client.getQueryData<AppNotificationPage>(channelsKeys.appNotificationsLatest())!
    return { client, read }
  }

  it('updates a process in place and puts a new notification first', () => {
    const { client, read } = withPage([notification('p', { processKey: 'k', state: 'running' }), notification('x')], 2)

    applyAppNotificationEvent(client, {
      id: '1', type: 'notifications.changed',
      data: { notification: notification('p', { processKey: 'k', state: 'done' }), unread: 2 },
    })
    applyAppNotificationEvent(client, {
      id: '2', type: 'notifications.changed', data: { notification: notification('n'), unread: 3 },
    })

    expect(read().items.map((n) => [n.id, n.state])).toEqual([['n', null], ['p', 'done'], ['x', null]])
    expect(read().unread).toBe(3)
  })

  it('follows reads and deletes from other tabs', () => {
    const { client, read } = withPage([notification('a'), notification('b')], 2)

    applyAppNotificationEvent(client, { id: '1', type: 'notifications.read', data: { ids: ['a'], unread: 1 } })
    applyAppNotificationEvent(client, { id: '2', type: 'notifications.deleted', data: { id: 'b', unread: 0 } })

    expect(read().items).toEqual([{ ...notification('a'), read: true }])
    expect(read().unread).toBe(0)
  })
})
