import { describe, it, expect, beforeAll, vi } from 'vitest'
import { http, HttpResponse } from 'msw'
import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import i18n from '@/i18n'
import { server } from '@/test/msw/server'
import { FINANCES_BASE } from '@/test/constants'
import { renderWithProviders } from '@/test/utils'
import type { PendingTransactionDto } from '../../models'
import { BulkEditPendingModal } from './BulkEditPendingModal'

const base = {
  source: 'import', recurringTransactionId: null, accountId: 'a1', cardId: null, kind: 'expense', amount: 10,
  currency: 'BRL', occurredOn: '2026-06-13', payee: null, notes: null, systemCategoryId: null, userCategoryId: null,
  suggestedStatementId: null, originalPayload: '{}', status: 'pending', decidedAt: null, decidedBy: null,
  rejectionReason: null, transactionId: null, importRowId: null, dedupStatus: null, duplicateOfTransactionId: null, duplicateOfPendingId: null,
  attachmentCount: 0, createdAt: '2026-06-13T00:00:00Z', updatedAt: null,
} as const
const pendings = [
  { ...base, id: 'p1', description: 'Padaria A' },
  { ...base, id: 'p2', description: 'Padaria B' },
] as PendingTransactionDto[]

beforeAll(async () => {
  await i18n.changeLanguage('en')
})

describe('BulkEditPendingModal', () => {
  it('sends only the filled fields for every selected suggestion', async () => {
    let body: Record<string, unknown> | undefined
    const onDone = vi.fn()
    server.use(
      http.get(`${FINANCES_BASE}/categories/system`, () => HttpResponse.json({ success: true, data: [] })),
      http.get(`${FINANCES_BASE}/categories`, () => HttpResponse.json({ success: true, data: [] })),
      http.post(`${FINANCES_BASE}/pending-transactions/bulk-update`, async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>
        return HttpResponse.json({ success: true, data: [] })
      }),
    )

    renderWithProviders(<BulkEditPendingModal pendings={pendings} onClose={vi.fn()} onDone={onDone} />)
    await userEvent.type(screen.getByLabelText('Payee'), ' Padaria do Zé ')
    await userEvent.click(screen.getByRole('button', { name: 'Save' }))

    await waitFor(() => expect(onDone).toHaveBeenCalled())
    expect(body).toEqual({
      ids: ['p1', 'p2'],
      payee: 'Padaria do Zé',
      description: null,
      notes: null,
      systemCategoryId: null,
      userCategoryId: null,
    })
  })
})
