import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { CareerAchievementsPage } from './CareerAchievementsPage'

const BASE = `${TEST_API_BASE}/api/v1.0/career`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('CareerAchievementsPage', () => {
  it('fills the form with the AI proposal, shows what is missing and saves only on Save', async () => {
    let asked: Record<string, unknown> | null = null
    let saved: Record<string, unknown> | null = null
    server.use(
      http.get(`${BASE}/achievements`, () => ok([])),
      http.get(`${BASE}/positions`, () => ok([])),
      http.get(`${BASE}/companies`, () => ok([])),
      http.get(`${BASE}/projects`, () => ok([])),
      http.get(`${BASE}/technologies`, () => ok([])),
      http.get(`${BASE}/log-entries`, () => ok([])),
      http.post(`${BASE}/achievements/write`, async ({ request }) => {
        asked = (await request.json()) as Record<string, unknown>
        return ok({ title: 'Faster billing', situation: 'Billing was slow', task: null, action: 'Moved it to a queue', result: 'Faster',
          metric: null, text: 'Moved billing to a queue.', missing: ['Which number shows the result?'] })
      }),
      http.post(`${BASE}/achievements`, async ({ request }) => {
        saved = (await request.json()) as Record<string, unknown>
        return ok({ id: 'a1', ...saved, createdAt: '2026-12-19T12:00:00Z' })
      }),
    )
    renderWithProviders(<CareerAchievementsPage />)

    await userEvent.click(await screen.findByRole('button', { name: /New achievement/ }))
    const dialog = await screen.findByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Notes for the AI'), 'Support tickets dropped')
    await userEvent.click(within(dialog).getByRole('button', { name: /Write with AI/ }))

    expect(await within(dialog).findByText('Which number shows the result?')).toBeInTheDocument()
    expect(asked).toMatchObject({ format: 'star', language: 'en', notes: 'Support tickets dropped', logEntryIds: [] })
    expect(within(dialog).getByLabelText('Title')).toHaveValue('Faster billing')
    expect(saved).toBeNull()

    await userEvent.click(within(dialog).getByRole('button', { name: 'Save' }))
    await waitFor(() => expect(saved).not.toBeNull())
    expect(saved).toMatchObject({ title: 'Faster billing', format: 'star', situation: 'Billing was slow', text: 'Moved billing to a queue.', metric: null })
  })
})
