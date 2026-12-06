import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { AdminApiKeyDto } from '../../models'
import { AdminApiKeysPage } from './AdminApiKeysPage'

const BASE = `${TEST_API_BASE}/api/v1.0/admin`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

const key = (id: string, name: string, ownerName: string, kind: AdminApiKeyDto['kind']): AdminApiKeyDto => ({
  id,
  ownerId: `owner-${id}`,
  ownerName,
  ownerEmail: `${ownerName.toLowerCase()}@mail.test`,
  name,
  kind,
  keyHint: `pdk_${id}…`,
  access: 'full',
  permissions: [],
  expiresAt: null,
  lastUsedAt: null,
  createdAt: '2026-11-01T00:00:00Z',
})

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('AdminApiKeysPage', () => {
  it('finds a key by its owner and revokes it after confirming', async () => {
    let revoked: string | null = null
    server.use(
      http.get(`${BASE}/api-keys`, () => ok([key('k1', 'Claude', 'Ana', 'agent'), key('k2', 'Zapier', 'Bia', 'integration')])),
      http.delete(`${BASE}/api-keys/:id`, ({ params }) => {
        revoked = params.id as string
        return ok(true)
      }),
    )
    renderWithProviders(<AdminApiKeysPage />)

    expect(await screen.findByText('2 keys')).toBeInTheDocument()
    await userEvent.type(screen.getByPlaceholderText('Search by key or owner'), 'bia')
    const rows = screen.getAllByRole('row').slice(1)
    expect(rows).toHaveLength(1)
    expect(within(rows[0]).getByText('Zapier')).toBeInTheDocument()

    await userEvent.click(within(rows[0]).getByRole('button', { name: /Zapier/ }))
    await userEvent.click(await screen.findByText('Revoke'))
    const dialog = await screen.findByRole('dialog')
    expect(within(dialog).getByText(/The key of Bia stops working/)).toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Revoke' }))

    await waitFor(() => expect(revoked).toBe('k2'))
  })
})
