import { describe, it, expect } from 'vitest'
import { http, HttpResponse } from 'msw'
import { server } from '@/test/msw/server'
import { FINANCES_BASE } from '@/test/constants'
import { addCollectionTransactions, getCollection, removeCollectionTransactions, setTransactionCollections } from './collections.service'

describe('collections.service', () => {
  it('turns the totals into numbers', async () => {
    server.use(
      http.get(`${FINANCES_BASE}/collections/c1`, () =>
        HttpResponse.json({
          success: true,
          data: {
            id: 'c1', name: 'Beach', color: null, transactionCount: 2,
            totals: [{ currency: 'BRL', spent: '130.50', earned: '50', balance: '-80.50', categories: [{ categoryId: null, amount: '130.50', hasChildren: false }] }],
          },
        }),
      ),
    )
    const { totals } = await getCollection('c1')
    expect(totals[0]).toMatchObject({ spent: 130.5, earned: 50, balance: -80.5, categories: [{ amount: 130.5 }] })
  })

  it('adds, removes and sets by id', async () => {
    const sent: unknown[] = []
    const record = (data: unknown) => async ({ request }: { request: Request }) => {
      sent.push([request.method, new URL(request.url).pathname.split('/finances/')[1], await request.json()])
      return HttpResponse.json({ success: true, data })
    }
    server.use(
      http.post(`${FINANCES_BASE}/collections/c1/transactions`, record(2)),
      http.post(`${FINANCES_BASE}/collections/c1/transactions/remove`, record(1)),
      http.put(`${FINANCES_BASE}/transactions/x1/collections`, record(['c1'])),
    )
    expect(await addCollectionTransactions('c1', ['x1', 'x2'])).toBe(2)
    expect(await removeCollectionTransactions('c1', ['x1'])).toBe(1)
    await setTransactionCollections('x1', ['c1'])
    expect(sent).toEqual([
      ['POST', 'collections/c1/transactions', { transactionIds: ['x1', 'x2'] }],
      ['POST', 'collections/c1/transactions/remove', { transactionIds: ['x1'] }],
      ['PUT', 'transactions/x1/collections', { collectionIds: ['c1'] }],
    ])
  })
})
