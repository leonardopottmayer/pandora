import { beforeAll, describe, expect, it } from 'vitest'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import i18n from '@/i18n'
import { TEST_API_BASE } from '@/test/constants'
import { server } from '@/test/msw/server'
import { renderWithProviders } from '@/test/utils'
import type { IterationDto } from '../models'
import { CloseSprintModal } from './CloseSprintModal'

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const sprint = (id: string, startDate: string, state: IterationDto['state']): IterationDto => ({
  id,
  parentId: 'y',
  name: id,
  startDate,
  endDate: startDate,
  goal: null,
  state,
  daysOff: [],
  position: 0,
  path: `2026 › ${id}`,
  isSprint: true,
  children: [],
})

const s1 = sprint('S1', '2026-01-01', 'active')
const tree: IterationDto[] = [
  { ...sprint('y', '', 'planned'), name: '2026', path: '2026', isSprint: false, startDate: null, endDate: null, parentId: null,
    children: [s1, sprint('S0', '2025-12-01', 'closed'), sprint('S2', '2026-02-01', 'planned')] },
]

function captureClose() {
  const sent: unknown[] = []
  server.use(
    http.post(`${TEST_API_BASE}/api/v1.0/projects/PAN/iterations/S1/close`, async ({ request }) => {
      sent.push(await request.json())
      return HttpResponse.json({ success: true, data: { moved: 3 } })
    }),
    http.get(`${TEST_API_BASE}/api/v1.0/projects/*`, () => HttpResponse.json({ success: true, data: null })),
  )
  return sent
}

describe('CloseSprintModal', () => {
  it('moves the unfinished items to the next open sprint by default and reports the count', async () => {
    const sent = captureClose()
    renderWithProviders(<CloseSprintModal open projectKey="PAN" sprint={s1} tree={tree} onClose={() => {}} />)

    // The closed sprint is no target.
    expect(screen.queryByText('2026 › S0')).not.toBeInTheDocument()
    expect(screen.getByRole('radio', { name: '2026 › S2' })).toBeChecked()
    await userEvent.click(screen.getByRole('button', { name: 'Close sprint' }))

    await waitFor(() => expect(sent).toEqual([{ moveTo: 'S2' }]))
    expect(await screen.findByText('Sprint closed. 3 items moved.')).toBeInTheDocument()
  })

  it('sends them back to the backlog when chosen', async () => {
    const sent = captureClose()
    renderWithProviders(<CloseSprintModal open projectKey="PAN" sprint={s1} tree={tree} onClose={() => {}} />)

    await userEvent.click(screen.getByText('Backlog'))
    await userEvent.click(screen.getByRole('button', { name: 'Close sprint' }))

    await waitFor(() => expect(sent).toEqual([{ moveTo: null }]))
  })
})
