import { describe, it, expect, beforeAll, afterEach, vi } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { PandoraDesktop } from '@/lib/desktop'
import { AuthContext, type AuthContextValue } from '../../context/auth-context'
import type { ApiKey, CurrentUser } from '../../models'
import { ApiKeysPage } from './ApiKeysPage'

const KEYS = `${TEST_API_BASE}/api/v1/identity/api-keys`
const DEVICES = `${TEST_API_BASE}/api/v1/identity/devices`

const user: CurrentUser = {
  id: 'u1', name: 'Ana', email: 'ana@mail.test', username: 'ana', features: [],
  permissions: ['notes.pages.read', 'notes.pages.create', 'goals.goals.read'],
}

const agent: ApiKey = {
  id: 'k1', name: 'Claude', kind: 'agent', keyHint: 'pdk_ab12…cd34', access: 'listed',
  permissions: ['notes.pages.read'], expiresAt: null, lastUsedAt: null, createdAt: '2026-12-01T12:00:00Z',
}
const homelab: ApiKey = { ...agent, id: 'k2', name: 'HOMELAB', kind: 'desktop', keyHint: 'pdk_ef56…gh78' }

const ok = (data: unknown) => HttpResponse.json({ success: true, data })

function renderPage() {
  return renderWithProviders(
    <AuthContext.Provider value={{ user } as AuthContextValue}>
      <ApiKeysPage />
    </AuthContext.Provider>,
  )
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

afterEach(() => {
  delete window.pandoraDesktop
})

describe('ApiKeysPage', () => {
  it('lists every key, a computer offering only usage and revoke', async () => {
    server.use(http.get(KEYS, () => ok([agent, homelab])))
    renderPage()

    expect(await screen.findByText('Claude')).toBeInTheDocument()
    expect(screen.getByText(/pdk_ab12…cd34 · 1 permission · never used/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'More actions for HOMELAB' }))
    const items = (await screen.findAllByRole('menuitem')).map((i) => i.textContent)
    expect(items).toEqual(['Usage', 'Revoke'])
  })

  it('creates a read-only key with what the user can read, then shows its secret once', async () => {
    let body: unknown
    server.use(
      http.get(KEYS, () => ok([])),
      http.post(KEYS, async ({ request }) => {
        body = await request.json()
        return ok({ key: { ...agent, id: 'k9', name: 'Script' }, secret: 'pdk_secret' })
      }),
    )
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: /New key/ }))
    const dialog = await screen.findByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Name'), 'Script')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Create key' }))

    await waitFor(() =>
      expect(body).toEqual({ name: 'Script', kind: 'agent', access: 'listed', permissions: ['notes.pages.read', 'goals.goals.read'], expiresAt: null }),
    )
    expect(await screen.findByText('pdk_secret')).toBeInTheDocument()
  })

  it('revokes a key after confirming', async () => {
    let deleted: string | undefined
    server.use(
      http.get(KEYS, () => ok([agent])),
      http.delete(`${KEYS}/:id`, ({ params }) => {
        deleted = params.id as string
        return ok(true)
      }),
    )
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'More actions for Claude' }))
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Revoke' }))
    await userEvent.click(await screen.findByRole('button', { name: 'Revoke' }))

    await waitFor(() => expect(deleted).toBe('k1'))
  })

  it('inside the app, pairs this computer and hands the key to the shell', async () => {
    let body: unknown
    server.use(
      http.get(KEYS, () => ok([])),
      http.get(DEVICES, () => ok([])),
      http.post(DEVICES, async ({ request }) => {
        body = await request.json()
        return ok({ device: { id: 'd9', name: 'NOTEBOOK', platform: 'windows', form: 'desktop', scopes: [], createdAt: '2026-12-01T12:00:00Z', lastSeenAt: null }, key: 'pdk_new' })
      }),
    )
    const invoke = vi.fn(async (method: string) =>
      method === 'desktop.getSettings'
        ? { version: '0.1.0', serverUrl: 'http://homelab/', autostart: false, machineName: 'NOTEBOOK', platform: 'windows', form: 'desktop', deviceId: null }
        : true,
    )
    window.pandoraDesktop = { version: '0.1.0', capabilities: async () => [], invoke: invoke as PandoraDesktop['invoke'], on: () => () => {} }
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Connect this computer' }))

    await waitFor(() => expect(invoke).toHaveBeenCalledWith('desktop.storeCredential', { deviceId: 'd9', key: 'pdk_new' }))
    expect(body).toEqual({ name: 'NOTEBOOK', platform: 'windows', form: 'desktop' })
  })
})
