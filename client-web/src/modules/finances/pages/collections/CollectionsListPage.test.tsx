import { describe, it, expect, beforeAll } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { FINANCES_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { CollectionsListPage } from './CollectionsListPage'

const beach = {
  id: 'c1', name: 'Beach', color: '#0af', transactionCount: 3,
  totals: [{ currency: 'BRL', spent: '130', earned: '50', balance: '-80', categories: [] }],
}
const listHandler = () => http.get(`${FINANCES_BASE}/collections`, () => HttpResponse.json({ success: true, data: [beach] }))

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('CollectionsListPage', () => {
  it('lists each collection with its balance and size', async () => {
    server.use(listHandler())
    renderWithProviders(<CollectionsListPage />)
    expect(await screen.findByText('Beach')).toBeInTheDocument()
    expect(screen.getByText('3 transactions')).toBeInTheDocument()
    expect(screen.getByText(/80\.00/)).toBeInTheDocument()
  })

  it('creates a collection', async () => {
    let body: unknown
    server.use(
      listHandler(),
      http.post(`${FINANCES_BASE}/collections`, async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ success: true, data: { ...beach, id: 'c2', name: 'House', transactionCount: 0, totals: [] } })
      }),
    )
    const user = userEvent.setup({ pointerEventsCheck: 0 })
    renderWithProviders(<CollectionsListPage />)
    await user.click(screen.getByRole('button', { name: /New collection/ }))
    const dialog = within(await screen.findByRole('dialog'))
    await user.type(dialog.getByRole('textbox', { name: 'Name' }), 'House')
    await user.click(dialog.getByRole('button', { name: 'Save' }))
    await waitFor(() => expect(body).toEqual({ name: 'House', color: null }))
  })

  it('deletes only after confirming, saying the transactions stay', async () => {
    let deleted = false
    server.use(
      listHandler(),
      http.delete(`${FINANCES_BASE}/collections/c1`, () => {
        deleted = true
        return HttpResponse.json({ success: true, data: true })
      }),
    )
    const user = userEvent.setup({ pointerEventsCheck: 0 })
    renderWithProviders(<CollectionsListPage />)
    await user.click(await screen.findByLabelText('More actions for Beach'))
    await user.click(await screen.findByRole('menuitem', { name: 'Delete' }))
    const dialog = within(await screen.findByRole('dialog'))
    expect(dialog.getAllByText('Delete this collection? Its transactions stay.').length).toBeGreaterThan(0)
    expect(deleted).toBe(false)
    await user.click(dialog.getByRole('button', { name: 'Delete' }))
    await waitFor(() => expect(deleted).toBe(true))
  })
})
