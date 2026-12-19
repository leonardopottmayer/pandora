import { beforeAll, describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { TEST_API_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { PositionDto, SalaryDto } from '../models'
import { PositionDrawer } from './PositionDrawer'

const BASE = `${TEST_API_BASE}/api/v1.0/career`
const ok = (data: unknown) => HttpResponse.json({ success: true, data })

const position: PositionDto = {
  id: 'p1', companyId: 'c1', title: 'Backend developer', employmentType: 'clt', workMode: 'remote', startDate: '2022-01-01', endDate: null,
  summary: null, notesPageId: null, technologyIds: [],
}
// The API writes decimals as strings.
const salary = (id: string, effectiveFrom: string, amount: string) =>
  ({ id, positionId: 'p1', effectiveFrom, amount, currency: 'BRL', period: 'monthly', benefits: null, note: null }) as unknown as SalaryDto

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('PositionDrawer', () => {
  it('shows each salary with its change and hides the amounts in privacy mode', async () => {
    server.use(
      http.get(`${BASE}/positions`, () => ok([position])),
      http.get(`${BASE}/companies`, () => ok([{ id: 'c1', name: 'Acme', website: null, location: null, notesPageId: null, createdAt: '2022-01-01T00:00:00Z' }])),
      http.get(`${BASE}/technologies`, () => ok([])),
      http.get(`${BASE}/projects`, () => ok([])),
      http.get(`${BASE}/salaries`, () => ok([salary('s1', '2022-01-01', '5000.00'), salary('s2', '2023-01-01', '5500.00')])),
    )
    renderWithProviders(<PositionDrawer positionId="p1" onClose={() => {}} />)

    expect(await screen.findByText('+10.0%')).toBeInTheDocument()
    expect(screen.getByText(/5,500\.00/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Hide amounts' }))
    expect(screen.queryByText(/5,500\.00/)).not.toBeInTheDocument()
    expect(screen.getAllByText(/••••/)).toHaveLength(2)

    // Back on, so the next test starts with amounts shown.
    await userEvent.click(screen.getByRole('button', { name: 'Show amounts' }))
    expect(screen.getByText(/5,500\.00/)).toBeInTheDocument()
  })
})
