import { describe, it, expect, beforeAll } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router-dom'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { FINANCES_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import { CollectionDetailPage } from './CollectionDetailPage'

const tx = {
  id: 'x1', accountId: 'a1', cardStatementId: null, cardId: null, paidStatementId: null,
  kind: 'expense', status: 'posted', amount: '100', currency: 'BRL', occurredOn: '2026-12-28',
  description: 'Mercado', payee: null, notes: null, systemCategoryId: 's1', userCategoryId: null,
  transferGroupId: null, fxRate: null, installmentPlanId: null, installmentNumber: null,
  origin: 'manual', postedAt: '2026-12-28T00:00:00Z', voidedAt: null, voidReason: null,
  descriptionKey: null, descriptionArgs: null, attachmentCount: 0,
}

const collection = {
  id: 'c1', name: 'Beach', color: null, transactionCount: 1,
  totals: [
    {
      currency: 'BRL', spent: '200', earned: '50', balance: '-150',
      categories: [
        { categoryId: 's1', amount: '150', hasChildren: false },
        { categoryId: null, amount: '50', hasChildren: false },
      ],
    },
  ],
}

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

const asked: string[][] = []

function handlers(data: unknown = collection, transactions: unknown[] = [tx]) {
  const empty = () => HttpResponse.json({ success: true, data: [] })
  return [
    http.get(`${FINANCES_BASE}/collections/c1`, () => HttpResponse.json({ success: true, data })),
    http.get(`${FINANCES_BASE}/collections`, () => HttpResponse.json({ success: true, data: [data] })),
    http.get(`${FINANCES_BASE}/transactions`, ({ request }) => {
      asked.push(new URL(request.url).searchParams.getAll('collections'))
      return HttpResponse.json({ success: true, data: transactions })
    }),
    http.get(`${FINANCES_BASE}/categories/system`, () =>
      HttpResponse.json({
        success: true,
        data: [{ id: 's1', key: 'food', name: 'Food', nature: 'expense', parentCategoryId: null, color: null, icon: null, displayOrder: 0, isActive: true, children: [] }],
      }),
    ),
    http.get(`${FINANCES_BASE}/categories`, empty),
    http.get(`${FINANCES_BASE}/accounts`, empty),
    http.get(`${FINANCES_BASE}/cards`, empty),
  ]
}

function renderPage() {
  return renderWithProviders(
    <Routes>
      <Route path="/finances/collections/:id" element={<CollectionDetailPage />} />
    </Routes>,
    { route: '/finances/collections/c1' },
  )
}

describe('CollectionDetailPage', () => {
  it('shows the totals, the categories and only its transactions', async () => {
    asked.length = 0
    server.use(...handlers())
    renderPage()
    expect(await screen.findByText('Mercado')).toBeInTheDocument()
    expect(asked).toEqual([['c1']])
    expect(screen.getByText('Spent').nextSibling).toHaveTextContent(/200\.00/)
    expect(screen.getByText('Received').nextSibling).toHaveTextContent(/50\.00/)
    expect(screen.getByText('Balance').nextSibling).toHaveTextContent(/150\.00/)
    expect(screen.getByText('75%')).toBeInTheDocument()
    expect(screen.getByText('25%')).toBeInTheDocument()
  })

  it('takes a transaction out of the collection', async () => {
    let body: unknown
    server.use(
      ...handlers(),
      http.post(`${FINANCES_BASE}/collections/c1/transactions/remove`, async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({ success: true, data: 1 })
      }),
    )
    const user = userEvent.setup({ pointerEventsCheck: 0 })
    renderPage()
    await user.click(await screen.findByRole('button', { name: 'Options for Mercado' }))
    await user.click(await screen.findByRole('menuitem', { name: 'Remove from collection' }))
    await waitFor(() => expect(body).toEqual({ transactionIds: ['x1'] }))
  })

  it('says how to fill an empty one', async () => {
    server.use(...handlers({ ...collection, transactionCount: 0, totals: [] }, []))
    renderPage()
    expect(await screen.findByText(/use “Add to collection”/)).toBeInTheDocument()
  })

  it('starts a new transaction inside the collection', async () => {
    server.use(...handlers())
    const user = userEvent.setup({ pointerEventsCheck: 0 })
    renderPage()
    await user.click(await screen.findByRole('button', { name: /New transaction/ }))
    const details = (await screen.findByText('Payee, notes and collections')).closest('details')
    expect(details).toHaveAttribute('open')
    expect(await within(details!).findByTitle('Beach')).toBeInTheDocument()
  })
})
