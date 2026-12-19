import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { todayIn } from '@/lib/today'
import { CareerLogPage } from './CareerLogPage'

const BASE = `${TEST_API_BASE}/api/v1.0/career`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('CareerLogPage', () => {
  it('adds an entry for today from the quick form and keeps the date for the next one', async () => {
    let body: Record<string, unknown> | null = null
    server.use(
      http.get(`${BASE}/log-entries`, () => ok([])),
      http.get(`${BASE}/projects`, () => ok([])),
      http.get(`${BASE}/technologies`, () => ok([])),
      http.post(`${BASE}/log-entries`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>
        return ok({ id: 'e1', ...body, technologyIds: [], createdAt: '2026-12-19T12:00:00Z' })
      }),
    )
    renderWithProviders(<CareerLogPage />)

    const text = await screen.findByLabelText('What happened')
    await userEvent.type(text, 'Moved the import to a queue')
    await userEvent.click(screen.getByRole('button', { name: 'Add to the log' }))

    await waitFor(() => expect(body).not.toBeNull())
    expect(body).toMatchObject({
      occurredOn: todayIn('America/Sao_Paulo').format('YYYY-MM-DD'), kind: 'delivery', text: 'Moved the import to a queue', projectId: null, technologyIds: [],
    })
    await waitFor(() => expect(text).toHaveValue(''))
  })
})
