import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { CareerInboxPage } from './CareerInboxPage'

const BASE = `${TEST_API_BASE}/api/v1.0/career`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })
const draft = (id: string, kind: string, payload: object, matchId: string | null = null) => ({
  id, kind, payload, ref: id, importId: 'i1', origin: 'import', matchId, status: 'pending', resultId: null, createdAt: '2026-12-19T12:00:00Z',
})

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('CareerInboxPage', () => {
  it('groups the drafts by import, suggests merging into a look-alike and approves the import at once', async () => {
    let merged: unknown = null
    let approvedImport = false
    server.use(
      http.get(`${BASE}/drafts`, () => ok([
        draft('c1', 'company', { name: 'ACME Ltda.' }, 'acme'),
        draft('p1', 'position', { companyRef: 'c1', title: 'Developer', startDate: '2021-03-01', endDate: null, technologies: ['C#'] }),
      ])),
      http.get(`${BASE}/imports`, () => ok([
        { id: 'i1', source: 'text', origin: 'app', libraryFileId: null, textPreview: 'Ana Lima', status: 'read', error: null, createdAt: '2026-12-19T12:00:00Z' },
      ])),
      http.get(`${BASE}/companies`, () => ok([{ id: 'acme', name: 'Acme', website: null, location: null, notesPageId: null, createdAt: '2026-01-01T00:00:00Z' }])),
      http.get(`${BASE}/positions`, () => ok([])),
      http.get(`${BASE}/projects`, () => ok([])),
      http.get(`${BASE}/credentials`, () => ok([])),
      http.post(`${BASE}/drafts/c1/merge`, async ({ request }) => {
        merged = await request.json()
        return ok({ ...draft('c1', 'company', {}), status: 'merged' })
      }),
      http.post(`${BASE}/drafts/approve-import/i1`, () => {
        approvedImport = true
        return ok([])
      }),
    )
    renderWithProviders(<CareerInboxPage />)

    expect(await screen.findByText(/Ana Lima/)).toBeInTheDocument()
    expect(await screen.findByText('Looks like Acme, which you already have.')).toBeInTheDocument()
    expect(screen.getByText(/C#/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Merge' }))
    await waitFor(() => expect(merged).toEqual({ targetId: 'acme' }))

    await userEvent.click(screen.getByRole('button', { name: 'Approve all' }))
    await waitFor(() => expect(approvedImport).toBe(true))
  })
})
